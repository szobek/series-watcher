using System.Windows;
using SeriesWatcher.Services;

namespace SeriesWatcher;

public partial class StatsWindow : Window
{
    public StatsWindow(WatchStatistics stats)
    {
        InitializeComponent();
        LifetimeLabel.Text = stats.LifetimeWatchedLabel;
        LineLibraries.Text = $"Könyvtár: {stats.LibraryCount} ({stats.SeriesCount} sorozat, {stats.MovieCount} film)";
        LineCompleted.Text = $"Kész cím: {stats.CompletedTitles}";
        LineInProgress.Text = $"Folyamatban: {stats.InProgressTitles}";
        LineEpisodes.Text = $"Megnézett epizód/film: {stats.EpisodesWatched}";
        LineTracked.Text = $"Aktuális progress alapján: {stats.TrackedLabel}";
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
