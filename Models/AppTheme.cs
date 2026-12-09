namespace SeriesWatcher.Models;

public sealed class AppTheme
{
    public required string Id { get; init; }
    public required string DisplayName { get; init; }

    public override string ToString() => DisplayName;
}
