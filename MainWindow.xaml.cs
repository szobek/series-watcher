using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using Microsoft.Win32;
using SeriesWatcher.Models;
using SeriesWatcher.Services;
using SeriesWatcher.ViewModels;

namespace SeriesWatcher;

public partial class MainWindow : Window
{
    private readonly StorageService _storage = new();
    private readonly LibraryScanner _scanner = new();
    private readonly MediaPlayerDetector _playerDetector = new();
    private readonly PlayerLauncher _launcher = new();

    private AppSettings _settings = new();
    private readonly ObservableCollection<LibraryItemViewModel> _libraries = [];
    private IReadOnlyList<VideoEntry> _currentVideos = [];

    public MainWindow()
    {
        InitializeComponent();
        LibraryList.ItemsSource = _libraries;
        Loaded += (_, _) => InitializeApp();
    }

    private void InitializeApp()
    {
        _settings = _storage.Load();
        RefreshPlayers();
        ReloadLibraries();
        SetStatus("Beállítások betöltve.");
    }

    private void RefreshPlayers()
    {
        var players = _playerDetector.DetectInstalledPlayers().ToList();
        PlayerCombo.ItemsSource = players;

        if (players.Count == 0)
        {
            PlayerCombo.SelectedItem = null;
            SetStatus("Nem található telepített médialejátszó. A rendszer alapértelmezett programja lesz használva.");
            return;
        }

        MediaPlayerInfo? preferred = null;
        if (!string.IsNullOrWhiteSpace(_settings.PreferredPlayerPath))
        {
            preferred = players.FirstOrDefault(p =>
                string.Equals(p.ExecutablePath, _settings.PreferredPlayerPath, StringComparison.OrdinalIgnoreCase));
        }

        PlayerCombo.SelectedItem = preferred ?? players[0];
    }

    private void ReloadLibraries(Guid? selectId = null)
    {
        var keepId = selectId
                     ?? (LibraryList.SelectedItem as LibraryItemViewModel)?.Item.Id
                     ?? _libraries.FirstOrDefault()?.Item.Id;

        _libraries.Clear();
        foreach (var item in _settings.Libraries.OrderByDescending(l => l.LastPlayedAt ?? DateTimeOffset.MinValue))
        {
            _libraries.Add(new LibraryItemViewModel(item, BuildProgressLabel(item)));
        }

        if (keepId is Guid id)
        {
            LibraryList.SelectedItem = _libraries.FirstOrDefault(vm => vm.Item.Id == id);
        }
        else if (_libraries.Count > 0)
        {
            LibraryList.SelectedIndex = 0;
        }
        else
        {
            ClearDetails();
        }
    }

    private string BuildProgressLabel(LibraryItem item)
    {
        if (string.IsNullOrWhiteSpace(item.LastPlayedFilePath))
        {
            return "Hol tartasz: még nem indult";
        }

        var name = Path.GetFileName(item.LastPlayedFilePath);
        var time = PlaybackTime.Format(item.LastPositionSeconds);
        return $"Hol tartasz: {name} · {time}";
    }

