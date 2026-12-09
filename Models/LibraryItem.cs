using System.Text.Json.Serialization;

namespace SeriesWatcher.Models;

public sealed class LibraryItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Title { get; set; }
    public string? DisplayTitle { get; set; }
    public required string FolderPath { get; set; }
    public LibraryKind Kind { get; set; } = LibraryKind.Series;
    public string? LastPlayedFilePath { get; set; }
    public int LastPositionSeconds { get; set; }
    public DateTimeOffset? LastPlayedAt { get; set; }
    public int PlayCount { get; set; }
    public List<EpisodeProgress> Episodes { get; set; } = [];

    [JsonIgnore]
    public string EffectiveTitle =>
        string.IsNullOrWhiteSpace(DisplayTitle) ? Title : DisplayTitle;
}
