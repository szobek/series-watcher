using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using System.Windows.Threading;
using Microsoft.Win32;
using SeriesWatcher.Models;
using SeriesWatcher.Services;
using SeriesWatcher.ViewModels;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;
using MessageBox = System.Windows.MessageBox;

namespace SeriesWatcher;

public partial class MainWindow : Window
{
    private readonly StorageService _storage = new();
    private readonly LibraryScanner _scanner = new();
    private readonly MediaPlayerDetector _playerDetector = new();
    private readonly PlayerLauncher _launcher = new();
    private readonly ProgressService _progress = new();
    private readonly StatsService _stats = new();
    private readonly ThemeService _themes = new();
    private readonly LocalizationService _loc = LocalizationService.Current;

    private AppSettings _settings = new();
    private readonly ObservableCollection<LibraryItemViewModel> _libraries = [];
    private IReadOnlyList<VideoEntry> _currentVideos = [];
    private LibraryItemViewModel? _continueTarget;
    private Forms.NotifyIcon? _tray;
    private bool _uiReady;
    private bool _themeComboReady;
    private bool _languageComboReady;
    private int _playbackGate;
    private DispatcherTimer? _filterDebounce;

    public MainWindow()
    {
        InitializeComponent();
        LibraryList.ItemsSource = _libraries;
        Loaded += (_, _) => InitializeApp();
    }

    private void InitializeApp()
    {
        try
        {
            _settings = _storage.Load();
            NormalizeLibraryTitles();
            ApplyLanguage(_settings.LanguageId, save: false, refreshUi: false);
            ApplyTheme(_settings.ThemeId, save: false);
            InitLanguageCombo();
            InitThemeCombo();
            ApplyUiLanguage();
            _uiReady = true;
            RefreshPlayers();
            ReloadLibraries();
            SetupTray();
            SetStatus(_loc.T("status.settings_loaded"));
        }
        catch (Exception ex)
        {
            _uiReady = true;
            MessageBox.Show(
                _loc.Format("status.init_error_title", ex.Message),
                _loc.T("msg.app_title"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            SetStatus(_loc.T("status.init_error"));
            try
            {
                var folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "SeriesWatcher");
                Directory.CreateDirectory(folder);
                File.AppendAllText(Path.Combine(folder, "crash.log"), $"[{DateTime.Now}] Init: {ex}\n\n");
            }
            catch
            {
                // ignore
            }
        }
    }

    private void NormalizeLibraryTitles()
    {
        var changed = false;
        foreach (var item in _settings.Libraries)
        {
            if (string.IsNullOrWhiteSpace(item.DisplayTitle))
            {
                item.DisplayTitle = TitleCleaner.FromFolderName(item.FolderPath);
                changed = true;
            }
        }

        if (changed)
        {
            _storage.Save(_settings);
        }
    }

    private void SetupTray()
    {
        try
        {
            _tray = new Forms.NotifyIcon
            {
                Visible = true,
                Text = _loc.T("msg.app_title"),
                Icon = Drawing.SystemIcons.Application
            };
            _tray.DoubleClick += (_, _) => Dispatcher.BeginInvoke(RestoreFromTray);

            var menu = new Forms.ContextMenuStrip();
            RebuildTrayMenu(menu);
            _tray.ContextMenuStrip = menu;
        }
        catch
        {
            _tray?.Dispose();
            _tray = null;
        }
    }

    private void RebuildTrayMenu(Forms.ContextMenuStrip menu)
    {
        menu.Items.Clear();
        menu.Items.Add(_loc.T("btn.continue_now"), null, (_, _) => Dispatcher.BeginInvoke(new Action(() => ContinueWatching_Click(this, new RoutedEventArgs()))));
        menu.Items.Add(_loc.T("tray.open"), null, (_, _) => Dispatcher.BeginInvoke(RestoreFromTray));
        menu.Items.Add(_loc.T("btn.stats"), null, (_, _) => Dispatcher.BeginInvoke(new Action(() => Stats_Click(this, new RoutedEventArgs()))));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(_loc.T("tray.exit"), null, (_, _) => Dispatcher.BeginInvoke(new Action(Close)));
    }

    private void RestoreFromTray()
    {
        ShowInTaskbar = true;
        Show();
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
    }

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        // Csak a minimalizálás megy a tálcára — az X gomb ténylegesen kilép.
        if (WindowState == WindowState.Minimized)
        {
            Hide();
            ShowInTaskbar = false;
            _tray?.ShowBalloonTip(
                2000,
                _loc.T("msg.app_title"),
                _loc.T("tray.balloon"),
                Forms.ToolTipIcon.Info);
        }
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _tray?.Dispose();
        _tray = null;
    }

