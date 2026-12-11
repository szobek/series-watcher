namespace SeriesWatcher.Models;

public sealed class AppSettings
{
    public string? PreferredPlayerPath { get; set; }
    /// <summary>UI téma azonosító (midnight, forest, amber, daylight).</summary>
    public string ThemeId { get; set; } = "midnight";
    /// <summary>UI nyelv (en, hu). Alapértelmezés: angol.</summary>
    public string LanguageId { get; set; } = "en";
    public List<LibraryItem> Libraries { get; set; } = [];
    /// <summary>Összes rögzített nézési idő másodpercben (statisztikához).</summary>
    public long TotalWatchedSeconds { get; set; }
}
