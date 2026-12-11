# Series Watcher

A small Windows desktop app that lets you **resume series and movies** where you left off — from local folders, with your installed media player.

[![Release](https://img.shields.io/github/v/release/szobek/series-watcher)](https://github.com/szobek/series-watcher/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

**Current version:** [v0.5.1](https://github.com/szobek/series-watcher/releases/tag/v0.5.1)

![Series Watcher main window](docs/screenshots/main.png)

## Why?

When series and movies live on your PC (downloaded folders), it’s easy to lose track of *where you were*: which episode, which minute. Series Watcher:

1. Scans your folders
2. Remembers the episode **and** the timestamp
3. Continues with one click in your chosen player (recommended: VLC)

## Install

1. Download the latest `SeriesWatcher-v*-win-x64.zip` from [Releases](https://github.com/szobek/series-watcher/releases)
2. Extract it anywhere
3. Run `SeriesWatcher.exe`

Self-contained build — **no** separate .NET runtime required.

### Recommended player

For the full experience, install [VLC media player](https://www.videolan.org/vlc/) (free). With VLC you get:

- resume from the saved position (seek)
- automatic position tracking while playing
- next episodes queued in the playlist
- sidecar subtitle hand-off

The app also has a direct **Download VLC** link.

## Quick start

1. **Add folder** — pick the root folder of a series or movie  
2. Choose a **media player** (VLC recommended)  
3. Click **Continue now** / **Play**  
4. When you stop, progress is saved (automatically with VLC)

## Features (v0.5)

### Continue watching

A highlighted card at the top of the main window shows where you left off: title, episode, timestamp. One button continues immediately.

### Library, search, filters

- Add multiple folders (series or movies)
- Search by title
- Filter: **All** / **New** / **In progress** / **Watched**
- Status labels and a progress bar on every item
- Clean display titles (torrent / scene tags stripped), **rename** (F2 / right-click)

### Progress and resume

- Per-episode progress: part + time (e.g. `S01E04 · 7:38`)
- **Continue** from the saved position
- **Next episode** / **Restart from beginning**
- Manual **Save position…** dialog
- **Fingerprint**: progress survives renames (not tied only to the filename)

### VLC integration

- Position read and seek over the HTTP interface
- Next episodes queued automatically in the playlist
- Sidecar `.srt` / `.ass` subtitles passed through when found
- Without VLC, other installed players can still be used (more limited resume)

### Statistics

![Watching statistics](docs/screenshots/stats.png)

Optional window for library status:

- total recorded watch time
- series / movie counts
- finished / in-progress status
- watched episode count

### Language and themes

- Language: **English** (default) / **Magyar** — switchable in the header, saved
- Themes: **Midnight**, **Forest**, **Amber**, **Daylight**

### Convenience

| Key     | Action        |
|---------|---------------|
| `Enter` | Continue      |
| `N`     | Next episode  |
| `S`     | Statistics    |
| `F2`    | Rename        |

- **Tray icon**: minimizing sends the app to the tray (X still closes the app)
- Dark, readable UI
- Settings: `%LocalAppData%\SeriesWatcher\settings.json`
- Crash log: `%LocalAppData%\SeriesWatcher\crash.log`

## Screenshots

| Main window | Statistics |
|-------------|------------|
| ![Main window](docs/screenshots/main.png) | ![Statistics](docs/screenshots/stats.png) |

## Data and privacy

- Everything stays **local** on your machine
- No account, no cloud, no external metadata API (TMDB, etc.)
- Library paths and progress are stored in `settings.json`

## Development

### Requirements

- Windows 10/11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Commands

```powershell
dotnet restore
dotnet build
dotnet run --project SeriesWatcher.csproj
dotnet test SeriesWatcher.sln
```

### Publish (single-file)

```powershell
dotnet publish SeriesWatcher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

### Project layout (short)

```
SeriesWatcher/
├── MainWindow.xaml(.cs)     # main UI
├── StatsWindow.xaml(.cs)    # statistics
├── Models/                  # LibraryItem, progress, settings
├── Services/                # scanner, VLC, progress, subtitles, fingerprint
├── ViewModels/              # lists, progress bars
└── SeriesWatcher.Tests/     # xUnit tests
```

## Changelog

### [v0.5.1](https://github.com/szobek/series-watcher/releases/tag/v0.5.1)

- Playback race / restart progress / VLC playlist save fixes
- Atomic settings save + backup, search debounce, localization polish

### [v0.5.0](https://github.com/szobek/series-watcher/releases/tag/v0.5.0)

- Language picker: **English** (default) / **Magyar**
- Full UI localization (menus, dialogs, status)

### [v0.4.2](https://github.com/szobek/series-watcher/releases/tag/v0.4.2)

- Rename titles (button + F2)
- Right-click context menu on the library list

### [v0.4.1](https://github.com/szobek/series-watcher/releases/tag/v0.4.1)

- Daylight / primary button contrast fixed
- Taller main window and dialogs (`SizeToContent`)

### [v0.4.0](https://github.com/szobek/series-watcher/releases/tag/v0.4.0)

- Selectable UI themes: Midnight, Forest, Amber, Daylight (persisted)
- DynamicResource brushes; Continue watching panel follows the theme

### [v0.3.1](https://github.com/szobek/series-watcher/releases/tag/v0.3.1)

- Letter keys in the search box (`N`, `S`) no longer trigger hotkeys; `Enter` still continues

### [v0.3.0](https://github.com/szobek/series-watcher/releases/tag/v0.3.0)

- Continue watching, search, filters, progress bars
- VLC playlist / queue, fingerprint, subtitles, clean titles
- Statistics, tray, hotkeys
- Startup crash fix (`ProgressBar` OneWay binding)

### [v0.2.0](https://github.com/szobek/series-watcher/releases/tag/v0.2.0)

- “Where you left off” indicator + timestamp, VLC HTTP seek / position read

### [v0.1.x](https://github.com/szobek/series-watcher/releases)

- First public release: folder + player, basic resume

## License

[MIT](LICENSE)
