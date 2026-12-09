using System.Diagnostics;
using System.IO;
using SeriesWatcher.Models;

namespace SeriesWatcher.Services;

public sealed class LaunchResult
{
    public required Process? Process { get; init; }
    public IPlaybackTracker? Tracker { get; init; }
    public PlayerKind PlayerKind { get; init; }
}

public sealed class PlayerLauncher
{
    public LaunchResult Launch(MediaPlayerInfo player, string filePath, int startSeconds = 0, bool enablePositionTracking = true)
    {
        if (!File.Exists(player.ExecutablePath))
        {
            throw new FileNotFoundException("A kiválasztott médialejátszó nem található.", player.ExecutablePath);
        }

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("A videófájl nem található.", filePath);
        }

        var kind = PlayerKindDetector.Detect(player.ExecutablePath);
        IPlaybackTracker? tracker = null;
        if (enablePositionTracking && kind == PlayerKind.Vlc)
        {
            tracker = new VlcHttpPlaybackTracker();
        }

        var args = BuildArguments(player, filePath, startSeconds, tracker?.ExtraArguments);

        var startInfo = new ProcessStartInfo
        {
            FileName = player.ExecutablePath,
            Arguments = args,
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(player.ExecutablePath) ?? string.Empty
        };

        var process = Process.Start(startInfo);
        return new LaunchResult
        {
            Process = process,
            Tracker = tracker,
            PlayerKind = kind
        };
    }

    public Process? LaunchWithSystemDefault(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("A videófájl nem található.", filePath);
        }

        return Process.Start(new ProcessStartInfo
        {
            FileName = filePath,
            UseShellExecute = true
        });
    }

    public static string BuildArguments(
        MediaPlayerInfo player,
        string filePath,
        int startSeconds = 0,
        string? extraArguments = null)
    {
        var quoted = $"\"{filePath}\"";
        string core;

        if (!string.IsNullOrWhiteSpace(player.ArgumentsTemplate))
        {
            core = player.ArgumentsTemplate
                .Replace("{file}", quoted, StringComparison.OrdinalIgnoreCase)
                .Replace("{start}", Math.Max(0, startSeconds).ToString(), StringComparison.OrdinalIgnoreCase);
        }
        else if (startSeconds > 0)
        {
            core = BuildSeekArguments(player.ExecutablePath, quoted, startSeconds);
        }
        else
        {
            core = quoted;
        }

        if (string.IsNullOrWhiteSpace(extraArguments))
        {
            return core;
        }

        return $"{core} {extraArguments}";
    }

    private static string BuildSeekArguments(string executablePath, string quotedFile, int startSeconds)
    {
        return PlayerKindDetector.Detect(executablePath) switch
        {
            // VLC: a --start-time a fájl ELŐTT megbízhatóbb; HTTP seek külön is megy.
            PlayerKind.Vlc => $"--start-time={startSeconds} {quotedFile}",
            PlayerKind.Mpc => $"{quotedFile} /start {startSeconds * 1000L}",
            PlayerKind.PotPlayer => $"{quotedFile} /seek={PlaybackTime.Format(startSeconds)}",
            PlayerKind.Mpv => $"--start={startSeconds} {quotedFile}",
            _ => quotedFile
        };
    }
}
