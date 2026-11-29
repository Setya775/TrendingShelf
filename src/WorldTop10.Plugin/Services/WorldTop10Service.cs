
using Jellyfin.Database.Implementations.Entities;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Jellyfin.Data.Enums;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Querying;
using WorldTop10.Configuration;

namespace WorldTop10.Services;

public sealed class WorldTop10Service
{
    private const int TopCount = 10;

    private readonly ILibraryManager _libraryManager;
    private readonly IUserManager _userManager;
    private readonly IDtoService _dtoService;
    private readonly Func<PluginConfiguration> _getConfiguration;
    private readonly WorldTop10ApiClient _apiClient = new();
    private readonly string _cacheFile;

    private readonly ConcurrentDictionary<Guid, CacheEntry> _cache = new();

    private sealed record RankedEntry(Guid ItemId, double Popularity);

    private sealed record CacheEntry(
        DateTime UpdatedAtUtc,
        List<RankedEntry> Items);

    public WorldTop10Service(
        IApplicationPaths applicationPaths,
        ILibraryManager libraryManager,
        IUserManager userManager,
        IDtoService dtoService,
        Func<PluginConfiguration> getConfiguration)
    {
        _libraryManager = libraryManager;
        _userManager = userManager;
        _dtoService = dtoService;
        _getConfiguration = getConfiguration;

        string directory = Path.Combine(
            applicationPaths.CachePath,
            "WorldTop10");

        Directory.CreateDirectory(directory);
        _cacheFile = Path.Combine(directory, "ranking.json");

        LoadCache();
    }

    public QueryResult<BaseItemDto> GetResults(Guid userId)
    {
        User? user = _userManager.GetUserById(userId);

        if (user is null ||
            !_cache.TryGetValue(userId, out CacheEntry? entry))
            return EmptyResult();

        var items = entry.Items
        .Select(ranked => _libraryManager.GetItemById(ranked.ItemId))
        .Where(item => item is not null)
        .Cast<BaseItem>()
        .Where(item => item.IsVisible(user, true))
        .ToArray();

        if (items.Length == 0)
            return EmptyResult();

        var options = new DtoOptions
        {
            EnableImages = true,
            ImageTypes = new[] { ImageType.Primary }
        };

        IReadOnlyList<BaseItemDto> dtos = _dtoService.GetBaseItemDtos(
            items,
            options,
            user,
            null,
            false);

        return new QueryResult<BaseItemDto>
        {
            Items = dtos,
            TotalRecordCount = dtos.Count
        };
    }

    public async Task RefreshAllUsersAsync(
        IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        PluginConfiguration config = _getConfiguration();

        string period = (config.RankingPeriod ?? "daily")
        .Trim()
        .ToLowerInvariant();

        string mediaType = (config.MediaType ?? "mixed")
        .Trim()
        .ToLowerInvariant();

        if (mediaType is not "mixed" and not "movies" and not "series")
        {
            throw new InvalidOperationException(
                "Tipo de conteúdo inválido. Use mixed, movies ou series.");
        }

        List<WorldTop10ExternalItem> externalRanking;

        if (period is "daily" or "weekly")
        {
            if (string.IsNullOrWhiteSpace(config.TmdbApiKey))
            {
                throw new InvalidOperationException(
                    "A chave API do TMDB ainda não foi configurada.");
            }

            externalRanking = await _apiClient.GetTmdbTrendingAsync(
                period,
                mediaType,
                config.TmdbApiKey,
                cancellationToken);
        }
        else if (period == "monthly")
        {
            if (string.IsNullOrWhiteSpace(config.TraktClientId))
            {
                throw new InvalidOperationException(
                    "O Client ID do Trakt ainda não foi configurado.");
            }

            externalRanking = await _apiClient.GetTraktMonthlyAsync(
                mediaType,
                config.TraktClientId,
                cancellationToken);
        }
        else
        {
            throw new InvalidOperationException(
                "Período inválido. Use daily, weekly ou monthly.");
        }

        if (externalRanking.Count == 0)
        {
            throw new InvalidOperationException(
                "A API não retornou títulos. O ranking anterior foi preservado.");
        }

        User[] users = _userManager.GetUsers().ToArray();

        if (users.Length == 0)
            return;

        int completed = 0;

        foreach (User user in users)
        {
            cancellationToken.ThrowIfCancellationRequested();

            RefreshUser(user, externalRanking);

            completed++;
            progress?.Report(completed * 100.0 / users.Length);
        }
    }

