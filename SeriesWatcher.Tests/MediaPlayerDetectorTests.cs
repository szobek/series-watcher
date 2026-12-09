using System.IO;
using FluentAssertions;
using SeriesWatcher.Services;

namespace SeriesWatcher.Tests;

public class MediaPlayerDetectorTests
{
    private readonly MediaPlayerDetector _detector = new();

    [Fact]
    public void DetectInstalledPlayers_returns_unique_existing_executables()
    {
        var players = _detector.DetectInstalledPlayers();

        players.Should().OnlyHaveUniqueItems(p => p.ExecutablePath);
        players.Should().OnlyContain(p => File.Exists(p.ExecutablePath));
        players.Should().OnlyContain(p => !string.IsNullOrWhiteSpace(p.Name));
        players.Should().BeInAscendingOrder(p => p.Name);
    }

    [Fact]
    public void DetectInstalledPlayers_finds_vlc_when_installed()
    {
        var players = _detector.DetectInstalledPlayers();
        var vlcCandidates = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"VideoLAN\VLC\vlc.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"VideoLAN\VLC\vlc.exe"),
        };

        var vlcInstalled = vlcCandidates.Any(File.Exists);
        if (!vlcInstalled)
        {
            return;
        }

        players.Should().Contain(p =>
            p.Name.Contains("VLC", StringComparison.OrdinalIgnoreCase) &&
            p.ExecutablePath.EndsWith("vlc.exe", StringComparison.OrdinalIgnoreCase));
    }
}
