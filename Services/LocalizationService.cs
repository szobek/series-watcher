using SeriesWatcher.Models;

namespace SeriesWatcher.Services;

public sealed class LocalizationService
{
    public const string DefaultLanguageId = "en";

    private static readonly IReadOnlyList<AppLanguage> LanguagesList =
    [
        new() { Id = "en", DisplayName = "English" },
        new() { Id = "hu", DisplayName = "Magyar" }
    ];

    public static LocalizationService Current { get; } = new();

    /// <summary>Tests that mutate <see cref="Current"/> should lock on this.</summary>
    public static object SyncRoot { get; } = new();

    public IReadOnlyList<AppLanguage> Languages => LanguagesList;

    public string CurrentId { get; private set; } = DefaultLanguageId;

    public AppLanguage GetLanguage(string? languageId)
    {
        var id = string.IsNullOrWhiteSpace(languageId)
            ? DefaultLanguageId
            : languageId.Trim().ToLowerInvariant();
        return LanguagesList.FirstOrDefault(l => l.Id == id) ?? LanguagesList[0];
    }

    public void SetLanguage(string? languageId)
    {
        CurrentId = GetLanguage(languageId).Id;
    }

    public string T(string key)
    {
        var map = MapFor(CurrentId);
        if (map.TryGetValue(key, out var value))
        {
            return value;
        }

        if (En.TryGetValue(key, out var fallback))
        {
            return fallback;
        }

        return key;
    }

    private static Dictionary<string, string> MapFor(string languageId) =>
        languageId.Equals("hu", StringComparison.OrdinalIgnoreCase) ? Hu : En;

    public string Format(string key, params object[] args) => string.Format(T(key), args);

    private static Dictionary<string, string> En { get; } = new()
    {
        ["app.tagline"] = "Pick up series and movies right where you left off.",
        ["label.theme"] = "Theme",
        ["label.language"] = "Language",
        ["btn.stats"] = "Statistics",
        ["btn.add_folder"] = "Add folder",
        ["continue.badge"] = "CONTINUE WATCHING",
        ["btn.continue_now"] = "Continue now",

        ["label.player"] = "Media player",
        ["btn.refresh"] = "Refresh",
        ["link.vlc"] = "Download VLC (free)",
        ["search.tooltip"] = "Search library",
        ["filter.all"] = "All",
        ["filter.new"] = "New",
        ["filter.in_progress"] = "In progress",
        ["filter.watched"] = "Watched",
        ["library.title"] = "Library",
        ["menu.continue"] = "Continue / Play",
        ["menu.next"] = "Next episode",
        ["menu.rename"] = "Rename…",
        ["menu.save_position"] = "Save position…",
        ["menu.remove"] = "Remove from list",
        ["detail.none"] = "Nothing selected",
        ["detail.none_hint"] = "Add a series or movie folder to get started.",
        ["btn.continue"] = "Continue",
        ["btn.start"] = "Play",
        ["btn.next"] = "Next episode",
        ["btn.restart"] = "Restart from beginning",
        ["btn.save_position"] = "Save position…",
        ["btn.rename"] = "Rename…",
        ["label.episodes"] = "Episodes / files",
        ["btn.remove"] = "Remove from list",
        ["shortcuts"] = "Enter: continue · N: next · F2: rename · S: statistics",
        ["status.ready"] = "Ready.",
        ["status.settings_loaded"] = "Settings loaded. Enter = continue, N = next.",
        ["status.init_error"] = "Startup error — details: %LocalAppData%\\SeriesWatcher\\crash.log",
        ["status.init_error_title"] = "Startup error:\n{0}",
        ["status.renamed"] = "Renamed: {0}",
        ["status.added"] = "{0} added.",
        ["status.removed"] = "{0} removed.",
        ["status.players_refreshed"] = "Media players refreshed.",
        ["status.theme"] = "Theme: {0}",
        ["status.playing"] = "Playing: {0} @ {1}",
        ["status.playing_sub"] = " · subtitle",
        ["status.playing_vlc"] = "Playing: {0} · {1} (VLC)",
        ["status.play_failed"] = "Playback failed.",
        ["status.playback_busy"] = "Playback already in progress.",
        ["error.player_missing"] = "The selected media player was not found.",
        ["error.video_missing"] = "The video file was not found.",
        ["status.position_saved"] = "Position saved: {0}",
        ["status.episode_done_vlc"] = "Episode done (VLC). {0}",
        ["status.progress_saved_vlc"] = "Progress saved from VLC: {0}",
        ["msg.app_title"] = "Series Watcher",
        ["msg.folder_exists"] = "This folder is already in your library.",
        ["msg.kind_prompt"] = "Add as a series?\n\nYes = series\nNo = movie",
        ["msg.no_videos"] = "No video files found in this folder. Add it anyway?",
        ["msg.pick_folder"] = "Choose a series or movie folder",
        ["msg.seek_unsupported"] = "This player cannot start from a timestamp.\nChoose VLC (recommended).",
        ["msg.playback_error"] = "Playback error",
        ["msg.remove_confirm"] = "Remove from list: {0}?",
        ["progress.not_started"] = "Progress: not started yet",
        ["progress.start"] = "Start: {0}",
        ["progress.at"] = "Progress: {0} · {1}",
        ["progress.done"] = "done",
        ["progress.where"] = "Progress: {0} · {1}",
        ["progress.no_files"] = "No playable video files in this folder.",
        ["hint.vlc"] = "VLC: position is automatic; next episodes go into the playlist. Enter = continue, N = next.",
        ["kind.series"] = "Series",
        ["kind.movie"] = "Movie",
        ["status.new"] = "New",
        ["status.in_progress"] = "In progress",
        ["status.watched"] = "Watched",
        ["rename.title"] = "Rename",
        ["rename.heading"] = "Display title",
        ["rename.hint"] = "This only changes the name in the list — the folder name stays the same.",
        ["rename.empty"] = "Title cannot be empty.",
        ["btn.cancel"] = "Cancel",
        ["btn.save"] = "Save",
        ["position.title"] = "Where did you leave off?",
        ["position.heading"] = "Saved position",
        ["position.timestamp"] = "Timestamp (mm:ss or hh:mm:ss)",
        ["position.finished"] = "Episode finished — jump to next",
        ["position.invalid"] = "Invalid time format. Example: 12:34 or 1:05:00",
        ["stats.title"] = "Statistics",
        ["stats.heading"] = "Watching statistics",
        ["stats.lifetime"] = "total recorded watch time",
        ["stats.library"] = "Library: {0} ({1} {2}, {3} {4})",
        ["stats.word_series"] = "series",
        ["stats.word_movie"] = "movie",
        ["stats.word_movies"] = "movies",
        ["stats.completed"] = "Finished titles: {0}",
        ["stats.in_progress"] = "In progress: {0}",
        ["stats.episodes"] = "Watched episodes/movies: {0}",
        ["stats.tracked"] = "Based on current progress: {0}",
        ["stats.hours_zero"] = "0 h",
        ["stats.hours"] = "{0} h",
        ["btn.close"] = "Close",
        ["error.title"] = "Series Watcher error",
        ["tray.open"] = "Open",
        ["tray.exit"] = "Exit",
        ["tray.balloon"] = "Running in the tray. Double-click or right-click to open."
    };