    private void RefreshUser(
        User user,
        List<WorldTop10ExternalItem> externalRanking)
    {
        var query = new InternalItemsQuery(user)
        {
            Recursive = true,
            IncludeItemTypes = new[]
            {
                BaseItemKind.Movie,
                BaseItemKind.Series
            },
            HasTmdbId = true
        };

        IReadOnlyList<BaseItem> libraryItems =
        _libraryManager.GetItemList(query);

        var localItems = new Dictionary<(string MediaType, long TmdbId), BaseItem>();

        foreach (BaseItem item in libraryItems)
        {
            string mediaType;

            if (item is Movie)
                mediaType = "movie";
            else if (item is Series)
                mediaType = "tv";
            else
                continue;

            if (!item.ProviderIds.TryGetValue("Tmdb", out string? id) ||
                !long.TryParse(
                    id,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out long tmdbId))
                continue;

            localItems.TryAdd((mediaType, tmdbId), item);
        }

        var ranked = new List<RankedEntry>();

        foreach (WorldTop10ExternalItem externalItem in externalRanking)
        {
            if (!localItems.TryGetValue(
                (externalItem.MediaType, externalItem.TmdbId),
                                        out BaseItem? localItem))
                continue;

            ranked.Add(new RankedEntry(
                localItem.Id,
                externalItem.Score));

            if (ranked.Count >= TopCount)
                break;
        }

        // Nunca substitui um ranking válido por uma lista vazia.
        if (ranked.Count == 0)
        {
            Console.WriteLine(
                $"[TrendingShelf] Nenhum título correspondente para o usuário {user.Id}. Cache preservado.");
            return;
        }

        SaveUserRanking(user.Id, ranked);
    }

    private void SaveUserRanking(
        Guid userId,
        List<RankedEntry> items)
    {
        _cache[userId] = new CacheEntry(
            DateTime.UtcNow,
            items);

        PersistCache();

        Console.WriteLine(
            $"[TrendingShelf] Ranking atualizado para {userId}: {items.Count} itens.");
    }

    private void LoadCache()
    {
        if (!File.Exists(_cacheFile))
            return;

        try
        {
            string json = File.ReadAllText(_cacheFile);

            var stored = JsonSerializer.Deserialize<
            Dictionary<Guid, CacheEntry>>(json);

            if (stored is null)
                return;

            foreach (var pair in stored)
                _cache[pair.Key] = pair.Value;
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"[TrendingShelf] Não foi possível carregar o cache: {ex.Message}");
        }
    }

    private void PersistCache()
    {
        try
        {
            var snapshot = _cache.ToDictionary(
                pair => pair.Key,
                pair => pair.Value);

            string temporaryFile = _cacheFile + ".tmp";

            string json = JsonSerializer.Serialize(
                snapshot,
                new JsonSerializerOptions { WriteIndented = true });

            File.WriteAllText(temporaryFile, json);
            File.Move(temporaryFile, _cacheFile, true);
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"[TrendingShelf] Falha ao salvar cache: {ex.Message}");
        }
    }

    private static QueryResult<BaseItemDto> EmptyResult()
    {
        return new QueryResult<BaseItemDto>
        {
            Items = Array.Empty<BaseItemDto>(),
            TotalRecordCount = 0
        };
    }
}