    private void RefreshPlayers()
    {
        var players = _playerDetector.DetectInstalledPlayers().ToList();
        // Seek-képes lejátszók előre, VLC legelőre.
        players = players
            .OrderByDescending(p => PlayerKindDetector.Detect(p.ExecutablePath) == PlayerKind.Vlc)
            .ThenByDescending(p => PlayerKindDetector.SupportsSeek(PlayerKindDetector.Detect(p.ExecutablePath)))
            .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        PlayerCombo.ItemsSource = players;
        if (players.Count == 0)
        {
            PlayerCombo.SelectedItem = null;
            return;
        }

        MediaPlayerInfo? preferred = null;
        if (!string.IsNullOrWhiteSpace(_settings.PreferredPlayerPath))
        {
            preferred = players.FirstOrDefault(p =>
                string.Equals(p.ExecutablePath, _settings.PreferredPlayerPath, StringComparison.OrdinalIgnoreCase));
        }

        // Ha a mentett preferencia nem tud seekelni, de van VLC, váltsunk VLC-re.
        if (preferred is not null &&
            !PlayerKindDetector.SupportsSeek(PlayerKindDetector.Detect(preferred.ExecutablePath)))
        {
            var vlc = players.FirstOrDefault(p => PlayerKindDetector.Detect(p.ExecutablePath) == PlayerKind.Vlc);
            if (vlc is not null)
            {
                preferred = vlc;
                _settings.PreferredPlayerPath = vlc.ExecutablePath;
                _storage.Save(_settings);
            }
        }

        preferred ??= players.FirstOrDefault(p => PlayerKindDetector.Detect(p.ExecutablePath) == PlayerKind.Vlc)
                      ?? players.FirstOrDefault(p => PlayerKindDetector.SupportsSeek(PlayerKindDetector.Detect(p.ExecutablePath)))
                      ?? players[0];

        PlayerCombo.SelectedItem = preferred;
    }

    private void ReloadLibraries(Guid? selectId = null)
    {
        var keepId = selectId
                     ?? (LibraryList.SelectedItem as LibraryItemViewModel)?.Item.Id
                     ?? _continueTarget?.Item.Id;

        _filterDebounce?.Stop();
        ApplyLibraryFilter(keepId);
        UpdateContinueWatching();
    }

