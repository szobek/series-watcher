using System.IO;

namespace SeriesWatcher.Services;

public enum PlayerKind
{
    Unknown,
    Vlc,
    Mpc,
    PotPlayer,
    Mpv,
    WindowsMediaPlayer
}

public static class PlayerKindDetector
{
    public static PlayerKind Detect(string executablePath)
    {
        var exe = Path.GetFileNameWithoutExtension(executablePath).ToLowerInvariant();
        if (exe.Contains("vlc"))
        {
            return PlayerKind.Vlc;
        }

        if (exe.Contains("mpc-hc") || exe.Contains("mpc-be"))
        {
            return PlayerKind.Mpc;
        }

        if (exe.Contains("potplayer"))
        {
            return PlayerKind.PotPlayer;
        }

        if (exe is "mpv" || exe.StartsWith("mpv"))
        {
            return PlayerKind.Mpv;
        }

        if (exe is "wmplayer")
        {
            return PlayerKind.WindowsMediaPlayer;
        }

        return PlayerKind.Unknown;
    }

    public static bool SupportsSeek(PlayerKind kind) =>
        kind is PlayerKind.Vlc or PlayerKind.Mpc or PlayerKind.PotPlayer or PlayerKind.Mpv;
}
