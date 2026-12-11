using FluentAssertions;
using SeriesWatcher.Models;
using SeriesWatcher.Services;
using SeriesWatcher.Tests.Helpers;

namespace SeriesWatcher.Tests;

public class ProgressServiceTests : IDisposable
{
    private readonly TempLibraryFixture _fx = new();
    private readonly ProgressService _progress = new();
    private readonly LibraryScanner _scanner = new();

    public void Dispose() => _fx.Dispose();

    [Fact]
    public void Upsert_marks_watched_near_end()
    {
        var dir = _fx.CreateFolder("Show");
        var file = _fx.CreateFile(@"Show\Show.S01E01.mkv");
        var video = EpisodeParser.CreateEntry(file);
        var item = new LibraryItem { Title = "Show", FolderPath = dir, Kind = LibraryKind.Series };

        var saved = _progress.Upsert(item, video, positionSeconds: 950, durationSeconds: 1000);
        saved.Watched.Should().BeTrue();
        saved.PositionSeconds.Should().Be(0);
    }

    [Fact]
    public void Find_matches_by_fingerprint_after_rename()
    {
        var dir = _fx.CreateFolder("Show");
        var original = _fx.CreateFile(@"Show\Show.S01E01.mkv", "identical-bytes-for-hash");
        var video = EpisodeParser.CreateEntry(original);
        var item = new LibraryItem { Title = "Show", FolderPath = dir, Kind = LibraryKind.Series };
        _progress.Upsert(item, video, 120, 600);

        var renamed = Path.Combine(dir, "Renamed.S01E01.mkv");
        File.Move(original, renamed);
        var renamedVideo = EpisodeParser.CreateEntry(renamed);

        var found = _progress.Find(item, renamedVideo);
        found.Should().NotBeNull();
        found!.PositionSeconds.Should().Be(120);
    }

    [Fact]
    public void GetStatus_detects_in_progress()
    {
        var videos = CreateVideos();
        var item = new LibraryItem { Title = "Show", FolderPath = _fx.Root, Kind = LibraryKind.Series };
        _progress.Upsert(item, videos[0], 30, 600);

        _progress.GetStatus(item, videos).Should().Be(LibraryStatus.InProgress);
    }

    [Fact]
    public void GetResumeSeconds_falls_back_to_legacy_last_position()
    {
        var videos = CreateVideos();
        var item = new LibraryItem
        {
            Title = "Show",
            FolderPath = _fx.Root,
            Kind = LibraryKind.Series,
            LastPlayedFilePath = videos[0].FilePath,
            LastPositionSeconds = 321
        };

        _progress.GetResumeSeconds(item, videos[0]).Should().Be(321);
        _progress.GetResumeSeconds(item, videos[1]).Should().Be(0);
    }

    private IReadOnlyList<VideoEntry> CreateVideos()
    {
        var series = _fx.CreateFolder("Show");
        _fx.CreateFile(@"Show\Show.S01E01.mkv");
        _fx.CreateFile(@"Show\Show.S01E02.mkv");
        return _scanner.Scan(series);
    }
}
