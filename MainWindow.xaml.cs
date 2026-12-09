using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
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

    private void ReloadLibraries()
    {
        _libraries.Clear();
        foreach (var item in _settings.Libraries.OrderByDescending(l => l.LastPlayedAt ?? DateTimeOffset.MinValue))
        {
            _libraries.Add(new LibraryItemViewModel(item, BuildProgressLabel(item)));
        }

        if (_libraries.Count > 0)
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
            return "Új";
        }

        var name = Path.GetFileName(item.LastPlayedFilePath);
        return item.Kind == LibraryKind.Series ? $"Utolsó: {name}" : "Elkezdve";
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

        var next = _scanner.ResolveContinueTarget(vm.Item, _currentVideos);
        if (next is null)
        {
            NextEpisodeLabel.Text = "Nincs lejátszható videófájl a mappában.";
            ContinueButton.IsEnabled = false;
            ReplayButton.IsEnabled = false;
            return;
        }

        NextEpisodeLabel.Text = vm.Item.Kind == LibraryKind.Series
            ? $"Következő: {next.DisplayName}"
            : $"Lejátszás: {next.DisplayName}";

        ContinueButton.IsEnabled = true;
        ReplayButton.IsEnabled = !string.IsNullOrWhiteSpace(vm.Item.LastPlayedFilePath) || _currentVideos.Count > 0;
        ContinueButton.Content = string.IsNullOrWhiteSpace(vm.Item.LastPlayedFilePath) ? "Indítás" : "Folytatás";
    }

    private void ClearDetails()
    {
        DetailTitle.Text = "Nincs kijelölve";
        DetailSubtitle.Text = "Adj hozzá egy sorozat- vagy filmmappát a kezdéshez.";
        NextEpisodeLabel.Text = string.Empty;
        EpisodeList.ItemsSource = null;
        _currentVideos = [];
        ContinueButton.IsEnabled = false;
        ReplayButton.IsEnabled = false;
        ContinueButton.Content = "Folytatás";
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
        ReloadLibraries();
        LibraryList.SelectedItem = _libraries.FirstOrDefault(vm => vm.Item.Id == item.Id);
        SetStatus($"{item.Title} hozzáadva.");
    }

    private void Continue_Click(object sender, RoutedEventArgs e)
    {
        if (LibraryList.SelectedItem is not LibraryItemViewModel vm)
        {
            return;
        }

        var target = _scanner.ResolveContinueTarget(vm.Item, _currentVideos);
        if (target is null)
        {
            return;
        }

        Play(vm.Item, target);
    }

    private void Replay_Click(object sender, RoutedEventArgs e)
    {
        if (LibraryList.SelectedItem is not LibraryItemViewModel vm)
        {
            return;
        }

        var target = _scanner.ResolveReplayTarget(vm.Item, _currentVideos);
        if (target is null)
        {
            return;
        }

        Play(vm.Item, target);
    }

    private void Play(LibraryItem item, VideoEntry video)
    {
        try
        {
            if (PlayerCombo.SelectedItem is MediaPlayerInfo player)
            {
                _launcher.Launch(player, video.FilePath);
            }
            else
            {
                _launcher.LaunchWithSystemDefault(video.FilePath);
            }

            item.LastPlayedFilePath = video.FilePath;
            item.LastPlayedAt = DateTimeOffset.Now;
            item.PlayCount++;
            _storage.Save(_settings);

            var selectedId = item.Id;
            ReloadLibraries();
            LibraryList.SelectedItem = _libraries.FirstOrDefault(vm => vm.Item.Id == selectedId);
            SetStatus($"Lejátszás: {video.DisplayName}");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lejátszási hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            SetStatus("Lejátszás sikertelen.");
        }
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
