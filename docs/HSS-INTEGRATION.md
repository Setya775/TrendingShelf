# Home Screen Sections Integration

TrendingShelf integrates with the Jellyfin Home Screen Sections plugin.

## Compatibility

- Jellyfin target ABI: 12.4.0.0
- Home Screen Sections: 3.0.4.0 or compatible

Home Screen Sections must be installed separately.

## Registration

TrendingShelf locates the loaded Home Screen Sections assembly and
registers its section through reflection.

The registration payload includes:

- Section GUID: `a91f3e8a-7b42-4c19-9d65-2f8b6e1a503c`
- Display name: `TrendingShelf`
- Route: `home`
- Results class: `WorldTop10.ResultsHandler`
- Results method: `GetResults`

The existing GUID and internal assembly identifiers are intentionally
preserved for compatibility with existing installations.

## Results

The results handler provides a mixed ranking of movies and series,
with options for daily, weekly, and monthly rankings.

Results are limited to items available in the Jellyfin library and
respect the authenticated user's item visibility permissions.

## Display

The section is designed for Portrait display mode.

Optional visual ranking numbers are provided by:

`web/trendingshelf.css`

The stylesheet uses the section GUID selector, so the GUID must remain
unchanged.