    private void ApplyLibraryFilter(Guid? selectId = null)
    {
        if (!_uiReady || SearchBox is null || FilterCombo is null || LibraryList is null)
        {
            return;
        }

        var query = SearchBox.Text?.Trim() ?? string.Empty;
        var filter = GetSelectedFilter();

        _libraries.Clear();
        foreach (var item in _settings.Libraries.OrderByDescending(l => l.LastPlayedAt ?? DateTimeOffset.MinValue))
        {
            if (string.IsNullOrWhiteSpace(item.DisplayTitle))
            {
                item.DisplayTitle = TitleCleaner.FromFolderName(item.FolderPath);
            }

            var videos = _scanner.Scan(item.FolderPath);
            var status = _progress.GetStatus(item, videos);
            if (filter != LibraryFilter.All)
            {
                var wanted = filter switch
                {
                    LibraryFilter.New => LibraryStatus.New,
                    LibraryFilter.InProgress => LibraryStatus.InProgress,
                    LibraryFilter.Watched => LibraryStatus.Watched,
                    _ => status
                };
                if (status != wanted)
                {
                    continue;
                }
            }

            if (!string.IsNullOrWhiteSpace(query))
            {
                var hay = $"{item.EffectiveTitle} {item.FolderPath} {item.Title}";
                if (!hay.Contains(query, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
            }

            var resume = _progress.ResolveResumeVideo(item, videos);
            var fraction = resume is null ? 0 : _progress.GetFraction(_progress.Find(item, resume));
            if (status == LibraryStatus.Watched)
            {
                fraction = 1;
            }

            _libraries.Add(new LibraryItemViewModel(item, BuildProgressLabel(item, resume), status, fraction));
        }

        if (selectId is Guid id)
        {
            LibraryList.SelectedItem = _libraries.FirstOrDefault(vm => vm.Item.Id == id);
        }
        else if (_libraries.Count > 0 && LibraryList.SelectedItem is null)
        {
            LibraryList.SelectedIndex = 0;
        }
        else if (_libraries.Count == 0)
        {
            ClearDetails();
        }
    }

    private LibraryFilter GetSelectedFilter()
    {
        if (FilterCombo.SelectedItem is ComboBoxItem { Tag: string tag } &&
            Enum.TryParse<LibraryFilter>(tag, out var filter))
        {
            return filter;
        }

        return LibraryFilter.All;
    }

    private void UpdateContinueWatching()
    {
        _continueTarget = _settings.Libraries
            .Select(item =>
            {
                var videos = _scanner.Scan(item.FolderPath);
                var status = _progress.GetStatus(item, videos);
                if (status == LibraryStatus.Watched || videos.Count == 0)
                {
                    return null;
                }

                var resume = _progress.ResolveResumeVideo(item, videos);
                if (resume is null)
                {
                    return null;
                }

                return new
                {
                    Item = item,
                    Resume = resume,
                    Seconds = _progress.GetResumeSeconds(item, resume),
                    Last = item.LastPlayedAt ?? DateTimeOffset.MinValue
                };
            })
            .Where(x => x is not null)
            .OrderByDescending(x => x!.Last)
            .Select(x =>
            {
                var videos = _scanner.Scan(x!.Item.FolderPath);
                var status = _progress.GetStatus(x.Item, videos);
                return new LibraryItemViewModel(
                    x.Item,
                    BuildProgressLabel(x.Item, x.Resume),
                    status,
                    _progress.GetFraction(_progress.Find(x.Item, x.Resume)));
            })
            .FirstOrDefault();

        if (_continueTarget is null)
        {
            ContinueWatchingPanel.Visibility = Visibility.Collapsed;
            return;
        }

        var videos = _scanner.Scan(_continueTarget.Item.FolderPath);
        var resume = _progress.ResolveResumeVideo(_continueTarget.Item, videos)!;
        var seconds = _progress.GetResumeSeconds(_continueTarget.Item, resume);

        ContinueWatchingPanel.Visibility = Visibility.Visible;
        ContinueTitle.Text = _continueTarget.Title;
        ContinueSubtitle.Text = $"{resume.DisplayName} · {PlaybackTime.Format(seconds)}";
    }

    private string BuildProgressLabel(LibraryItem item, VideoEntry? resume)
    {
        if (resume is null || string.IsNullOrWhiteSpace(item.LastPlayedFilePath) && _progress.Find(item, resume) is null)
        {
            var first = resume;
            return first is null
                ? _loc.T("progress.not_started")
                : _loc.Format("progress.start", TitleCleaner.ShortFileLabel(first.FilePath));
        }

        var progress = _progress.Find(item, resume);
        var time = PlaybackTime.Format(progress?.PositionSeconds ?? item.LastPositionSeconds);
        var label = TitleCleaner.ShortFileLabel(resume.FilePath);
        if (progress?.Watched == true)
        {
            return _loc.Format("progress.at", label, _loc.T("progress.done"));
        }

        return _loc.Format("progress.where", label, time);
    }

    private void SearchOrFilter_Changed(object sender, RoutedEventArgs e)
    {
        if (!_uiReady)
        {
            return;
        }

        // Debounce search typing; apply filter changes promptly via same timer.
        _filterDebounce ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(280) };
        _filterDebounce.Stop();
        _filterDebounce.Tick -= FilterDebounce_Tick;
        _filterDebounce.Tick += FilterDebounce_Tick;
        _filterDebounce.Start();
    }

    private void FilterDebounce_Tick(object? sender, EventArgs e)
    {
        _filterDebounce?.Stop();
        ApplyLibraryFilter();
        UpdateContinueWatching();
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

    private void LibraryList_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e) => Continue_Click(sender, e);

    private void LibraryList_PreviewMouseRightButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;
        while (source is not null && source is not ListBoxItem)
        {
            source = System.Windows.Media.VisualTreeHelper.GetParent(source);
        }

        if (source is ListBoxItem item)
        {
            item.IsSelected = true;
            item.Focus();
        }
    }

