using System.IO;

namespace SeriesWatcher.Tests.Helpers;

public sealed class TempLibraryFixture : IDisposable
{
    public TempLibraryFixture()
    {
        Root = Path.Combine(Path.GetTempPath(), "SeriesWatcherTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    public string CreateFolder(string relative)
    {
        var path = Path.Combine(Root, relative);
        Directory.CreateDirectory(path);
        return path;
    }

    public string CreateFile(string relativePath, string contents = "fake-video")
    {
        var path = Path.Combine(Root, relativePath);
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        File.WriteAllText(path, contents);
        return path;
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }
        }
        catch
        {
            // ignore cleanup races on Windows
        }
    }
}
