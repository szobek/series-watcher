namespace SeriesWatcher.Models;

public sealed class AppSettings
{
    public string? PreferredPlayerPath { get; set; }
    public List<LibraryItem> Libraries { get; set; } = [];
    /// <summary>Összes rögzített nézési idő másodpercben (statisztikához).</summary>
    public long TotalWatchedSeconds { get; set; }
}