    private void ShowDetails(LibraryItemViewModel vm)
    {
        DetailTitle.Text = vm.Title;
        DetailSubtitle.Text = $"{vm.KindLabel} · {vm.StatusLabel} · {vm.FolderPath}";
        RenameButton.IsEnabled = true;

        _currentVideos = _scanner.Scan(vm.Item.FolderPath);
        EpisodeList.ItemsSource = _currentVideos
            .Select(v =>
            {
                var p = _progress.Find(vm.Item, v);
                return new EpisodeRowViewModel(v, p, _progress.GetFraction(p));
            })
            .ToList();

        var resume = _progress.ResolveResumeVideo(vm.Item, _currentVideos);
        if (resume is null)
        {
            ProgressLabel.Text = _loc.T("progress.no_files");
            ResumeHintLabel.Text = string.Empty;
            SetActionEnabled(false);
            return;
        }

        var seconds = _progress.GetResumeSeconds(vm.Item, resume);
        var hasProgress = _progress.Find(vm.Item, resume) is not null || !string.IsNullOrWhiteSpace(vm.Item.LastPlayedFilePath);
        ProgressLabel.Text = hasProgress
            ? _loc.Format("progress.where", resume.DisplayName, PlaybackTime.Format(seconds))
            : _loc.Format("progress.start", resume.DisplayName);
        ResumeHintLabel.Text = _loc.T("hint.vlc");

        SetActionEnabled(true);
        ContinueButton.Content = hasProgress && seconds > 0 ? _loc.T("btn.continue") : _loc.T("btn.start");
        NextButton.Visibility = vm.Item.Kind == LibraryKind.Series ? Visibility.Visible : Visibility.Collapsed;
        SavePositionButton.IsEnabled = hasProgress;
    }

    private void SetActionEnabled(bool enabled)
    {
        ContinueButton.IsEnabled = enabled;
        NextButton.IsEnabled = enabled;
        RestartButton.IsEnabled = enabled;
        SavePositionButton.IsEnabled = enabled;
    }

    private void ClearDetails()
    {
        if (!_uiReady || DetailTitle is null)
        {
            return;
        }

        DetailTitle.Text = _loc.T("detail.none");
        DetailSubtitle.Text = _loc.T("detail.none_hint");
        ProgressLabel.Text = string.Empty;
        ResumeHintLabel.Text = string.Empty;
        EpisodeList.ItemsSource = null;
        _currentVideos = [];
        SetActionEnabled(false);
        RenameButton.IsEnabled = false;
        ContinueButton.Content = _loc.T("btn.continue");
        NextButton.Visibility = Visibility.Visible;
    }

    private void Rename_Click(object sender, RoutedEventArgs e)
    {
        if (GetSelectedItem() is not { } vm)
        {
            return;
        }

        var dialog = new RenameDialog(vm.Item.EffectiveTitle) { Owner = this };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        vm.Item.DisplayTitle = dialog.NewTitle;
        _storage.Save(_settings);
        ReloadLibraries(vm.Item.Id);
        SetStatus(_loc.Format("status.renamed", dialog.NewTitle));
    }

