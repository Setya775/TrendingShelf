# TrendingShelf

**TrendingShelf** is a Jellyfin plugin that brings trending movies and TV
series to your home screen, showing only titles available in your own
Jellyfin library.

It combines external popularity data with your local media collection,
so you can discover popular content without displaying titles you cannot
watch.

## Features

- Daily and weekly popularity rankings powered by TMDB.
- Monthly watched rankings powered by Trakt.
- Mixed movie and TV series rankings.
- Optional filtering by movies or TV series.
- Results limited to items available in the Jellyfin library.
- Respects individual user item visibility.
- Home screen integration through Home Screen Sections.
- Portrait-oriented poster display.
- Optional CSS styling with large ranking numbers.
- Scheduled ranking refresh and local caching.

## Screenshots

<p align="center">
  <img src="screenshots/withoutcss.png" alt="Without CSS" width="100%">
  <br>
  <em>Without CSS</em>
</p>

<p align="center">
  <img src="screenshots/withcss.png" alt="With CSS" width="100%">
  <br>
  <em>With CSS</em>
</p>

## Requirements

- Jellyfin 12.4
- Home Screen Sections ([https://github.com/IAmParadox27/jellyfin-plugin-home-sections](https://github.com/IAmParadox27/jellyfin-plugin-home-sections))
- TMDB API key for daily and weekly rankings.
- Trakt Client ID for monthly rankings.

## Installation

1. Add `https://raw.githubusercontent.com/Setya775/TrendingShelf/main/manifest.json` to your plugin repositories.
2. Install `TrendingShelf` from the Catalogue.
3. Restart Jellyfin.
4. Open the TrendingShelf plugin configuration page.
5. Configure your TMDB API key or Trakt Client ID.
6. Save the settings.
7. Force refresh your webpage (or app) and verify the TrendingShelf section.
8. [Optional CSS](https://github.com/Setya775/TrendingShelf#optional-css)

See [Build and Installation](docs/BUILD-AND-INSTALL.md) for development
and installation details.

## Configuration

TrendingShelf uses external services to obtain popularity information.

| Setting | Purpose |
| --- | --- |
| TMDB API Key | Daily and weekly popularity data |
| Trakt Client ID | Monthly watched ranking |
| Media Type | Mixed, movies, or series |

API credentials are configured in the Jellyfin plugin settings.
Do not commit API keys, tokens, or private credentials to this repository.

## Ranking sources

| Ranking | Source | Metric |
| --- | --- | --- |
| Daily | TMDB | Daily trending |
| Weekly | TMDB | Weekly trending |
| Monthly | Trakt | Monthly watchers |

Ranked titles are matched against TMDB provider IDs in the Jellyfin
library. Only matching and accessible library items are returned.

The monthly ranking uses Trakt's monthly watched data.

## Home Screen Sections integration

TrendingShelf registers its home screen section through the
Home Screen Sections plugin integration.

The section uses the existing GUID:

`a91f3e8a-7b42-4c19-9d65-2f8b6e1a503c`

This identifier is intentionally preserved for compatibility with
existing installations.

See [HSS Integration](docs/HSS-INTEGRATION.md).

## Optional CSS

To install it, go to **Dashboard > Branding > Custom CSS** and paste:

```css
@import url('https://cdn.jsdelivr.net/gh/Setya775/trendingshelf@main/web/trendingshelf.css');
```

It adds visual ranking numbers to the poster cards.

## Building from source

Requirements:

- .NET SDK 10.
- Jellyfin 12.4-compatible development dependencies.

Build:

```bash
dotnet restore src/WorldTop10.Plugin/WorldTop10.Plugin.csproj

dotnet build src/WorldTop10.Plugin/WorldTop10.Plugin.csproj \
  -c Release --no-restore
```

The internal assembly name remains `WorldTop10` to preserve compatibility
with existing installations. The public project name is TrendingShelf.

## Project structure

```text
src/
  WorldTop10.Plugin/
    Configuration/
    Integration/
    Services/
    Tasks/
docs/
web/
release/
```

## Privacy and security

- API credentials must be configured locally in Jellyfin.
- Never publish API keys, tokens, or private server configuration.
- Ranking results are restricted to the authenticated user's accessible
  library items.

## License

This project is licensed under the MIT License.
See `LICENSE`.

## Author

Created and maintained by Setya.
