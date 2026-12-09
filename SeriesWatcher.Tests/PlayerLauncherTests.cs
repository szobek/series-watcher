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
    public void BuildArguments_quotes_file_path_by_default()
    {
        var player = new MediaPlayerInfo
        {
            Name = "VLC",
            ExecutablePath = @"C:\Program Files\VideoLAN\VLC\vlc.exe"
        };

        PlayerLauncher.BuildArguments(player, @"D:\Shows\My Show\S01E01.mkv")
            .Should().Be("\"D:\\Shows\\My Show\\S01E01.mkv\"");
    }

    [Fact]
    public void BuildArguments_adds_vlc_start_time()
    {
        var player = new MediaPlayerInfo
        {
            Name = "VLC",
            ExecutablePath = @"C:\Program Files\VideoLAN\VLC\vlc.exe"
        };

        PlayerLauncher.BuildArguments(player, @"C:\video.mkv", 125)
            .Should().Be("--start-time=125 \"C:\\video.mkv\"");

        PlayerLauncher.BuildArguments(player, @"C:\video.mkv", 10, "--extraintf=http")
            .Should().Be("--start-time=10 \"C:\\video.mkv\" --extraintf=http");
    }

    [Fact]
    public void BuildArguments_adds_mpc_start_time_in_ms()
    {
        var player = new MediaPlayerInfo
        {
            Name = "MPC-HC",
            ExecutablePath = @"C:\Program Files\MPC-HC\mpc-hc64.exe"
        };

        PlayerLauncher.BuildArguments(player, @"C:\video.mkv", 12)
            .Should().Be("\"C:\\video.mkv\" /start 12000");
    }

    [Fact]
    public void BuildArguments_adds_mpv_start_time()
    {
        var player = new MediaPlayerInfo
        {
            Name = "mpv",
            ExecutablePath = @"C:\Tools\mpv\mpv.exe"
        };

        PlayerLauncher.BuildArguments(player, @"C:\video.mkv", 40)
            .Should().Be("--start=40 \"C:\\video.mkv\"");
    }

    [Fact]
    public void BuildArguments_uses_template_placeholder()
    {
        var player = new MediaPlayerInfo
        {
            Name = "Custom",
            ExecutablePath = @"C:\player.exe",
            ArgumentsTemplate = "--fullscreen {file} --seek {start}"
        };

        PlayerLauncher.BuildArguments(player, @"C:\video.mkv", 33)
            .Should().Be("--fullscreen \"C:\\video.mkv\" --seek 33");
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

        act.Should().Throw<FileNotFoundException>()
            .WithMessage("*médialejátszó*");
    }

    [Fact]
    public void Launch_throws_when_video_missing()
    {
        var fakePlayer = _fx.CreateFile("player.exe");
        var player = new MediaPlayerInfo
        {
            Name = "Fake",
            ExecutablePath = fakePlayer
        };

        var act = () => _launcher.Launch(player, Path.Combine(_fx.Root, "missing.mkv"));

        act.Should().Throw<FileNotFoundException>()
            .WithMessage("*videófájl*");
    }

    [Fact]
    public void LaunchWithSystemDefault_throws_when_video_missing()
    {
        var act = () => _launcher.LaunchWithSystemDefault(Path.Combine(_fx.Root, "gone.mp4"));

        act.Should().Throw<FileNotFoundException>();
    }
}
