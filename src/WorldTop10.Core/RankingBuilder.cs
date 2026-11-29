namespace WorldTop10.Core;

/// <summary>
/// Cruza popularidade mundial com IDs TMDB da biblioteca local.
/// Como o TMDB calcula popularidade de filmes e TV de maneiras diferentes,
/// usa posição relativa (percentil) dentro de cada lista, não os valores brutos.
/// </summary>
public static class RankingBuilder
{
    public static IReadOnlyList<RankedLibraryItem> Build(
        IEnumerable<TmdbPopularItem> movies,
        IEnumerable<TmdbPopularItem> tv,
        IEnumerable<LocalLibraryItem> localItems,
        int take = 10)
    {
        if (take < 1) throw new ArgumentOutOfRangeException(nameof(take));

        var localByKey = localItems
            .Where(x => x.TmdbId > 0)
            .GroupBy(x => (x.Kind, x.TmdbId))
            .ToDictionary(g => g.Key, g => g.First());

        var candidates = new List<(LocalLibraryItem Local, TmdbPopularItem Tmdb, double Score)>();

        AddMatches(movies, MediaKind.Movie);
        AddMatches(tv, MediaKind.Tv);

        return candidates
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Tmdb.Popularity)
            .Take(take)
            .Select((x, index) => new RankedLibraryItem(x.Local, x.Tmdb, x.Score, index + 1))
            .ToArray();

        void AddMatches(IEnumerable<TmdbPopularItem> source, MediaKind expectedKind)
        {
            var list = source.Where(x => x.Kind == expectedKind).ToList();
            var count = list.Count;
            if (count == 0) return;

            foreach (var item in list)
            {
                if (!localByKey.TryGetValue((expectedKind, item.TmdbId), out var local))
                    continue;

                // 1º lugar aproxima-se de 1.0; posições inferiores recebem score menor.
                // Usa a posição global acumulada entre páginas.
                var absolutePosition = ((item.SourcePage - 1) * 20) + item.PositionInSource;
                var score = 1.0 - ((double)(absolutePosition - 1) / Math.Max(1, count * 20 - 1));
                candidates.Add((local, item, score));
            }
        }
    }
}
