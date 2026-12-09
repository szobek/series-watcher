namespace SeriesWatcher.Models;

public sealed class VideoEntry
{
    public required string FilePath { get; init; }
    public required string FileName { get; init; }
    public int? Season { get; init; }
    public int? Episode { get; init; }
    public string DisplayName { get; init; } = string.Empty;
}
