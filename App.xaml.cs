using System.IO;
using System.Windows;
using System.Windows.Threading;
using SeriesWatcher.Services;
using MessageBox = System.Windows.MessageBox;

namespace SeriesWatcher;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var settings = new StorageService().Load();
            LocalizationService.Current.SetLanguage(settings.LanguageId);
            new ThemeService().Apply(settings.ThemeId);
        }
        catch
        {
            // Theme/language apply is best-effort before MainWindow loads.
        }

        DispatcherUnhandledException += (_, args) =>
        {
            Log("Dispatcher", args.Exception);
            MessageBox.Show(
                args.Exception.Message,
                LocalizationService.Current.T("error.title"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                Log("Unhandled", ex);
            }
        };
    }

    private static void Log(string source, Exception ex)
    {
        try
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SeriesWatcher");
            Directory.CreateDirectory(folder);
            File.AppendAllText(
                Path.Combine(folder, "crash.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {source}: {ex}\n\n");
        }
        catch
        {
            // ignore logging failures
        }
    }
}
