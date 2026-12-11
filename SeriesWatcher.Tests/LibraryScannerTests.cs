using System.IO;
using FluentAssertions;
using SeriesWatcher.Models;
using SeriesWatcher.Services;
using SeriesWatcher.Tests.Helpers;

namespace SeriesWatcher.Tests;

public class LibraryScannerTests : IDisposable
{
    private readonly TempLibraryFixture _fx = new();
    private readonly LibraryScanner _scanner = new();
    private readonly ProgressService _progress = new();

    public void Dispose() => _fx.Dispose();

    [Fact]
    public void Scan_returns_empty_for_missing_folder()
    {
        _scanner.Scan(Path.Combine(_fx.Root, "missing")).Should().BeEmpty();
    }

    [Fact]
    public void Scan_finds_nested_videos_and_ignores_non_video()
    {
        var series = _fx.CreateFolder("MyShow");
        _fx.CreateFile(@"MyShow\Season 01\Show.S01E02.mkv");
        _fx.CreateFile(@"MyShow\Season 01\Show.S01E01.mp4");
        _fx.CreateFile(@"MyShow\Season 01\readme.txt");

        var videos = _scanner.Scan(series);
        videos.Should().HaveCount(2);
        videos[0].FileName.Should().Be("Show.S01E01.mp4");
    }

    [Fact]
    public void ResolveResumeVideo_starts_at_first_when_never_played()
    {
        var videos = CreateSeriesVideos();
        var item = new LibraryItem { Title = "Show", FolderPath = _fx.Root, Kind = LibraryKind.Series };
        _progress.ResolveResumeVideo(item, videos)!.FileName.Should().Be("Show.S01E01.mkv");
    }

    [Fact]
    public void ResolveNextTarget_skips_to_following_episode()
    {
        var videos = CreateSeriesVideos();
        var item = new LibraryItem { Title = "Show", FolderPath = _fx.Root, Kind = LibraryKind.Series };
        _progress.Upsert(item, videos[0], 10, 100);

        _scanner.ResolveNextTarget(item, videos, _progress)!.FileName.Should().Be("Show.S01E02.mkv");
    }

    [Fact]
    public void ResolveNextTarget_returns_null_when_no_later_unwatched()
    {
        var videos = CreateSeriesVideos();
        var item = new LibraryItem { Title = "Show", FolderPath = _fx.Root, Kind = LibraryKind.Series };
        foreach (var video in videos)
        {
            _progress.Upsert(item, video, 100, 100, forceWatched: true);
        }

        item.LastPlayedFilePath = videos[^1].FilePath;
        _scanner.ResolveNextTarget(item, videos, _progress).Should().BeNull();
    }

    [Fact]
    public void GetQueueFrom_returns_following_files()
    {
        var videos = CreateSeriesVideos();
        var queue = _scanner.GetQueueFrom(videos, videos[1], max: 5);
        queue.Select(v => v.FileName).Should().Equal("Show.S01E02.mkv", "Show.S01E03.mkv");
    }

    private IReadOnlyList<VideoEntry> CreateSeriesVideos()
    {
        var series = _fx.CreateFolder("Show");
        _fx.CreateFile(@"Show\Show.S01E01.mkv");
        _fx.CreateFile(@"Show\Show.S01E02.mkv");
        _fx.CreateFile(@"Show\Show.S01E03.mkv");
        return _scanner.Scan(series);
    }
}
