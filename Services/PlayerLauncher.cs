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
    public LaunchResult Launch(
        MediaPlayerInfo player,
        string filePath,
        int startSeconds = 0,
        bool enablePositionTracking = true,
        string? subtitlePath = null,
        IReadOnlyList<string>? queueAfter = null)
    {
        if (!File.Exists(player.ExecutablePath))
        {
            throw new FileNotFoundException(
                LocalizationService.Current.T("error.player_missing"),
                player.ExecutablePath);
        }

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                LocalizationService.Current.T("error.video_missing"),
                filePath);
        }

        var kind = PlayerKindDetector.Detect(player.ExecutablePath);
        IPlaybackTracker? tracker = null;
        if (enablePositionTracking && kind == PlayerKind.Vlc)
        {
            tracker = new VlcHttpPlaybackTracker();
        }

        var args = BuildArguments(
            player,
            filePath,
            startSeconds,
            tracker?.ExtraArguments,
            subtitlePath,
            queueAfter);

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
            throw new FileNotFoundException(
                LocalizationService.Current.T("error.video_missing"),
                filePath);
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
        string? extraArguments = null,
        string? subtitlePath = null,
        IReadOnlyList<string>? queueAfter = null)
    {
        var quoted = Quote(filePath);
        var kind = PlayerKindDetector.Detect(player.ExecutablePath);
        string core;

        if (!string.IsNullOrWhiteSpace(player.ArgumentsTemplate))
        {
            core = player.ArgumentsTemplate
                .Replace("{file}", quoted, StringComparison.OrdinalIgnoreCase)
                .Replace("{start}", Math.Max(0, startSeconds).ToString(), StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            core = BuildCoreArguments(kind, quoted, startSeconds, subtitlePath, queueAfter);
        }

        if (string.IsNullOrWhiteSpace(extraArguments))
        {
            return core;
        }

        return $"{core} {extraArguments}";
    }

    private static string BuildCoreArguments(
        PlayerKind kind,
        string quotedFile,
        int startSeconds,
        string? subtitlePath,
        IReadOnlyList<string>? queueAfter)
    {
        var parts = new List<string>();

        switch (kind)
        {
            case PlayerKind.Vlc:
                if (startSeconds > 0)
                {
                    parts.Add($"--start-time={startSeconds}");
                }

                if (!string.IsNullOrWhiteSpace(subtitlePath))
                {
                    parts.Add($"--sub-file={Quote(subtitlePath)}");
                }

                parts.Add(quotedFile);
                if (queueAfter is { Count: > 0 })
                {
                    parts.AddRange(queueAfter.Select(Quote));
                }

                break;

            case PlayerKind.Mpv:
                if (startSeconds > 0)
                {
                    parts.Add($"--start={startSeconds}");
                }

                if (!string.IsNullOrWhiteSpace(subtitlePath))
                {
                    parts.Add($"--sub-file={Quote(subtitlePath)}");
                }

                parts.Add(quotedFile);
                if (queueAfter is { Count: > 0 })
                {
                    parts.AddRange(queueAfter.Select(Quote));
                }

                break;

            case PlayerKind.Mpc:
                parts.Add(quotedFile);
                if (startSeconds > 0)
                {
                    parts.Add($"/start {startSeconds * 1000L}");
                }

                break;

            case PlayerKind.PotPlayer:
                parts.Add(quotedFile);
                if (startSeconds > 0)
                {
                    parts.Add($"/seek={PlaybackTime.Format(startSeconds)}");
                }

                break;

            default:
                parts.Add(quotedFile);
                break;
        }

        return string.Join(" ", parts);
    }

    private static string Quote(string path) => $"\"{path}\"";
}
