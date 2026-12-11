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

    public VideoEntry? ResolveNextTarget(
        LibraryItem item,
        IReadOnlyList<VideoEntry> videos,
        ProgressService progress)
    {
        if (videos.Count == 0)
        {
            return null;
        }

        if (item.Kind == LibraryKind.Movie)
        {
            return progress.ResolveResumeVideo(item, videos);
        }

        var current = progress.ResolveResumeVideo(item, videos);
        if (current is null)
        {
            return videos[0];
        }

        var index = videos.ToList().FindIndex(v =>
            string.Equals(v.FilePath, current.FilePath, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return videos[0];
        }

        for (var i = index + 1; i < videos.Count; i++)
        {
            var p = progress.Find(item, videos[i]);
            if (p is not { Watched: true })
            {
                return videos[i];
            }
        }

        // No unwatched episode after the current one — don't wrap to an earlier watched file.
        return null;
    }

    public IReadOnlyList<VideoEntry> GetQueueFrom(IReadOnlyList<VideoEntry> videos, VideoEntry start, int max = 8)
    {
        var list = videos.ToList();
        var index = list.FindIndex(v =>
            string.Equals(v.FilePath, start.FilePath, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return [start];
        }

        return list.Skip(index).Take(max).ToList();
    }
}
