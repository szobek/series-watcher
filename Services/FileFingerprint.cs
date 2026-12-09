using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace SeriesWatcher.Services;

public static class FileFingerprint
{
    private const int SampleBytes = 1024 * 1024;

    public static string? Compute(string filePath)
    {
        try
        {
            var info = new FileInfo(filePath);
            if (!info.Exists)
            {
                return null;
            }

            using var stream = info.OpenRead();
            var buffer = new byte[SampleBytes];
            var read = stream.Read(buffer, 0, buffer.Length);
            var hash = SHA256.HashData(buffer.AsSpan(0, read));
            var hashText = Convert.ToHexString(hash);
            return $"{info.Length}:{hashText}";
        }
        catch
        {
            return null;
        }
    }

    public static string EpisodeKey(int season, int episode) => $"S{season:00}E{episode:00}";
}
