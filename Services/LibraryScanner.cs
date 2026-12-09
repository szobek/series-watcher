using System.IO;
using SeriesWatcher.Models;

namespace SeriesWatcher.Services;

public sealed class LibraryScanner
{
    public IReadOnlyList<VideoEntry> Scan(string folderPath)
    {
        if (!Directory.Exists(folderPath))
        {
            return [];
        }

        var files = Directory.EnumerateFiles(folderPath, "*.*", SearchOption.AllDirectories)
            .Where(EpisodeParser.IsVideoFile)
            .Select(EpisodeParser.CreateEntry);

        return EpisodeParser.Sort(files);
    }

    /// <summary>
    /// Folytatás: ugyanaz a fájl a mentett pozíciótól (vagy az első, ha még nem volt lejátszás).
    /// </summary>
    public VideoEntry? ResolveResumeTarget(LibraryItem item, IReadOnlyList<VideoEntry> videos)
    {
        if (videos.Count == 0)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(item.LastPlayedFilePath))
        {
            var last = videos.FirstOrDefault(v =>
                string.Equals(v.FilePath, item.LastPlayedFilePath, StringComparison.OrdinalIgnoreCase));
            if (last is not null)
            {
                return last;
            }
        }

        return videos[0];
    }

    /// <summary>
    /// Következő rész: a legutóbbi utáni epizód az elejétől.
    /// </summary>
    public VideoEntry? ResolveNextTarget(LibraryItem item, IReadOnlyList<VideoEntry> videos)
    {
        if (videos.Count == 0)
        {
            return null;
        }

        if (item.Kind == LibraryKind.Movie)
        {
            return ResolveResumeTarget(item, videos);
        }

        if (string.IsNullOrWhiteSpace(item.LastPlayedFilePath))
        {
            return videos.Count > 1 ? videos[1] : videos[0];
        }

        var index = videos.ToList().FindIndex(v =>
            string.Equals(v.FilePath, item.LastPlayedFilePath, StringComparison.OrdinalIgnoreCase));

        if (index < 0)
        {
            return videos[0];
        }

        if (index + 1 < videos.Count)
        {
            return videos[index + 1];
        }

        return videos[0];
    }
}
