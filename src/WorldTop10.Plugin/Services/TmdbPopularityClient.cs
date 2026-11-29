
using System.Globalization;
using System.Text.Json;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;

namespace WorldTop10.Services;

public sealed class TmdbPopularityClient
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

    private readonly SemaphoreSlim _semaphore = new(4);

    public async Task<double?> GetPopularityAsync(
        BaseItem item,
        string apiKey,
        CancellationToken cancellationToken)
    {
        if (item is not Movie && item is not Series)
            return null;

        if (!item.ProviderIds.TryGetValue("Tmdb", out string? tmdbId) ||
            !long.TryParse(
                tmdbId,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out _))
            return null;

        string mediaType = item is Movie ? "movie" : "tv";

        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            string url =
                $"https://api.themoviedb.org/3/{mediaType}/{Uri.EscapeDataString(tmdbId)}?api_key={Uri.EscapeDataString(apiKey)}";

            using HttpResponseMessage response =
                await Http.GetAsync(url, cancellationToken);

            if (!response.IsSuccessStatusCode)
                return null;

            await using Stream stream =
                await response.Content.ReadAsStreamAsync(cancellationToken);

            using JsonDocument document =
                await JsonDocument.ParseAsync(
                    stream,
                    cancellationToken: cancellationToken);

            if (!document.RootElement.TryGetProperty(
                    "popularity", out JsonElement popularity))
                return null;

            return popularity.TryGetDouble(out double value)
                ? value
                : null;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return null;
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
