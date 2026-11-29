# Build and Installation — TrendingShelf

## Requirements

- Debian 13 x64 (or another supported Linux environment).
- .NET SDK 10.
- Jellyfin 12.4.
- Home Screen Sections plugin 3.0.4.0 or compatible.

## Build

From the repository root:

```bash
dotnet restore src/WorldTop10.Plugin/WorldTop10.Plugin.csproj

dotnet build src/WorldTop10.Plugin/WorldTop10.Plugin.csproj \
  -c Release --no-restore
```

The plugin assembly is named `WorldTop10.dll` for compatibility with
existing installations. The public plugin name is TrendingShelf.

## Installation

1. Back up the existing plugin directory.
2. Stop the Jellyfin service.
3. Install the plugin assembly and its metadata in the Jellyfin plugin directory.
4. Start Jellyfin.
5. Configure the TMDB API key and Trakt Client ID in the plugin settings.
6. Verify the plugin logs and the TrendingShelf section on the home screen.

Home Screen Sections must be installed separately.

## Home Screen Sections

TrendingShelf registers its home screen section through the
Home Screen Sections plugin integration.

The section uses Portrait display mode and the existing section GUID.
Do not change the GUID when updating the plugin.

## CSS

The optional ranking-number styling is provided in:

`web/trendingshelf.css`

It can be hosted from a versioned GitHub release through jsDelivr.
Use a pinned release version rather than the moving `main` branch.

## Rollback

1. Stop Jellyfin.
2. Restore the previous plugin directory from backup.
3. Start Jellyfin.

Do not remove Home Screen Sections or other unrelated plugins.
