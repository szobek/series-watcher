using System.Windows;
using SeriesWatcher.Services;
using MessageBox = System.Windows.MessageBox;

namespace SeriesWatcher;

public partial class PositionDialog : Window
{
    public PositionDialog(string fileLabel, int initialSeconds, bool showFinishedOption)
    {
        InitializeComponent();
        FileLabel.Text = fileLabel;
        PositionBox.Text = PlaybackTime.Format(initialSeconds);
        FinishedCheck.Visibility = showFinishedOption ? Visibility.Visible : Visibility.Collapsed;
        PositionBox.SelectAll();
        PositionBox.Focus();
    }

    public int PositionSeconds { get; private set; }
    public bool MarkFinished { get; private set; }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!PlaybackTime.TryParse(PositionBox.Text, out var seconds))
        {
            MessageBox.Show(
                "Érvénytelen időformátum. Példa: 12:34 vagy 1:05:00",
                "Series Watcher",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        PositionSeconds = seconds;
        MarkFinished = FinishedCheck.IsChecked == true;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
