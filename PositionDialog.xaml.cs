using System.Windows;
using SeriesWatcher.Services;
using MessageBox = System.Windows.MessageBox;

namespace SeriesWatcher;

public partial class PositionDialog : Window
{
    public PositionDialog(string fileLabel, int initialSeconds, bool showFinishedOption)
    {
        InitializeComponent();
        var loc = LocalizationService.Current;
        Title = loc.T("position.title");
        HeadingText.Text = loc.T("position.heading");
        TimestampLabel.Text = loc.T("position.timestamp");
        FinishedCheck.Content = loc.T("position.finished");
        CancelButton.Content = loc.T("btn.cancel");
        SaveButton.Content = loc.T("btn.save");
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
                LocalizationService.Current.T("position.invalid"),
                LocalizationService.Current.T("msg.app_title"),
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
