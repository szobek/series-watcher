using SeriesWatcher.Models;
using SeriesWatcher.Services;

namespace SeriesWatcher.ViewModels;

public sealed class EpisodeRowViewModel
{
    public EpisodeRowViewModel(VideoEntry video, EpisodeProgress? progress, double fraction)
    {
        Video = video;
        Progress = progress;
        Fraction = fraction;
        IsWatched = progress?.Watched == true;
        PositionLabel = progress is null || (progress.PositionSeconds <= 0 && !progress.Watched)
            ? string.Empty
            : progress.Watched
                ? LocalizationService.Current.T("progress.done")
                : PlaybackTime.Format(progress.PositionSeconds);
    }

    public VideoEntry Video { get; }
    public EpisodeProgress? Progress { get; }
    public string DisplayName => Video.DisplayName;
    public double Fraction { get; }
    public bool IsWatched { get; }
    public string PositionLabel { get; }
}
