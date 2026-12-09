using FluentAssertions;
using SeriesWatcher.Services;
using SeriesWatcher.Tests.Helpers;

namespace SeriesWatcher.Tests;

public class SubtitleFinderTests : IDisposable
{
    private readonly TempLibraryFixture _fx = new();
    public void Dispose() => _fx.Dispose();

    [Fact]
    public void FindBesideVideo_finds_matching_srt()
    {
        var video = _fx.CreateFile(@"Movie\Film.mkv");
        var srt = _fx.CreateFile(@"Movie\Film.srt");

        SubtitleFinder.FindBesideVideo(video).Should().Be(srt);
    }
}
