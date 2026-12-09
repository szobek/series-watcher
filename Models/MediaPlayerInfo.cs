namespace SeriesWatcher.Models;

public sealed class MediaPlayerInfo
{
    public required string Name { get; init; }
    public required string ExecutablePath { get; init; }
    public string? ArgumentsTemplate { get; init; }

    public override string ToString() => Name;
}
