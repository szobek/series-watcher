using System.Windows;
using SeriesWatcher.Services;

namespace SeriesWatcher;

public partial class StatsWindow : Window
{
    public StatsWindow(WatchStatistics stats)
    {
        InitializeComponent();
        var loc = LocalizationService.Current;
        Title = loc.T("stats.title");
        HeadingText.Text = loc.T("stats.heading");
        LifetimeLabel.Text = stats.LifetimeWatchedLabel;
        LifetimeHint.Text = loc.T("stats.lifetime");
        var movieWord = stats.MovieCount == 1 ? loc.T("stats.word_movie") : loc.T("stats.word_movies");
        LineLibraries.Text = loc.Format(
            "stats.library",
            stats.LibraryCount,
            stats.SeriesCount,
            loc.T("stats.word_series"),
            stats.MovieCount,
            movieWord);
        LineCompleted.Text = loc.Format("stats.completed", stats.CompletedTitles);
        LineInProgress.Text = loc.Format("stats.in_progress", stats.InProgressTitles);
        LineEpisodes.Text = loc.Format("stats.episodes", stats.EpisodesWatched);
        LineTracked.Text = loc.Format("stats.tracked", stats.TrackedLabel);
        CloseButton.Content = loc.T("btn.close");
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
