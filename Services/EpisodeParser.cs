using System.IO;
using System.Text.RegularExpressions;
using SeriesWatcher.Models;

namespace SeriesWatcher.Services;

public static partial class EpisodeParser
{
    private static readonly string[] VideoExtensions =
    [
        ".mkv", ".mp4", ".avi", ".m4v", ".wmv", ".mov", ".ts", ".m2ts", ".webm"
    ];

    public static bool IsVideoFile(string path)
    {
        var ext = Path.GetExtension(path);
        return VideoExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase);
    }

    public static VideoEntry CreateEntry(string filePath)
    {
        var fileName = Path.GetFileName(filePath);
        var (season, episode) = Parse(fileName);

        string displayName;
        if (season is not null && episode is not null)
        {
            displayName = $"S{season:00}E{episode:00} — {fileName}";
        }
        else
        {
            displayName = Path.GetFileNameWithoutExtension(fileName);
        }

        return new VideoEntry
        {
            FilePath = filePath,
            FileName = fileName,
            Season = season,
            Episode = episode,
            DisplayName = displayName
        };
    }

    public static (int? Season, int? Episode) Parse(string fileName)
    {
        var match = SeasonEpisodeRegex().Match(fileName);
        if (match.Success)
        {
            return (int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value));
        }

        match = XPatternRegex().Match(fileName);
        if (match.Success)
        {
            return (int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value));
        }

        match = EpisodeOnlyRegex().Match(fileName);
        if (match.Success)
        {
            return (1, int.Parse(match.Groups[1].Value));
        }

        return (null, null);
    }

    public static IReadOnlyList<VideoEntry> Sort(IEnumerable<VideoEntry> entries)
    {
        return entries
            .OrderBy(e => e.Season ?? int.MaxValue)
            .ThenBy(e => e.Episode ?? int.MaxValue)
            .ThenBy(e => e.FileName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    [GeneratedRegex(@"[Ss](\d{1,2})[Ee](\d{1,3})", RegexOptions.Compiled)]
    private static partial Regex SeasonEpisodeRegex();

    [GeneratedRegex(@"(?<!\d)(\d{1,2})[xX](\d{1,3})(?!\d)", RegexOptions.Compiled)]
    private static partial Regex XPatternRegex();

    [GeneratedRegex(@"[Ee](?:p(?:isode)?)?[ ._-]?(\d{1,3})(?!\d)", RegexOptions.Compiled | RegexOptions.IgnoreCase)]
    private static partial Regex EpisodeOnlyRegex();
}
