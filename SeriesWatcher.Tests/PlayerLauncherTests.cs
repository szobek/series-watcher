using System.IO;
using FluentAssertions;
using SeriesWatcher.Models;
using SeriesWatcher.Services;
using SeriesWatcher.Tests.Helpers;

namespace SeriesWatcher.Tests;

public class PlayerLauncherTests : IDisposable
{
    private readonly TempLibraryFixture _fx = new();
    private readonly PlayerLauncher _launcher = new();
    public void Dispose() => _fx.Dispose();

    [Fact]
    public void BuildArguments_vlc_start_time_before_file()
    {
        var player = new MediaPlayerInfo
        {
            Name = "VLC",
            ExecutablePath = @"C:\Program Files\VideoLAN\VLC\vlc.exe"
        };

        PlayerLauncher.BuildArguments(player, @"C:\video.mkv", 125)
            .Should().Be("--start-time=125 \"C:\\video.mkv\"");
    }

    [Fact]
    public void BuildArguments_vlc_includes_subtitle_and_queue()
    {
        var player = new MediaPlayerInfo
        {
            Name = "VLC",
            ExecutablePath = @"C:\Program Files\VideoLAN\VLC\vlc.exe"
        };

        var args = PlayerLauncher.BuildArguments(
            player,
            @"C:\a.mkv",
            10,
            "--extraintf=http",
            @"C:\a.srt",
            [@"C:\b.mkv"]);

        args.Should().Be("--start-time=10 --sub-file=\"C:\\a.srt\" \"C:\\a.mkv\" \"C:\\b.mkv\" --extraintf=http");
    }

    [Fact]
    public void Launch_throws_when_player_missing()
    {
        var video = _fx.CreateFile("clip.mkv");
        var player = new MediaPlayerInfo
        {
            Name = "Missing",
            ExecutablePath = Path.Combine(_fx.Root, "no-player.exe")
        };

        var act = () => _launcher.Launch(player, video);
        act.Should().Throw<FileNotFoundException>();
    }
}
