using System.Windows;
using SeriesWatcher.Services;
using MessageBox = System.Windows.MessageBox;

namespace SeriesWatcher;

public partial class RenameDialog : Window
{
    public RenameDialog(string currentTitle)
    {
        InitializeComponent();
        var loc = LocalizationService.Current;
        Title = loc.T("rename.title");
        HeadingText.Text = loc.T("rename.heading");
        HintText.Text = loc.T("rename.hint");
        CancelButton.Content = loc.T("btn.cancel");
        SaveButton.Content = loc.T("btn.save");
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
                LocalizationService.Current.T("rename.empty"),
                LocalizationService.Current.T("msg.app_title"),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        NewTitle = title;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
