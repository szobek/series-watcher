using System.IO;

namespace SeriesWatcher.Services;

public static class SubtitleFinder
{
    private static readonly string[] Extensions = [".srt", ".ass", ".ssa", ".vtt", ".sub"];

    public static string? FindBesideVideo(string videoPath)
    {
        var dir = Path.GetDirectoryName(videoPath);
        var stem = Path.GetFileNameWithoutExtension(videoPath);
        if (string.IsNullOrWhiteSpace(dir) || string.IsNullOrWhiteSpace(stem))
        {
            return null;
        }

        foreach (var ext in Extensions)
        {
            var candidate = Path.Combine(dir, stem + ext);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        // Közös felirat a mappában, ha csak egy van.
        var nearby = Directory.EnumerateFiles(dir, "*.*", SearchOption.TopDirectoryOnly)
            .Where(f => Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
            .Where(f => Path.GetFileNameWithoutExtension(f)
                .Contains(stem.Split('.')[0], StringComparison.OrdinalIgnoreCase))
            .Take(2)
            .ToList();

        return nearby.Count == 1 ? nearby[0] : null;
    }
}
