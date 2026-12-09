using FluentAssertions;
using SeriesWatcher.Models;
using SeriesWatcher.Services;

namespace SeriesWatcher.Tests;

public class EpisodeParserTests
{
    [Theory]
    [InlineData(@"C:\shows\Show.S01E02.mkv", true)]
    [InlineData(@"C:\shows\movie.MP4", true)]
    [InlineData(@"C:\shows\clip.avi", true)]
    [InlineData(@"C:\shows\film.m4v", true)]
    [InlineData(@"C:\shows\old.wmv", true)]
    [InlineData(@"C:\shows\cam.mov", true)]
    [InlineData(@"C:\shows\stream.ts", true)]
    [InlineData(@"C:\shows\bluray.m2ts", true)]
    [InlineData(@"C:\shows\web.webm", true)]
    [InlineData(@"C:\shows\readme.txt", false)]
    [InlineData(@"C:\shows\poster.jpg", false)]
    [InlineData(@"C:\shows\subs.srt", false)]
    public void IsVideoFile_recognizes_supported_extensions(string path, bool expected)
    {
        EpisodeParser.IsVideoFile(path).Should().Be(expected);
    }

    [Theory]
    [InlineData("Show.Name.S01E02.1080p.mkv", 1, 2)]
    [InlineData("show.s2e10.mkv", 2, 10)]
    [InlineData("Series S12E105.mp4", 12, 105)]
    [InlineData("Name.1x03.avi", 1, 3)]
    [InlineData("Name.10x12.mkv", 10, 12)]
    [InlineData("Episode E07.mkv", 1, 7)]
    [InlineData("Something Ep.12.mkv", 1, 12)]
    [InlineData("Something Episode 3.mkv", 1, 3)]
    public void Parse_extracts_season_and_episode(string fileName, int season, int episode)
    {
        var (parsedSeason, parsedEpisode) = EpisodeParser.Parse(fileName);
        parsedSeason.Should().Be(season);
        parsedEpisode.Should().Be(episode);
    }

    [Theory]
    [InlineData("RandomMovie.2020.mkv")]
    [InlineData("Vacation.photos.zip")]
    [InlineData("readme.txt")]
    public void Parse_returns_nulls_when_no_episode_pattern(string fileName)
    {
        var (season, episode) = EpisodeParser.Parse(fileName);
        season.Should().BeNull();
        episode.Should().BeNull();
    }

    [Fact]
    public void CreateEntry_formats_display_name_with_season_episode()
    {
        var entry = EpisodeParser.CreateEntry(@"D:\Series\Show.S03E04.mkv");

        entry.FileName.Should().Be("Show.S03E04.mkv");
        entry.Season.Should().Be(3);
        entry.Episode.Should().Be(4);
        entry.DisplayName.Should().Be("S03E04 — Show.S03E04.mkv");
    }

    [Fact]
    public void CreateEntry_uses_title_without_extension_when_unparsed()
    {
        var entry = EpisodeParser.CreateEntry(@"D:\Movies\Inception.mkv");

        entry.Season.Should().BeNull();
        entry.Episode.Should().BeNull();
        entry.DisplayName.Should().Be("Inception");
    }

    [Fact]
    public void Sort_orders_by_season_then_episode_then_name()
    {
        var unsorted = new[]
        {
            EpisodeParser.CreateEntry(@"C:\a\Show.S02E01.mkv"),
            EpisodeParser.CreateEntry(@"C:\a\Movie.mkv"),
            EpisodeParser.CreateEntry(@"C:\a\Show.S01E02.mkv"),
            EpisodeParser.CreateEntry(@"C:\a\Show.S01E01.mkv"),
            EpisodeParser.CreateEntry(@"C:\a\Another.mkv"),
        };

        var sorted = EpisodeParser.Sort(unsorted);

        sorted.Select(v => v.FileName).Should().Equal(
            "Show.S01E01.mkv",
            "Show.S01E02.mkv",
            "Show.S02E01.mkv",
            "Another.mkv",
            "Movie.mkv");
    }
}
