using System.IO;
using Microsoft.Win32;
using SeriesWatcher.Models;

namespace SeriesWatcher.Services;

public sealed class MediaPlayerDetector
{
    private static readonly (string Name, string RelativeExe, string? Args)[] KnownPlayers =
    [
        ("VLC media player", @"VideoLAN\VLC\vlc.exe", null),
        ("MPC-HC", @"MPC-HC\mpc-hc64.exe", null),
        ("MPC-HC", @"MPC-HC\mpc-hc.exe", null),
        ("MPC-BE", @"MPC-BE x64\mpc-be64.exe", null),
        ("MPC-BE", @"MPC-BE\mpc-be.exe", null),
        ("PotPlayer", @"DAUM\PotPlayer\PotPlayerMini64.exe", null),
        ("PotPlayer", @"DAUM\PotPlayer\PotPlayerMini.exe", null),
        ("mpv", @"mpv\mpv.exe", null),
        ("KMPlayer", @"KMPlayer\KMPlayer.exe", null),
        ("GOM Player", @"GRETECH\GomPlayer\GOM.exe", null),
    ];

    public IReadOnlyList<MediaPlayerInfo> DetectInstalledPlayers()
    {
        var found = new Dictionary<string, MediaPlayerInfo>(StringComparer.OrdinalIgnoreCase);

        foreach (var root in GetProgramRoots())
        {
            foreach (var (name, relative, args) in KnownPlayers)
            {
                var fullPath = Path.Combine(root, relative);
                if (File.Exists(fullPath))
                {
                    TryAdd(found, name, fullPath, args);
                }
            }
        }

        AddFromAppPaths(found);
        AddWindowsMediaPlayer(found);
        AddFromUninstallKeys(found);

        return found.Values
            .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static IEnumerable<string> GetProgramRoots()
    {
        yield return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!string.IsNullOrWhiteSpace(local))
        {
            yield return Path.Combine(local, "Programs");
        }
    }

    private static void AddWindowsMediaPlayer(Dictionary<string, MediaPlayerInfo> found)
    {
        var path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            @"Windows Media Player\wmplayer.exe");
        if (File.Exists(path))
        {
            TryAdd(found, "Windows Media Player", path, null);
        }
    }

    private static void AddFromAppPaths(Dictionary<string, MediaPlayerInfo> found)
    {
        string[] keys =
        [
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\vlc.exe",
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\mpc-hc64.exe",
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\mpc-hc.exe",
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\PotPlayerMini64.exe",
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\mpv.exe",
        ];

        foreach (var keyPath in keys)
        {
            using var key = Registry.LocalMachine.OpenSubKey(keyPath)
                            ?? Registry.CurrentUser.OpenSubKey(keyPath);
            if (key?.GetValue(null) is not string exePath || !File.Exists(exePath))
            {
                continue;
            }

            var name = Path.GetFileNameWithoutExtension(exePath);
            TryAdd(found, PrettyName(name), exePath, null);
        }
    }

    private static void AddFromUninstallKeys(Dictionary<string, MediaPlayerInfo> found)
    {
        string[] roots =
        [
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
            @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
        ];

        foreach (var root in roots)
        {
            using var baseKey = Registry.LocalMachine.OpenSubKey(root);
            if (baseKey is null)
            {
                continue;
            }

            foreach (var subName in baseKey.GetSubKeyNames())
            {
                using var sub = baseKey.OpenSubKey(subName);
                if (sub is null)
                {
                    continue;
                }

                var displayName = sub.GetValue("DisplayName") as string;
                var displayIcon = sub.GetValue("DisplayIcon") as string;
                var installLocation = sub.GetValue("InstallLocation") as string;

                if (string.IsNullOrWhiteSpace(displayName) || !LooksLikeMediaPlayer(displayName))
                {
                    continue;
                }

                var exe = ResolveExecutable(displayIcon, installLocation, displayName);
                if (exe is not null)
                {
                    TryAdd(found, displayName.Trim(), exe, null);
                }
            }
        }
    }

    private static bool LooksLikeMediaPlayer(string displayName)
    {
        string[] needles =
        [
            "VLC", "MPC-HC", "MPC-BE", "PotPlayer", "mpv", "KMPlayer",
            "GOM Player", "Media Player Classic", "SMPlayer"
        ];
        return needles.Any(n => displayName.Contains(n, StringComparison.OrdinalIgnoreCase));
    }

    private static string? ResolveExecutable(string? displayIcon, string? installLocation, string displayName)
    {
        if (!string.IsNullOrWhiteSpace(displayIcon))
        {
            var cleaned = displayIcon.Split(',')[0].Trim().Trim('"');
            if (cleaned.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(cleaned))
            {
                return cleaned;
            }
        }

        if (string.IsNullOrWhiteSpace(installLocation) || !Directory.Exists(installLocation))
        {
            return null;
        }

        string[] candidates =
        [
            "vlc.exe", "mpc-hc64.exe", "mpc-hc.exe", "mpc-be64.exe", "mpc-be.exe",
            "PotPlayerMini64.exe", "PotPlayerMini.exe", "mpv.exe", "KMPlayer.exe", "GOM.exe"
        ];

        foreach (var candidate in candidates)
        {
            var path = Path.Combine(installLocation, candidate);
            if (File.Exists(path))
            {
                return path;
            }
        }

        return Directory.EnumerateFiles(installLocation, "*.exe", SearchOption.TopDirectoryOnly)
            .FirstOrDefault(f => Path.GetFileNameWithoutExtension(f)
                .Contains(displayName.Split(' ')[0], StringComparison.OrdinalIgnoreCase));
    }

    private static void TryAdd(
        Dictionary<string, MediaPlayerInfo> found,
        string name,
        string path,
        string? args)
    {
        var key = path;
        if (found.ContainsKey(key))
        {
            return;
        }

        found[key] = new MediaPlayerInfo
        {
            Name = name,
            ExecutablePath = path,
            ArgumentsTemplate = args
        };
    }

    private static string PrettyName(string raw) => raw.ToUpperInvariant() switch
    {
        "VLC" => "VLC media player",
        "MPC-HC64" or "MPC-HC" => "MPC-HC",
        "POTPLAYERMINI64" or "POTPLAYERMINI" => "PotPlayer",
        "MPV" => "mpv",
        _ => raw
    };
}
