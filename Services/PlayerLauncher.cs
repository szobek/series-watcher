using System.Diagnostics;
using System.IO;
using SeriesWatcher.Models;

namespace SeriesWatcher.Services;

public sealed class PlayerLauncher
{
    public void Launch(MediaPlayerInfo player, string filePath)
    {
        if (!File.Exists(player.ExecutablePath))
        {
            throw new FileNotFoundException("A kiválasztott médialejátszó nem található.", player.ExecutablePath);
        }

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("A videófájl nem található.", filePath);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = player.ExecutablePath,
            Arguments = BuildArguments(player, filePath),
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(player.ExecutablePath) ?? string.Empty
        };

        Process.Start(startInfo);
    }

    public void LaunchWithSystemDefault(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("A videófájl nem található.", filePath);
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = filePath,
            UseShellExecute = true
        });
    }

    private static string BuildArguments(MediaPlayerInfo player, string filePath)
    {
        var quoted = $"\"{filePath}\"";
        if (string.IsNullOrWhiteSpace(player.ArgumentsTemplate))
        {
            return quoted;
        }

        return player.ArgumentsTemplate.Replace("{file}", quoted, StringComparison.OrdinalIgnoreCase);
    }
}
