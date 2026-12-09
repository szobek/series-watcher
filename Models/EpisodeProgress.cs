namespace SeriesWatcher.Models;

public sealed class EpisodeProgress
{
    public string? FilePath { get; set; }
    public string? Fingerprint { get; set; }
    public int? Season { get; set; }
    public int? Episode { get; set; }
    public int PositionSeconds { get; set; }
    public int? DurationSeconds { get; set; }
    public bool Watched { get; set; }
    public DateTimeOffset? LastPlayedAt { get; set; }
    public int PlayCount { get; set; }
}
