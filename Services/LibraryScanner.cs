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

    public VideoEntry? ResolveContinueTarget(LibraryItem item, IReadOnlyList<VideoEntry> videos)
    {
        if (videos.Count == 0)
        {
            return null;
        }

        if (item.Kind == LibraryKind.Movie)
        {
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

        if (string.IsNullOrWhiteSpace(item.LastPlayedFilePath))
        {
            return videos[0];
        }

        var index = videos.ToList().FindIndex(v =>
            string.Equals(v.FilePath, item.LastPlayedFilePath, StringComparison.OrdinalIgnoreCase));

        if (index < 0)
        {
            return videos[0];
        }

        // Folytatás: következő epizód a legutóbb elindított után.
        if (index + 1 < videos.Count)
        {
            return videos[index + 1];
        }

        // Utolsó epizód után: újraindítás az elsőtől.
        return videos[0];
    }

    public VideoEntry? ResolveReplayTarget(LibraryItem item, IReadOnlyList<VideoEntry> videos)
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
}