    private static Dictionary<string, string> Hu { get; } = new()
    {
        ["app.tagline"] = "Folytasd a sorozatot vagy filmet ott, ahol abbahagytad.",
        ["label.theme"] = "Téma",
        ["label.language"] = "Nyelv",
        ["btn.stats"] = "Statisztika",
        ["btn.add_folder"] = "Mappa hozzáadása",
        ["continue.badge"] = "FOLYTATÁS",
        ["btn.continue_now"] = "Folytatás most",
        ["label.player"] = "Médialejátszó",
        ["btn.refresh"] = "Frissítés",
        ["link.vlc"] = "VLC letöltése (ingyenes)",
        ["search.tooltip"] = "Keresés a könyvtárban",
        ["filter.all"] = "Összes",
        ["filter.new"] = "Új",
        ["filter.in_progress"] = "Folyamatban",
        ["filter.watched"] = "Megnézve",
        ["library.title"] = "Könyvtár",
        ["menu.continue"] = "Folytatás / Indítás",
        ["menu.next"] = "Következő rész",
        ["menu.rename"] = "Átnevezés…",
        ["menu.save_position"] = "Pozíció mentése…",
        ["menu.remove"] = "Eltávolítás a listából",
        ["detail.none"] = "Nincs kijelölve",
        ["detail.none_hint"] = "Adj hozzá egy sorozat- vagy filmmappát a kezdéshez.",
        ["btn.continue"] = "Folytatás",
        ["btn.start"] = "Indítás",
        ["btn.next"] = "Következő rész",
        ["btn.restart"] = "Újrakezdés az elejétől",
        ["btn.save_position"] = "Pozíció mentése…",
        ["btn.rename"] = "Átnevezés…",
        ["label.episodes"] = "Epizódok / fájlok",
        ["btn.remove"] = "Eltávolítás a listából",
        ["shortcuts"] = "Enter: folytatás · N: következő · F2: átnevezés · S: statisztika",
        ["status.ready"] = "Készen áll.",
        ["status.settings_loaded"] = "Beállítások betöltve. Enter = folytatás, N = következő.",
        ["status.init_error"] = "Indítási hiba — részletek: %LocalAppData%\\SeriesWatcher\\crash.log",
        ["status.init_error_title"] = "Indítási hiba:\n{0}",
        ["status.renamed"] = "Átnevezve: {0}",
        ["status.added"] = "{0} hozzáadva.",
        ["status.removed"] = "{0} eltávolítva.",
        ["status.players_refreshed"] = "Médialejátszók frissítve.",
        ["status.theme"] = "Téma: {0}",
        ["status.playing"] = "Lejátszás: {0} @ {1}",
        ["status.playing_sub"] = " · felirat",
        ["status.playing_vlc"] = "Lejátszás: {0} · {1} (VLC)",
        ["status.play_failed"] = "Lejátszás sikertelen.",
        ["status.playback_busy"] = "Már fut egy lejátszás.",
        ["error.player_missing"] = "A kiválasztott médialejátszó nem található.",
        ["error.video_missing"] = "A videófájl nem található.",
        ["status.position_saved"] = "Pozíció mentve: {0}",
        ["status.episode_done_vlc"] = "Rész kész (VLC). {0}",
        ["status.progress_saved_vlc"] = "Progress mentve VLC-ből: {0}",
        ["msg.app_title"] = "Series Watcher",
        ["msg.folder_exists"] = "Ez a mappa már szerepel a könyvtárban.",
        ["msg.kind_prompt"] = "Sorozatként adod hozzá?\n\nIgen = sorozat\nNem = film",
        ["msg.no_videos"] = "A mappában nem található videófájl. Mégis hozzáadod?",
        ["msg.pick_folder"] = "Sorozat- vagy filmmappa kiválasztása",
        ["msg.seek_unsupported"] = "Ez a médialejátszó nem tud időbélyegtől indítani.\nVálaszd a VLC-t (ajánlott).",
        ["msg.playback_error"] = "Lejátszási hiba",
        ["msg.remove_confirm"] = "Eltávolítod a listából: {0}?",
        ["progress.not_started"] = "Hol tartasz: még nem indult",
        ["progress.start"] = "Kezdés: {0}",
        ["progress.at"] = "Hol tartasz: {0} · {1}",
        ["progress.done"] = "kész",
        ["progress.where"] = "Hol tartasz: {0} · {1}",
        ["progress.no_files"] = "Nincs lejátszható videófájl a mappában.",
        ["hint.vlc"] = "VLC: pozíció automatikus, következő részek a lejátszási listában. Enter = folytatás, N = következő.",
        ["kind.series"] = "Sorozat",
        ["kind.movie"] = "Film",
        ["status.new"] = "Új",
        ["status.in_progress"] = "Folyamatban",
        ["status.watched"] = "Megnézve",
        ["rename.title"] = "Átnevezés",
        ["rename.heading"] = "Megjelenített cím",
        ["rename.hint"] = "Ez csak a listában látszik — a mappa neve nem változik.",
        ["rename.empty"] = "A cím nem lehet üres.",
        ["btn.cancel"] = "Mégse",
        ["btn.save"] = "Mentés",
        ["position.title"] = "Hol tartottál?",
        ["position.heading"] = "Mentett pozíció",
        ["position.timestamp"] = "Időbélyeg (mm:ss vagy óó:pp:mm)",
        ["position.finished"] = "Kész a rész — ugrás a következőre",
        ["position.invalid"] = "Érvénytelen időformátum. Példa: 12:34 vagy 1:05:00",
        ["stats.title"] = "Statisztika",
        ["stats.heading"] = "Nézési statisztika",
        ["stats.lifetime"] = "összes rögzített nézési idő",
        ["stats.library"] = "Könyvtár: {0} ({1} {2}, {3} {4})",
        ["stats.word_series"] = "sorozat",
        ["stats.word_movie"] = "film",
        ["stats.word_movies"] = "film",
        ["stats.completed"] = "Kész cím: {0}",
        ["stats.in_progress"] = "Folyamatban: {0}",
        ["stats.episodes"] = "Megnézett epizód/film: {0}",
        ["stats.tracked"] = "Aktuális progress alapján: {0}",
        ["stats.hours_zero"] = "0 óra",
        ["stats.hours"] = "{0} óra",
        ["btn.close"] = "Bezárás",
        ["error.title"] = "Series Watcher hiba",
        ["tray.open"] = "Megnyitás",
        ["tray.exit"] = "Kilépés",
        ["tray.balloon"] = "A tálcán fut. Dupla kattintás vagy jobb klikk: megnyitás."
    };
}
