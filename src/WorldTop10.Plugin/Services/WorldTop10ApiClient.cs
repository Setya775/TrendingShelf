
using System.Globalization;
using System.Net.Http;
using System.Text.Json;

namespace WorldTop10.Services;

public sealed record WorldTop10ExternalItem(
    long TmdbId,
    string MediaType,
    double Score,
    int Rank);

public sealed class WorldTop10ApiClient
{
    private const int MaxTmdbPages = 10;
    private const int MaxTraktPages = 1000;
    private const int TraktPageSize = 250;

    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    public async Task<List<WorldTop10ExternalItem>> GetTmdbTrendingAsync(
        string period,
        string mediaTypeFilter,
        string apiKey,
        CancellationToken cancellationToken)
    {
        string timeWindow = period.ToLowerInvariant() switch
        {
            "daily" => "day",
            "weekly" => "week",
            _ => throw new ArgumentException(
                "Período TMDB inválido.", nameof(period))
        };

        var results = new List<WorldTop10ExternalItem>();
        var seen = new HashSet<string>();

        for (int page = 1; page <= MaxTmdbPages; page++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string url =
            $"https://api.themoviedb.org/3/trending/all/{timeWindow}" +
            $"?api_key={Uri.EscapeDataString(apiKey)}&page={page}";

            using HttpResponseMessage response =
            await Http.GetAsync(url, cancellationToken);

            response.EnsureSuccessStatusCode();

            await using Stream stream =
            await response.Content.ReadAsStreamAsync(cancellationToken);

            using JsonDocument document =
            await JsonDocument.ParseAsync(
                stream,
                cancellationToken: cancellationToken);

            JsonElement root = document.RootElement;

            if (!root.TryGetProperty("results", out JsonElement items) ||
                items.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException(
                    "Resposta inesperada do ranking do TMDB.");
            }

            foreach (JsonElement item in items.EnumerateArray())
            {
                if (!item.TryGetProperty("id", out JsonElement idElement) ||
                    !idElement.TryGetInt64(out long tmdbId))
                    continue;

                if (!item.TryGetProperty(
                    "media_type", out JsonElement typeElement))
                    continue;

                string mediaType = typeElement.GetString() ?? string.Empty;

                if (mediaType is not "movie" and not "tv")
                    continue;

                if (!MatchesMediaType(mediaType, mediaTypeFilter))
                    continue;

                string key = $"{mediaType}:{tmdbId}";

                if (!seen.Add(key))
                    continue;

                results.Add(new WorldTop10ExternalItem(
                    tmdbId,
                    mediaType,
                    0,
                    results.Count + 1));
            }

            int totalPages = root.TryGetProperty(
                "total_pages", out JsonElement totalPagesElement) &&
                totalPagesElement.TryGetInt32(out int pages)
                ? pages
                : page;

                if (page >= totalPages || page >= MaxTmdbPages)
                    break;
        }

        return results;
    }

    public async Task<List<WorldTop10ExternalItem>> GetTraktMonthlyAsync(
        string mediaTypeFilter,
        string clientId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            throw new InvalidOperationException(
                "O Client ID do Trakt ainda não foi configurado.");
        }

        var results = new List<WorldTop10ExternalItem>();

        if (mediaTypeFilter is "mixed" or "movies")
        {
            results.AddRange(await GetTraktMediaAsync(
                "movies",
                "movie",
                clientId,
                cancellationToken));
        }

        if (mediaTypeFilter is "mixed" or "series")
        {
            results.AddRange(await GetTraktMediaAsync(
                "shows",
                "tv",
                clientId,
                cancellationToken));
        }

        return results
        .OrderByDescending(item => item.Score)
        .ThenBy(item => item.TmdbId)
        .Select((item, index) => item with { Rank = index + 1 })
        .ToList();
    }

    private static async Task<List<WorldTop10ExternalItem>>
    GetTraktMediaAsync(
        string endpoint,
        string mediaType,
        string clientId,
        CancellationToken cancellationToken)
    {
        var results = new List<WorldTop10ExternalItem>();
        var seen = new HashSet<long>();

        int? totalPages = null;

        for (int page = 1; page <= MaxTraktPages; page++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string url =
            $"https://api.trakt.tv/{endpoint}/watched/monthly" +
            $"?page={page}&limit={TraktPageSize}";


            using var request = new HttpRequestMessage(
                HttpMethod.Get, url);

            request.Headers.Add("trakt-api-version", "2");
            request.Headers.Add("trakt-api-key", clientId);
            request.Headers.UserAgent.ParseAdd("TrendingShelf/0.1.0.0");

            request.Content = new ByteArrayContent(Array.Empty<byte>());
            request.Content.Headers.ContentType =
            new System.Net.Http.Headers.MediaTypeHeaderValue(
                "application/json");

            using HttpResponseMessage response =
            await Http.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                string errorBody = await response.Content.ReadAsStringAsync(
                    cancellationToken);

                throw new HttpRequestException(
                    $"Trakt API retornou HTTP {(int)response.StatusCode} " +
                    $"({response.ReasonPhrase}). Resposta: " +
                    errorBody[..Math.Min(errorBody.Length, 500)]);
            }


            if (response.Headers.TryGetValues(
                "X-Pagination-Page-Count",
                out IEnumerable<string>? values))
            {
                string? value = values.FirstOrDefault();

                if (int.TryParse(
                    value,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int pageCount))
                {
                    totalPages = pageCount;

                    if (totalPages > MaxTraktPages)
                    {
                        throw new InvalidOperationException(
                            $"O Trakt retornou mais de {MaxTraktPages} páginas. " +
                            "A atualização foi interrompida para evitar um ranking incompleto.");
                    }
                }
            }

            await using Stream stream =
            await response.Content.ReadAsStreamAsync(cancellationToken);

            using JsonDocument document =
            await JsonDocument.ParseAsync(
                stream,
                cancellationToken: cancellationToken);

            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException(
                    $"Resposta inesperada do Trakt ({endpoint}).");
            }

            JsonElement items = document.RootElement;

            if (items.GetArrayLength() == 0)
                break;

            foreach (JsonElement entry in items.EnumerateArray())
            {
                if (!entry.TryGetProperty(
                    "watcher_count", out JsonElement watcherElement) ||
                    watcherElement.ValueKind != JsonValueKind.Number ||
                    !watcherElement.TryGetInt32(out int watcherCount))
                    continue;

                string mediaProperty =
                mediaType == "movie" ? "movie" : "show";

                if (!entry.TryGetProperty(
                    mediaProperty, out JsonElement media))
                    continue;

                if (!media.TryGetProperty(
                    "ids", out JsonElement ids))
                    continue;

                if (!ids.TryGetProperty(
                    "tmdb", out JsonElement tmdbElement) ||
                    tmdbElement.ValueKind != JsonValueKind.Number ||
                    !tmdbElement.TryGetInt64(out long tmdbId))
                    continue;

                if (!seen.Add(tmdbId))
                    continue;

                results.Add(new WorldTop10ExternalItem(
                    tmdbId,
                    mediaType,
                    watcherCount,
                    results.Count + 1));
            }

            if (totalPages.HasValue && page >= totalPages.Value)
                break;

            if (page == MaxTraktPages)
            {
                throw new InvalidOperationException(
                    "Limite de segurança de páginas do Trakt atingido. " +
                    "A atualização foi interrompida.");
            }
        }

        return results;
    }

    private static bool MatchesMediaType(
        string mediaType,
        string filter)
    {
        return filter switch
        {
            "mixed" => true,
            "movies" => mediaType == "movie",
            "series" => mediaType == "tv",
            _ => true
        };
    }
}
