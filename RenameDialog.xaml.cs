using System.Windows;
using MessageBox = System.Windows.MessageBox;

namespace SeriesWatcher;

public partial class RenameDialog : Window
{
    public RenameDialog(string currentTitle)
    {
        InitializeComponent();
        TitleBox.Text = currentTitle;
        TitleBox.SelectAll();
        Loaded += (_, _) => TitleBox.Focus();
    }

    public string NewTitle { get; private set; } = string.Empty;

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var title = TitleBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            MessageBox.Show(
                "A cím nem lehet üres.",
                "Series Watcher",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        NewTitle = title;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
