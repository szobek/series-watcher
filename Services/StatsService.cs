using SeriesWatcher.Models;

namespace SeriesWatcher.Services;

public sealed class WatchStatistics
{
    public int LibraryCount { get; init; }
    public int SeriesCount { get; init; }
    public int MovieCount { get; init; }
    public int CompletedTitles { get; init; }
    public int EpisodesWatched { get; init; }
    public int InProgressTitles { get; init; }
    public long TrackedSeconds { get; init; }
    public long LifetimeWatchedSeconds { get; init; }

    public string LifetimeWatchedLabel => FormatHours(LifetimeWatchedSeconds);
    public string TrackedLabel => FormatHours(TrackedSeconds);

    private static string FormatHours(long seconds)
    {
        var loc = LocalizationService.Current;
        if (seconds <= 0)
        {
            return loc.T("stats.hours_zero");
        }

        var hours = seconds / 3600.0;
        var formatted = hours >= 10
            ? hours.ToString("0", System.Globalization.CultureInfo.InvariantCulture)
            : hours.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        return loc.Format("stats.hours", formatted);
    }
}

public sealed class StatsService
{
    private readonly ProgressService _progress = new();
    private readonly LibraryScanner _scanner = new();

    public WatchStatistics Compute(AppSettings settings)
    {
        var completed = 0;
        var inProgress = 0;
        var episodesWatched = 0;
        long tracked = 0;

        foreach (var item in settings.Libraries)
        {
            var videos = _scanner.Scan(item.FolderPath);
            var status = _progress.GetStatus(item, videos);
            if (status == LibraryStatus.Watched)
            {
                completed++;
            }
            else if (status == LibraryStatus.InProgress)
            {
                inProgress++;
            }

            foreach (var ep in item.Episodes)
            {
                if (ep.Watched)
                {
                    episodesWatched++;
                    tracked += ep.DurationSeconds ?? 0;
                }
                else
                {
                    tracked += ep.PositionSeconds;
                }
            }
        }

        return new WatchStatistics
        {
            LibraryCount = settings.Libraries.Count,
            SeriesCount = settings.Libraries.Count(l => l.Kind == LibraryKind.Series),
            MovieCount = settings.Libraries.Count(l => l.Kind == LibraryKind.Movie),
            CompletedTitles = completed,
            InProgressTitles = inProgress,
            EpisodesWatched = episodesWatched,
            TrackedSeconds = tracked,
            LifetimeWatchedSeconds = Math.Max(settings.TotalWatchedSeconds, tracked)
        };
    }
}
