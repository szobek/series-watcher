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
        _fx.CreateFile(@"MyShow\poster.jpg");

        var videos = _scanner.Scan(series);

        videos.Should().HaveCount(2);
        videos[0].FileName.Should().Be("Show.S01E01.mp4");
        videos[1].FileName.Should().Be("Show.S01E02.mkv");
    }

    [Fact]
    public void ResolveResumeTarget_starts_at_first_when_never_played()
    {
        var videos = CreateSeriesVideos();
        var item = new LibraryItem
        {
            Title = "Show",
            FolderPath = _fx.Root,
            Kind = LibraryKind.Series
        };

        _scanner.ResolveResumeTarget(item, videos)!.FileName.Should().Be("Show.S01E01.mkv");
    }

    [Fact]
    public void ResolveResumeTarget_returns_same_last_played_file()
    {
        var videos = CreateSeriesVideos();
        var item = new LibraryItem
        {
            Title = "Show",
            FolderPath = _fx.Root,
            Kind = LibraryKind.Series,
            LastPlayedFilePath = videos[1].FilePath,
            LastPositionSeconds = 125
        };

        _scanner.ResolveResumeTarget(item, videos)!.FileName.Should().Be("Show.S01E02.mkv");
    }

    [Fact]
    public void ResolveResumeTarget_falls_back_when_last_file_missing()
    {
        var videos = CreateSeriesVideos();
        var item = new LibraryItem
        {
            Title = "Show",
            FolderPath = _fx.Root,
            Kind = LibraryKind.Series,
            LastPlayedFilePath = Path.Combine(_fx.Root, "deleted.mkv")
        };

        _scanner.ResolveResumeTarget(item, videos)!.FileName.Should().Be("Show.S01E01.mkv");
    }

    [Fact]
    public void ResolveNextTarget_series_returns_next_after_last_played()
    {
        var videos = CreateSeriesVideos();
        var item = new LibraryItem
        {
            Title = "Show",
            FolderPath = _fx.Root,
            Kind = LibraryKind.Series,
            LastPlayedFilePath = videos[0].FilePath
        };

        _scanner.ResolveNextTarget(item, videos)!.FileName.Should().Be("Show.S01E02.mkv");
    }

    [Fact]
    public void ResolveNextTarget_series_wraps_to_first_after_last_episode()
    {
        var videos = CreateSeriesVideos();
        var item = new LibraryItem
        {
            Title = "Show",
            FolderPath = _fx.Root,
            Kind = LibraryKind.Series,
            LastPlayedFilePath = videos[^1].FilePath
        };

        _scanner.ResolveNextTarget(item, videos)!.FileName.Should().Be("Show.S01E01.mkv");
    }

    [Fact]
    public void ResolveNextTarget_movie_returns_same_file()
    {
        var movieDir = _fx.CreateFolder("Film");
        var main = _fx.CreateFile(@"Film\Movie.mkv");
        var videos = _scanner.Scan(movieDir);
        var item = new LibraryItem
        {
            Title = "Film",
            FolderPath = movieDir,
            Kind = LibraryKind.Movie,
            LastPlayedFilePath = main,
            LastPositionSeconds = 600
        };

        _scanner.ResolveNextTarget(item, videos)!.FilePath.Should().Be(main);
    }

    [Fact]
    public void ResolveResumeTarget_returns_null_when_no_videos()
    {
        var item = new LibraryItem
        {
            Title = "Empty",
            FolderPath = _fx.Root,
            Kind = LibraryKind.Series
        };

        _scanner.ResolveResumeTarget(item, []).Should().BeNull();
        _scanner.ResolveNextTarget(item, []).Should().BeNull();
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
