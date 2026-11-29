using System.Net.Http.Headers;
using System.Text.Json;

namespace WorldTop10.Core;

/// <summary>
/// Cliente TMDB v3. Passe a chave somente no servidor.
/// O endpoint popular retorna páginas ordenadas por popularidade para cada tipo.
/// </summary>
public sealed class TmdbClient(HttpClient http, string apiKey)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<TmdbPopularItem>> GetPopularAsync(
        MediaKind kind, int maxPages = 5, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("A chave da API do TMDB não foi configurada.");

        if (maxPages is < 1 or > 20)
            throw new ArgumentOutOfRangeException(nameof(maxPages), "Use entre 1 e 20 páginas.");

        var endpoint = kind == MediaKind.Movie ? "movie" : "tv";
        var results = new List<TmdbPopularItem>();

        for (var page = 1; page <= maxPages; page++)
        {
            var url = $"https://api.themoviedb.org/3/{endpoint}/popular?language=pt-BR&page={page}&api_key={Uri.EscapeDataString(apiKey)}";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var payload = await JsonSerializer.DeserializeAsync<PopularResponse>(stream, JsonOptions, cancellationToken)
                ?? throw new InvalidDataException("Resposta vazia/inválida do TMDB.");

            var position = 0;
            foreach (var item in payload.Results ?? [])
            {
                position++;
                if (item.Id <= 0) continue;

                var dateText = kind == MediaKind.Movie ? item.ReleaseDate : item.FirstAirDate;
                DateOnly? date = DateOnly.TryParse(dateText, out var parsed) ? parsed : null;
                results.Add(new TmdbPopularItem(
                    item.Id,
                    kind,
                    kind == MediaKind.Movie ? (item.Title ?? item.Name ?? "") : (item.Name ?? item.Title ?? ""),
                    kind == MediaKind.Movie ? item.OriginalTitle : item.OriginalName,
                    item.PosterPath,
                    date,
                    item.Popularity,
                    page,
                    position));
            }

            if (payload.TotalPages <= page || payload.Results is null || payload.Results.Count == 0)
                break;
        }

        return results;
    }

    private sealed class PopularResponse
    {
        public int Page { get; set; }
        public int TotalPages { get; set; }
        public List<PopularResult>? Results { get; set; }
    }

    private sealed class PopularResult
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public string? Name { get; set; }
        public string? OriginalTitle { get; set; }
        public string? OriginalName { get; set; }
        public string? PosterPath { get; set; }
        public string? ReleaseDate { get; set; }
        public string? FirstAirDate { get; set; }
        public double Popularity { get; set; }
    }
}