    private void LibraryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LibraryList.SelectedItem is not LibraryItemViewModel vm)
        {
            ClearDetails();
            return;
        }

        ShowDetails(vm);
    }

    private void ShowDetails(LibraryItemViewModel vm)
    {
        DetailTitle.Text = vm.Title;
        DetailSubtitle.Text = $"{vm.KindLabel} · {vm.FolderPath}";

        _currentVideos = _scanner.Scan(vm.Item.FolderPath);
        EpisodeList.ItemsSource = _currentVideos;

        var resume = _scanner.ResolveResumeTarget(vm.Item, _currentVideos);
        if (resume is null)
        {
            ProgressLabel.Text = "Nincs lejátszható videófájl a mappában.";
            ResumeHintLabel.Text = string.Empty;
            ContinueButton.IsEnabled = false;
            NextButton.IsEnabled = false;
            RestartButton.IsEnabled = false;
            SavePositionButton.IsEnabled = false;
            return;
        }

        var hasProgress = !string.IsNullOrWhiteSpace(vm.Item.LastPlayedFilePath);
        var time = PlaybackTime.Format(vm.Item.LastPositionSeconds);

        ProgressLabel.Text = hasProgress
            ? $"Hol tartasz: {resume.DisplayName} · {time}"
            : $"Kezdés: {resume.DisplayName}";

        ResumeHintLabel.Text = hasProgress && vm.Item.LastPositionSeconds > 0
            ? $"A Folytatás innen indít: {time}. VLC-nél a pozíció automatikusan mentődik."
            : "VLC-nél a lejátszó pozícióját automatikusan kiolvassuk és mentjük.";

        ContinueButton.IsEnabled = true;
        NextButton.IsEnabled = vm.Item.Kind == LibraryKind.Series && _currentVideos.Count > 1;
        RestartButton.IsEnabled = true;
        SavePositionButton.IsEnabled = hasProgress;
        ContinueButton.Content = hasProgress ? "Folytatás" : "Indítás";
        NextButton.Visibility = vm.Item.Kind == LibraryKind.Series ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ClearDetails()
    {
        DetailTitle.Text = "Nincs kijelölve";
        DetailSubtitle.Text = "Adj hozzá egy sorozat- vagy filmmappát a kezdéshez.";
        ProgressLabel.Text = string.Empty;
        ResumeHintLabel.Text = string.Empty;
        EpisodeList.ItemsSource = null;
        _currentVideos = [];
        ContinueButton.IsEnabled = false;
        NextButton.IsEnabled = false;
        RestartButton.IsEnabled = false;
        SavePositionButton.IsEnabled = false;
        ContinueButton.Content = "Folytatás";
        NextButton.Visibility = Visibility.Visible;
    }

    private void AddLibrary_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Sorozat- vagy filmmappa kiválasztása"
        };

        if (dialog.ShowDialog() != true || string.IsNullOrWhiteSpace(dialog.FolderName))
        {
            return;
        }

        var folder = dialog.FolderName;
        if (_settings.Libraries.Any(l =>
                string.Equals(l.FolderPath, folder, StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show("Ez a mappa már szerepel a könyvtárban.", "Series Watcher",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var kindChoice = MessageBox.Show(
            "Sorozatként adod hozzá?\n\nIgen = sorozat\nNem = film",
            "Series Watcher",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question);

        if (kindChoice is MessageBoxResult.Cancel or MessageBoxResult.None)
        {
            return;
        }

        var kind = kindChoice == MessageBoxResult.Yes ? LibraryKind.Series : LibraryKind.Movie;

        var videos = _scanner.Scan(folder);
        if (videos.Count == 0)
        {
            var proceed = MessageBox.Show(
                "A mappában nem található videófájl. Mégis hozzáadod?",
                "Series Watcher",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (proceed != MessageBoxResult.Yes)
            {
                return;
            }
        }

        var item = new LibraryItem
        {
            Title = new DirectoryInfo(folder).Name,
            FolderPath = folder,
            Kind = kind
        };

        _settings.Libraries.Add(item);
        _storage.Save(_settings);
        ReloadLibraries(item.Id);
        SetStatus($"{item.Title} hozzáadva.");
    }

    private void Continue_Click(object sender, RoutedEventArgs e)
    {
        if (LibraryList.SelectedItem is not LibraryItemViewModel vm)
        {
            return;
        }

        var target = _scanner.ResolveResumeTarget(vm.Item, _currentVideos);
        if (target is null)
        {
            return;
        }

        _ = PlayAsync(vm.Item, target, vm.Item.LastPositionSeconds, promptPositionOnExit: true);
    }

    private void Next_Click(object sender, RoutedEventArgs e)
    {
        if (LibraryList.SelectedItem is not LibraryItemViewModel vm)
        {
            return;
        }

        var target = _scanner.ResolveNextTarget(vm.Item, _currentVideos);
        if (target is null)
        {
            return;
        }

        _ = PlayAsync(vm.Item, target, startSeconds: 0, promptPositionOnExit: true);
    }

    private void Restart_Click(object sender, RoutedEventArgs e)
    {
        if (LibraryList.SelectedItem is not LibraryItemViewModel vm)
        {
            return;
        }

        var target = _scanner.ResolveResumeTarget(vm.Item, _currentVideos);
        if (target is null)
        {
            return;
        }

        _ = PlayAsync(vm.Item, target, startSeconds: 0, promptPositionOnExit: true);
    }

    private void SavePosition_Click(object sender, RoutedEventArgs e)
    {
        if (LibraryList.SelectedItem is not LibraryItemViewModel vm)
        {
            return;
        }

        var resume = _scanner.ResolveResumeTarget(vm.Item, _currentVideos);
        if (resume is null)
        {
            return;
        }

        PromptAndSavePosition(vm.Item, resume, allowAdvance: vm.Item.Kind == LibraryKind.Series);
    }

    private async Task PlayAsync(LibraryItem item, VideoEntry video, int startSeconds, bool promptPositionOnExit)
    {
        IPlaybackTracker? tracker = null;
        try
        {
            Process? process;
            MediaPlayerInfo? player = PlayerCombo.SelectedItem as MediaPlayerInfo;
            if (player is not null)
            {
                var kind = PlayerKindDetector.Detect(player.ExecutablePath);
                if (startSeconds > 0 && !PlayerKindDetector.SupportsSeek(kind))
                {
                    MessageBox.Show(
                        "Ez a médialejátszó nem tud időbélyegtől indítani.\n\n" +
                        "Válaszd a VLC-t (ajánlott), MPC-HC-t, PotPlayert vagy mpv-t, " +
                        "különben mindig az elejétől kezdődik.",
                        "Series Watcher",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }

                var launch = _launcher.Launch(player, video.FilePath, startSeconds, enablePositionTracking: true);
                process = launch.Process;
                tracker = launch.Tracker;
            }
            else
            {
                process = _launcher.LaunchWithSystemDefault(video.FilePath);
            }

            item.LastPlayedFilePath = video.FilePath;
            item.LastPositionSeconds = Math.Max(0, startSeconds);
            item.LastPlayedAt = DateTimeOffset.Now;
            item.PlayCount++;
            _storage.Save(_settings);
            ReloadLibraries(item.Id);
            SetStatus($"Lejátszás: {video.DisplayName} @ {PlaybackTime.Format(startSeconds)}");

            if (!promptPositionOnExit || process is null)
            {
                return;
            }

            using var cts = new CancellationTokenSource();
            Task? trackTask = null;
            if (tracker is not null)
            {
                var progress = new Progress<int>(seconds =>
                {
                    if (IsLoaded)
                    {
                        SetStatus($"Lejátszás: {video.DisplayName} · {PlaybackTime.Format(seconds)} (VLC)");
                    }
                });
                trackTask = tracker.TrackUntilExitAsync(process, startSeconds, progress, cts.Token);
            }

            await process.WaitForExitAsync();
            cts.Cancel();
            if (trackTask is not null)
            {
                try
                {
                    await trackTask;
                }
                catch (OperationCanceledException)
                {
                    // várható a lejátszó bezárásakor
                }
            }

            if (!IsLoaded)
            {
                return;
            }

            Activate();

            if (tracker?.HasReading == true)
            {
                ApplyTrackedPosition(item, video, tracker);
                return;
            }

            PromptAndSavePosition(item, video, allowAdvance: item.Kind == LibraryKind.Series);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lejátszási hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            SetStatus("Lejátszás sikertelen.");
        }
        finally
        {
            (tracker as IDisposable)?.Dispose();
        }
    }

    private void ApplyTrackedPosition(LibraryItem item, VideoEntry video, IPlaybackTracker tracker)
    {
        if (tracker.LooksFinished && item.Kind == LibraryKind.Series)
        {
            var next = _scanner.ResolveNextTarget(item, _currentVideos);
            if (next is not null &&
                !string.Equals(next.FilePath, video.FilePath, StringComparison.OrdinalIgnoreCase))
            {
                item.LastPlayedFilePath = next.FilePath;
                item.LastPositionSeconds = 0;
                item.LastPlayedAt = DateTimeOffset.Now;
                _storage.Save(_settings);
                ReloadLibraries(item.Id);
                SetStatus($"Rész kész (VLC). Következő: {Path.GetFileName(next.FilePath)}");
                return;
            }
        }

        item.LastPlayedFilePath = video.FilePath;
        item.LastPositionSeconds = Math.Max(0, tracker.LastKnownSeconds);
        item.LastPlayedAt = DateTimeOffset.Now;
        _storage.Save(_settings);
        ReloadLibraries(item.Id);
        SetStatus($"Pozíció mentve VLC-ből: {PlaybackTime.Format(item.LastPositionSeconds)}");
    }

    private void PromptAndSavePosition(LibraryItem item, VideoEntry video, bool allowAdvance)
    {
        var dialog = new PositionDialog(
            video.DisplayName,
            item.LastPositionSeconds,
            showFinishedOption: allowAdvance)
        {
            Owner = this
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        if (dialog.MarkFinished)
        {
            var next = _scanner.ResolveNextTarget(item, _currentVideos);
            if (next is not null &&
                !string.Equals(next.FilePath, video.FilePath, StringComparison.OrdinalIgnoreCase))
            {
                item.LastPlayedFilePath = next.FilePath;
                item.LastPositionSeconds = 0;
            }
            else
            {
                item.LastPlayedFilePath = video.FilePath;
                item.LastPositionSeconds = 0;
            }
        }
        else
        {
            item.LastPlayedFilePath = video.FilePath;
            item.LastPositionSeconds = dialog.PositionSeconds;
        }

        item.LastPlayedAt = DateTimeOffset.Now;
        _storage.Save(_settings);
        ReloadLibraries(item.Id);
        SetStatus($"Pozíció mentve: {BuildProgressLabel(item)}");
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (LibraryList.SelectedItem is not LibraryItemViewModel vm)
        {
            return;
        }

        var confirm = MessageBox.Show(
            $"Eltávolítod a listából: {vm.Title}?",
            "Series Watcher",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        _settings.Libraries.RemoveAll(l => l.Id == vm.Item.Id);
        _storage.Save(_settings);
        ReloadLibraries();
        SetStatus($"{vm.Title} eltávolítva.");
    }

    private void RefreshPlayers_Click(object sender, RoutedEventArgs e)
    {
        RefreshPlayers();
        SetStatus("Médialejátszók frissítve.");
    }

    private void VlcDownloadLink_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = e.Uri.AbsoluteUri,
            UseShellExecute = true
        });
        e.Handled = true;
    }

    private void PlayerCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PlayerCombo.SelectedItem is not MediaPlayerInfo player)
        {
            return;
        }

        if (string.Equals(_settings.PreferredPlayerPath, player.ExecutablePath, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _settings.PreferredPlayerPath = player.ExecutablePath;
        _storage.Save(_settings);
    }

    private void SetStatus(string message) => StatusText.Text = message;
}
