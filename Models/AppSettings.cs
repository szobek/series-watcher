namespace SeriesWatcher.Models;

public sealed class AppSettings
{
    public string? PreferredPlayerPath { get; set; }
    public List<LibraryItem> Libraries { get; set; } = [];
}
