using System.Diagnostics;

namespace SeriesWatcher.Services;

public interface IPlaybackTracker
{
    bool HasReading { get; }
    int LastKnownSeconds { get; }
    int? DurationSeconds { get; }
    bool LooksFinished { get; }
    /// <summary>Current media path/URI/filename reported by the player, if known.</summary>
    string? CurrentMediaPath { get; }

    string ExtraArguments { get; }

    Task SeekToAsync(int seconds, CancellationToken cancellationToken = default);

    Task TrackUntilExitAsync(
        Process process,
        int initialSeekSeconds = 0,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default);
}
