namespace WorldTop10.Core;

public enum MediaKind
{
    Movie,
    Tv
}

public sealed record TmdbPopularItem(
    int TmdbId,
    MediaKind Kind,
    string Title,
    string? OriginalTitle,
    string? PosterPath,
    DateOnly? ReleaseDate,
    double Popularity,
    int SourcePage,
    int PositionInSource);

/// <summary>Item local mínimo necessário para cruzar o catálogo do Jellyfin.</summary>
public sealed record LocalLibraryItem(
    string JellyfinItemId,
    int TmdbId,
    MediaKind Kind,
    string Name,
    string? PosterImageTag);

public sealed record RankedLibraryItem(
    LocalLibraryItem LocalItem,
    TmdbPopularItem TmdbItem,
    double CombinedScore,
    int Rank);