    private void AddLibrary_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = _loc.T("msg.pick_folder") };
        if (dialog.ShowDialog() != true || string.IsNullOrWhiteSpace(dialog.FolderName))
        {
            return;
        }

        var folder = dialog.FolderName;
        if (_settings.Libraries.Any(l => string.Equals(l.FolderPath, folder, StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show(_loc.T("msg.folder_exists"), _loc.T("msg.app_title"),
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var kindChoice = MessageBox.Show(
            _loc.T("msg.kind_prompt"),
            _loc.T("msg.app_title"), MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        if (kindChoice is MessageBoxResult.Cancel or MessageBoxResult.None)
        {
            return;
        }

        var videos = _scanner.Scan(folder);
        if (videos.Count == 0)
        {
            var proceed = MessageBox.Show(_loc.T("msg.no_videos"),
                _loc.T("msg.app_title"), MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (proceed != MessageBoxResult.Yes)
            {
                return;
            }
        }

        var item = new LibraryItem
        {
            Title = new DirectoryInfo(folder).Name,
            DisplayTitle = TitleCleaner.FromFolderName(folder),
            FolderPath = folder,
            Kind = kindChoice == MessageBoxResult.Yes ? LibraryKind.Series : LibraryKind.Movie
        };

        _settings.Libraries.Add(item);
        _storage.Save(_settings);
        ReloadLibraries(item.Id);
        SetStatus(_loc.Format("status.added", item.EffectiveTitle));
    }

    private void ContinueWatching_Click(object sender, RoutedEventArgs e)
    {
        if (_continueTarget is null)
        {
            return;
        }

        LibraryList.SelectedItem = _libraries.FirstOrDefault(vm => vm.Item.Id == _continueTarget.Item.Id)
                                   ?? _continueTarget;
        Continue_Click(sender, e);
    }

    private void Continue_Click(object sender, RoutedEventArgs e)
    {
        if (GetSelectedItem() is not { } vm)
        {
            return;
        }

        var target = _progress.ResolveResumeVideo(vm.Item, _currentVideos.Count > 0 ? _currentVideos : _scanner.Scan(vm.Item.FolderPath));
        if (target is null)
        {
            return;
        }

        _currentVideos = _currentVideos.Count > 0 ? _currentVideos : _scanner.Scan(vm.Item.FolderPath);
        _ = PlayAsync(vm.Item, target, _progress.GetResumeSeconds(vm.Item, target), promptPositionOnExit: true);
    }

    private void Next_Click(object sender, RoutedEventArgs e)
    {
        if (GetSelectedItem() is not { } vm)
        {
            return;
        }

        _currentVideos = _currentVideos.Count > 0 ? _currentVideos : _scanner.Scan(vm.Item.FolderPath);
        var target = _scanner.ResolveNextTarget(vm.Item, _currentVideos, _progress);
        if (target is null)
        {
            return;
        }

        _ = PlayAsync(vm.Item, target, 0, promptPositionOnExit: true);
    }

    private void Restart_Click(object sender, RoutedEventArgs e)
    {
        if (GetSelectedItem() is not { } vm)
        {
            return;
        }

        _currentVideos = _currentVideos.Count > 0 ? _currentVideos : _scanner.Scan(vm.Item.FolderPath);
        var target = _progress.ResolveResumeVideo(vm.Item, _currentVideos);
        if (target is null)
        {
            return;
        }

        _ = PlayAsync(vm.Item, target, 0, promptPositionOnExit: true);
    }

    private void SavePosition_Click(object sender, RoutedEventArgs e)
    {
        if (GetSelectedItem() is not { } vm)
        {
            return;
        }

        _currentVideos = _currentVideos.Count > 0 ? _currentVideos : _scanner.Scan(vm.Item.FolderPath);
        var resume = _progress.ResolveResumeVideo(vm.Item, _currentVideos);
        if (resume is null)
        {
            return;
        }

        PromptAndSavePosition(vm.Item, resume, allowAdvance: vm.Item.Kind == LibraryKind.Series);
    }

    private void EpisodeList_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (GetSelectedItem() is not { } vm || EpisodeList.SelectedItem is not EpisodeRowViewModel row)
        {
            return;
        }

        _ = PlayAsync(vm.Item, row.Video, _progress.GetResumeSeconds(vm.Item, row.Video), promptPositionOnExit: true);
    }

    private LibraryItemViewModel? GetSelectedItem() => LibraryList.SelectedItem as LibraryItemViewModel;

    private async Task PlayAsync(LibraryItem item, VideoEntry video, int startSeconds, bool promptPositionOnExit)
    {
        if (Interlocked.CompareExchange(ref _playbackGate, 1, 0) != 0)
        {
            SetStatus(_loc.T("status.playback_busy"));
            return;
        }

        IPlaybackTracker? tracker = null;
        try
        {
            Process? process;
            var queue = _scanner.GetQueueFrom(_currentVideos.Count > 0 ? _currentVideos : _scanner.Scan(item.FolderPath), video)
                .Skip(1)
                .Select(v => v.FilePath)
                .ToList();
            var subtitle = SubtitleFinder.FindBesideVideo(video.FilePath);

            if (PlayerCombo.SelectedItem is MediaPlayerInfo player)
            {
                var kind = PlayerKindDetector.Detect(player.ExecutablePath);
                if (startSeconds > 0 && !PlayerKindDetector.SupportsSeek(kind))
                {
                    MessageBox.Show(
                        _loc.T("msg.seek_unsupported"),
                        _loc.T("msg.app_title"), MessageBoxButton.OK, MessageBoxImage.Warning);
                }

                var launch = _launcher.Launch(
                    player,
                    video.FilePath,
                    startSeconds,
                    enablePositionTracking: true,
                    subtitlePath: subtitle,
                    queueAfter: kind is PlayerKind.Vlc or PlayerKind.Mpv ? queue : null);
                process = launch.Process;
                tracker = launch.Tracker;
            }
            else
            {
                process = _launcher.LaunchWithSystemDefault(video.FilePath);
            }

            if (process is null)
            {
                SetStatus(_loc.T("status.play_failed"));
                return;
            }

            // Don't wipe resume until the player is actually running.
            if (startSeconds <= 0)
            {
                _progress.Upsert(item, video, 0, durationSeconds: null);
            }
            else
            {
                _progress.MarkPlaying(item, video);
            }

            _storage.Save(_settings);
            ReloadLibraries(item.Id);
            SetStatus(_loc.Format("status.playing", video.DisplayName, PlaybackTime.Format(startSeconds)) +
                      (subtitle is null ? string.Empty : _loc.T("status.playing_sub")));

            if (!promptPositionOnExit)
            {
                return;
            }

            using var cts = new CancellationTokenSource();
            Task? trackTask = null;
            if (tracker is not null)
            {
                var uiProgress = new Progress<int>(seconds =>
                {
                    if (IsLoaded)
                    {
                        SetStatus(_loc.Format("status.playing_vlc", video.DisplayName, PlaybackTime.Format(seconds)));
                    }
                });
                trackTask = tracker.TrackUntilExitAsync(process, startSeconds, uiProgress, cts.Token);
            }

            await process.WaitForExitAsync();
            cts.Cancel();
            if (trackTask is not null)
            {
                try { await trackTask; }
                catch (OperationCanceledException) { }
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
            MessageBox.Show(ex.Message, _loc.T("msg.playback_error"), MessageBoxButton.OK, MessageBoxImage.Error);
            SetStatus(_loc.T("status.play_failed"));
        }
        finally
        {
            (tracker as IDisposable)?.Dispose();
            Interlocked.Exchange(ref _playbackGate, 0);
        }
    }

    private void ApplyTrackedPosition(LibraryItem item, VideoEntry startedVideo, IPlaybackTracker tracker)
    {
        var video = ResolveTrackedVideo(item, startedVideo, tracker.CurrentMediaPath) ?? startedVideo;
        var previous = _progress.Find(item, video)?.PositionSeconds
                       ?? (string.Equals(item.LastPlayedFilePath, video.FilePath, StringComparison.OrdinalIgnoreCase)
                           ? item.LastPositionSeconds
                           : 0);
        var delta = Math.Max(0, tracker.LastKnownSeconds - previous);
        _settings.TotalWatchedSeconds += delta;

        var saved = _progress.Upsert(item, video, tracker.LastKnownSeconds, tracker.DurationSeconds,
            forceWatched: tracker.LooksFinished ? true : null);

        if (saved.Watched && item.Kind == LibraryKind.Series)
        {
            var next = _scanner.ResolveNextTarget(item, _currentVideos, _progress);
            if (next is not null &&
                !string.Equals(next.FilePath, video.FilePath, StringComparison.OrdinalIgnoreCase))
            {
                item.LastPlayedFilePath = next.FilePath;
                item.LastPositionSeconds = 0;
            }
        }

        _storage.Save(_settings);
        ReloadLibraries(item.Id);
        SetStatus(saved.Watched
            ? _loc.Format("status.episode_done_vlc", TitleCleaner.ShortFileLabel(video.FilePath))
            : _loc.Format("status.progress_saved_vlc", PlaybackTime.Format(saved.PositionSeconds)));
    }

    private VideoEntry? ResolveTrackedVideo(LibraryItem item, VideoEntry fallback, string? mediaPath)
    {
        if (string.IsNullOrWhiteSpace(mediaPath))
        {
            return fallback;
        }

        var videos = _currentVideos.Count > 0 ? _currentVideos : _scanner.Scan(item.FolderPath);
        var decoded = Uri.UnescapeDataString(mediaPath.Replace('/', '\\'));
        var byPath = videos.FirstOrDefault(v =>
            string.Equals(v.FilePath, decoded, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(v.FilePath, mediaPath, StringComparison.OrdinalIgnoreCase) ||
            v.FilePath.EndsWith(decoded, StringComparison.OrdinalIgnoreCase) ||
            Path.GetFileName(v.FilePath).Equals(Path.GetFileName(decoded), StringComparison.OrdinalIgnoreCase) ||
            Path.GetFileName(v.FilePath).Equals(Path.GetFileName(mediaPath), StringComparison.OrdinalIgnoreCase));
        return byPath ?? fallback;
    }

    private void PromptAndSavePosition(LibraryItem item, VideoEntry video, bool allowAdvance)
    {
        var current = _progress.GetResumeSeconds(item, video);
        var dialog = new PositionDialog(video.DisplayName, current, showFinishedOption: allowAdvance) { Owner = this };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var previous = current;
        if (dialog.MarkFinished)
        {
            _settings.TotalWatchedSeconds += Math.Max(0, dialog.PositionSeconds - previous);
            _progress.Upsert(item, video, dialog.PositionSeconds, null, forceWatched: true);
            var next = _scanner.ResolveNextTarget(item, _currentVideos, _progress);
            if (next is not null &&
                !string.Equals(next.FilePath, video.FilePath, StringComparison.OrdinalIgnoreCase))
            {
                item.LastPlayedFilePath = next.FilePath;
                item.LastPositionSeconds = 0;
            }
        }
        else
        {
            _progress.Upsert(item, video, dialog.PositionSeconds, null);
            _settings.TotalWatchedSeconds += Math.Max(0, dialog.PositionSeconds - previous);
        }

        _storage.Save(_settings);
        ReloadLibraries(item.Id);
        SetStatus(_loc.Format("status.position_saved", BuildProgressLabel(item, video)));
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (GetSelectedItem() is not { } vm)
        {
            return;
        }

        if (MessageBox.Show(_loc.Format("msg.remove_confirm", vm.Title), _loc.T("msg.app_title"),
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        _settings.Libraries.RemoveAll(l => l.Id == vm.Item.Id);
        _storage.Save(_settings);
        ReloadLibraries();
        SetStatus(_loc.Format("status.removed", vm.Title));
    }

    private void Stats_Click(object sender, RoutedEventArgs e)
    {
        var stats = _stats.Compute(_settings);
        new StatsWindow(stats) { Owner = this }.ShowDialog();
    }

    private void RefreshPlayers_Click(object sender, RoutedEventArgs e)
    {
        RefreshPlayers();
        SetStatus(_loc.T("status.players_refreshed"));
    }

    private void VlcDownloadLink_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo { FileName = e.Uri.AbsoluteUri, UseShellExecute = true });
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

    private void InitThemeCombo()
    {
        ThemeCombo.ItemsSource = _themes.Themes;
        var current = _themes.GetTheme(_settings.ThemeId);
        ThemeCombo.SelectedItem = current;
        _themeComboReady = true;
    }

    private void InitLanguageCombo()
    {
        LanguageCombo.ItemsSource = _loc.Languages;
        LanguageCombo.SelectedItem = _loc.GetLanguage(_settings.LanguageId);
        _languageComboReady = true;
    }

    private void ApplyTheme(string? themeId, bool save)
    {
        var theme = _themes.GetTheme(themeId);
        _themes.Apply(theme.Id);
        _settings.ThemeId = theme.Id;
        if (save)
        {
            _storage.Save(_settings);
        }
    }

    private void ApplyLanguage(string? languageId, bool save, bool refreshUi)
    {
        var language = _loc.GetLanguage(languageId);
        _loc.SetLanguage(language.Id);
        _settings.LanguageId = language.Id;
        if (save)
        {
            _storage.Save(_settings);
        }

        if (refreshUi)
        {
            ApplyUiLanguage();
            if (_tray is not null)
            {
                _tray.Text = _loc.T("msg.app_title");
                if (_tray.ContextMenuStrip is { } menu)
                {
                    RebuildTrayMenu(menu);
                }
            }

            var selectedId = GetSelectedItem()?.Item.Id;
            ReloadLibraries(selectedId);
        }
    }

    private void ApplyUiLanguage()
    {
        TaglineText.Text = _loc.T("app.tagline");
        LanguageLabel.Text = _loc.T("label.language");
        ThemeLabel.Text = _loc.T("label.theme");
        StatsButton.Content = _loc.T("btn.stats");
        AddFolderButton.Content = _loc.T("btn.add_folder");
        ContinueBadge.Text = _loc.T("continue.badge");
        ContinueNowButton.Content = _loc.T("btn.continue_now");
        PlayerLabel.Text = _loc.T("label.player");
        RefreshPlayersButton.Content = _loc.T("btn.refresh");
        VlcDownloadRun.Text = _loc.T("link.vlc");
        SearchBox.ToolTip = _loc.T("search.tooltip");
        LibraryHeading.Text = _loc.T("library.title");
        CtxContinue.Header = _loc.T("menu.continue");
        CtxNext.Header = _loc.T("menu.next");
        CtxRename.Header = _loc.T("menu.rename");
        CtxSavePosition.Header = _loc.T("menu.save_position");
        CtxRemove.Header = _loc.T("menu.remove");
        ContinueButton.Content = _loc.T("btn.continue");
        NextButton.Content = _loc.T("btn.next");
        RestartButton.Content = _loc.T("btn.restart");
        SavePositionButton.Content = _loc.T("btn.save_position");
        RenameButton.Content = _loc.T("btn.rename");
        EpisodesHeading.Text = _loc.T("label.episodes");
        RemoveButton.Content = _loc.T("btn.remove");
        ShortcutHint.Text = _loc.T("shortcuts");
        StatusText.Text = _loc.T("status.ready");

        var selectedTag = (FilterCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? "All";
        FilterCombo.Items.Clear();
        FilterCombo.Items.Add(new ComboBoxItem { Content = _loc.T("filter.all"), Tag = "All" });
        FilterCombo.Items.Add(new ComboBoxItem { Content = _loc.T("filter.new"), Tag = "New" });
        FilterCombo.Items.Add(new ComboBoxItem { Content = _loc.T("filter.in_progress"), Tag = "InProgress" });
        FilterCombo.Items.Add(new ComboBoxItem { Content = _loc.T("filter.watched"), Tag = "Watched" });
        foreach (ComboBoxItem item in FilterCombo.Items)
        {
            if (string.Equals(item.Tag as string, selectedTag, StringComparison.Ordinal))
            {
                FilterCombo.SelectedItem = item;
                break;
            }
        }

        if (FilterCombo.SelectedItem is null && FilterCombo.Items.Count > 0)
        {
            FilterCombo.SelectedIndex = 0;
        }
    }

    private void ThemeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_themeComboReady || ThemeCombo.SelectedItem is not AppTheme theme)
        {
            return;
        }

        ApplyTheme(theme.Id, save: true);
        SetStatus(_loc.Format("status.theme", theme.DisplayName));
    }

    private void LanguageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_languageComboReady || LanguageCombo.SelectedItem is not AppLanguage language)
        {
            return;
        }

        ApplyLanguage(language.Id, save: true, refreshUi: true);
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        var typingInTextBox = Keyboard.FocusedElement is System.Windows.Controls.TextBox;

        // Enter always starts/continues playback (also from the search box).
        if (e.Key == Key.Enter)
        {
            Continue_Click(sender, e);
            e.Handled = true;
            return;
        }

        // Don't steal letter keys while typing in search.
        if (typingInTextBox)
        {
            return;
        }

        if (e.Key == Key.N)
        {
            Next_Click(sender, e);
            e.Handled = true;
        }
        else if (e.Key == Key.F2)
        {
            Rename_Click(sender, e);
            e.Handled = true;
        }
        else if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.None)
        {
            Stats_Click(sender, e);
            e.Handled = true;
        }
    }

    private void SetStatus(string message) => StatusText.Text = message;
}
