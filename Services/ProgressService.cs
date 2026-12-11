using System.IO;
using SeriesWatcher.Models;

namespace SeriesWatcher.Services;

public sealed class ProgressService
{
    public const double WatchedThreshold = 0.9;

    public EpisodeProgress? Find(LibraryItem item, VideoEntry video, bool allowFingerprint = true)
    {
        // Gyors egyezések először — fingerprint csak ha kell (UI ne fagyjon induláskor).
        var byPath = item.Episodes.FirstOrDefault(e =>
            !string.IsNullOrWhiteSpace(e.FilePath) &&
            string.Equals(e.FilePath, video.FilePath, StringComparison.OrdinalIgnoreCase));
        if (byPath is not null)
        {
            return byPath;
        }

        if (video.Season is not null && video.Episode is not null)
        {
            var byEp = item.Episodes.FirstOrDefault(e =>
                e.Season == video.Season && e.Episode == video.Episode);
            if (byEp is not null)
            {
                return byEp;
            }
        }

        if (!allowFingerprint || item.Episodes.All(e => string.IsNullOrWhiteSpace(e.Fingerprint)))
        {
            return null;
        }

        var fingerprint = FileFingerprint.Compute(video.FilePath);
        if (string.IsNullOrWhiteSpace(fingerprint))
        {
            return null;
        }

        return item.Episodes.FirstOrDefault(e =>
            string.Equals(e.Fingerprint, fingerprint, StringComparison.OrdinalIgnoreCase));
    }

    public EpisodeProgress Upsert(
        LibraryItem item,
        VideoEntry video,
        int positionSeconds,
        int? durationSeconds,
        bool? forceWatched = null)
    {
        var existing = Find(item, video);
        if (existing is null)
        {
            existing = new EpisodeProgress();
            item.Episodes.Add(existing);
        }

        existing.FilePath = video.FilePath;
        existing.Fingerprint = FileFingerprint.Compute(video.FilePath) ?? existing.Fingerprint;
        existing.Season = video.Season;
        existing.Episode = video.Episode;
        existing.PositionSeconds = Math.Max(0, positionSeconds);
        if (durationSeconds is > 0)
        {
            existing.DurationSeconds = durationSeconds;
        }

        existing.LastPlayedAt = DateTimeOffset.Now;
        existing.PlayCount++;

        var watched = forceWatched ?? IsWatched(existing.PositionSeconds, existing.DurationSeconds);
        existing.Watched = watched;
        if (watched)
        {
            existing.PositionSeconds = 0;
        }

        item.LastPlayedFilePath = video.FilePath;
        item.LastPositionSeconds = existing.Watched ? 0 : existing.PositionSeconds;
        item.LastPlayedAt = existing.LastPlayedAt;
        item.PlayCount++;

        return existing;
    }

    public static bool IsWatched(int positionSeconds, int? durationSeconds)
    {
        if (durationSeconds is > 30)
        {
            return positionSeconds >= durationSeconds.Value * WatchedThreshold
                   || positionSeconds >= durationSeconds.Value - 20;
        }

        return false;
    }

    public LibraryStatus GetStatus(LibraryItem item, IReadOnlyList<VideoEntry> videos)
    {
        if (videos.Count == 0)
        {
            return LibraryStatus.New;
        }

        var states = videos.Select(v => Find(item, v, allowFingerprint: false)).ToList();
        if (states.All(s => s is null) &&
            string.IsNullOrWhiteSpace(item.LastPlayedFilePath) &&
            item.Episodes.Count == 0)
        {
            return LibraryStatus.New;
        }

        if (item.Kind == LibraryKind.Movie)
        {
            var first = states[0];
            if (first?.Watched == true)
            {
                return LibraryStatus.Watched;
            }

            return first is null && string.IsNullOrWhiteSpace(item.LastPlayedFilePath)
                ? LibraryStatus.New
                : LibraryStatus.InProgress;
        }

        var watchedCount = videos.Count(v => Find(item, v, allowFingerprint: false)?.Watched == true);
        if (videos.Count > 0 && watchedCount >= videos.Count)
        {
            return LibraryStatus.Watched;
        }

        if (watchedCount > 0 ||
            !string.IsNullOrWhiteSpace(item.LastPlayedFilePath) ||
            states.Any(s => s is not null && (s.PositionSeconds > 0 || s.PlayCount > 0)) ||
            item.Episodes.Any(e => e.Watched || e.PositionSeconds > 0 || e.PlayCount > 0))
        {
            return LibraryStatus.InProgress;
        }

        return LibraryStatus.New;
    }

    public double GetFraction(EpisodeProgress? progress)
    {
        if (progress is null)
        {
            return 0;
        }

        if (progress.Watched)
        {
            return 1;
        }

        if (progress.DurationSeconds is > 0)
        {
            return Math.Clamp(progress.PositionSeconds / (double)progress.DurationSeconds.Value, 0, 1);
        }

        return progress.PositionSeconds > 0 ? 0.05 : 0;
    }

    public VideoEntry? ResolveResumeVideo(LibraryItem item, IReadOnlyList<VideoEntry> videos)
    {
        if (videos.Count == 0)
        {
            return null;
        }

        // Először: folyamatban lévő (nem watched, van pozíció)
        foreach (var video in videos)
        {
            var progress = Find(item, video);
            if (progress is { Watched: false } && progress.PositionSeconds > 0)
            {
                return video;
            }
        }

        // Path / utolsó fájl
        if (!string.IsNullOrWhiteSpace(item.LastPlayedFilePath))
        {
            var byPath = videos.FirstOrDefault(v =>
                string.Equals(v.FilePath, item.LastPlayedFilePath, StringComparison.OrdinalIgnoreCase));
            if (byPath is not null)
            {
                var p = Find(item, byPath);
                if (p is not { Watched: true })
                {
                    return byPath;
                }
            }

            // Fingerprint match if path moved
            foreach (var video in videos)
            {
                var fp = FileFingerprint.Compute(video.FilePath);
                var match = item.Episodes.FirstOrDefault(e =>
                    !string.IsNullOrWhiteSpace(fp) &&
                    string.Equals(e.Fingerprint, fp, StringComparison.OrdinalIgnoreCase));
                if (match is not { Watched: true })
                {
                    if (match is not null)
                    {
                        return video;
                    }
                }
            }
        }

        // Első nem megnézett
        foreach (var video in videos)
        {
            var progress = Find(item, video);
            if (progress is not { Watched: true })
            {
                return video;
            }
        }

        return videos[0];
    }

    public int GetResumeSeconds(LibraryItem item, VideoEntry video)
    {
        var progress = Find(item, video);
        if (progress is { Watched: true })
        {
            return 0;
        }

        if (progress is not null)
        {
            return Math.Max(0, progress.PositionSeconds);
        }

        // Legacy fallback: library-level last position when path matches.
        if (!string.IsNullOrWhiteSpace(item.LastPlayedFilePath) &&
            string.Equals(item.LastPlayedFilePath, video.FilePath, StringComparison.OrdinalIgnoreCase))
        {
            return Math.Max(0, item.LastPositionSeconds);
        }

        return 0;
    }

    /// <summary>Marks a title as currently playing without wiping resume position or bumping play counts.</summary>
    public void MarkPlaying(LibraryItem item, VideoEntry video)
    {
        item.LastPlayedFilePath = video.FilePath;
        item.LastPlayedAt = DateTimeOffset.Now;
    }
}

public enum LibraryStatus
{
    New,
    InProgress,
    Watched
}
