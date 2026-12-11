using System.IO;
using FluentAssertions;
using SeriesWatcher.Models;
using SeriesWatcher.Services;
using SeriesWatcher.Tests.Helpers;

namespace SeriesWatcher.Tests;

public class StorageServiceTests : IDisposable
{
    private readonly TempLibraryFixture _fx = new();

    public void Dispose() => _fx.Dispose();

    [Fact]
    public void Load_returns_empty_settings_when_file_missing()
    {
        var path = Path.Combine(_fx.Root, "settings.json");
        var storage = new StorageService(path);

        var settings = storage.Load();

        settings.Libraries.Should().BeEmpty();
        settings.PreferredPlayerPath.Should().BeNull();
    }

    [Fact]
    public void Save_and_Load_roundtrips_libraries_and_player()
    {
        var path = Path.Combine(_fx.Root, "settings.json");
        var storage = new StorageService(path);

        var settings = new AppSettings
        {
            PreferredPlayerPath = @"C:\Program Files\VideoLAN\VLC\vlc.exe",
            ThemeId = "forest",
            LanguageId = "hu",
            Libraries =
            [
                new LibraryItem
                {
                    Title = "Dark",
                    FolderPath = @"D:\Series\Dark",
                    Kind = LibraryKind.Series,
                    LastPlayedFilePath = @"D:\Series\Dark\S01E01.mkv",
                    LastPositionSeconds = 754,
                    PlayCount = 3,
                    LastPlayedAt = DateTimeOffset.Parse("2026-01-02T10:00:00Z")
                },
                new LibraryItem
                {
                    Title = "Dune",
                    FolderPath = @"D:\Movies\Dune",
                    Kind = LibraryKind.Movie
                }
            ]
        };

        storage.Save(settings);
        File.Exists(path).Should().BeTrue();

        var loaded = storage.Load();

        loaded.PreferredPlayerPath.Should().Be(settings.PreferredPlayerPath);
        loaded.ThemeId.Should().Be("forest");
        loaded.LanguageId.Should().Be("hu");
        loaded.Libraries.Should().HaveCount(2);
        loaded.Libraries[0].Title.Should().Be("Dark");
        loaded.Libraries[0].Kind.Should().Be(LibraryKind.Series);
        loaded.Libraries[0].PlayCount.Should().Be(3);
        loaded.Libraries[0].LastPlayedFilePath.Should().Be(@"D:\Series\Dark\S01E01.mkv");
        loaded.Libraries[0].LastPositionSeconds.Should().Be(754);
        loaded.Libraries[1].Title.Should().Be("Dune");
        loaded.Libraries[1].Kind.Should().Be(LibraryKind.Movie);
    }

    [Fact]
    public void Load_returns_empty_settings_for_corrupt_json()
    {
        var path = Path.Combine(_fx.Root, "broken.json");
        File.WriteAllText(path, "{ not-json");
        var storage = new StorageService(path);

        var settings = storage.Load();

        settings.Libraries.Should().BeEmpty();
    }

    [Fact]
    public void Save_creates_parent_directory()
    {
        var path = Path.Combine(_fx.Root, "nested", "data", "settings.json");
        var storage = new StorageService(path);

        storage.Save(new AppSettings { PreferredPlayerPath = "x" });

        File.Exists(path).Should().BeTrue();
        storage.Load().PreferredPlayerPath.Should().Be("x");
    }

    [Fact]
    public void Load_falls_back_to_backup_when_primary_corrupt()
    {
        var path = Path.Combine(_fx.Root, "settings.json");
        var storage = new StorageService(path);
        storage.Save(new AppSettings { PreferredPlayerPath = "good-player", ThemeId = "amber" });

        File.WriteAllText(path, "{ broken");

        var loaded = storage.Load();
        loaded.PreferredPlayerPath.Should().Be("good-player");
        loaded.ThemeId.Should().Be("amber");
    }
}
