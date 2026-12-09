using FluentAssertions;
using SeriesWatcher.Services;

namespace SeriesWatcher.Tests;

public class TitleCleanerTests
{
    [Theory]
    [InlineData(@"F:\downloaded\WandaVision.S01.COMPLETE.DSNP.WEBRip.x264.Hun.Eng-MaMMuT", "WandaVision")]
    [InlineData(@"C:\Movies\The.Matrix.1999.1080p.BluRay.x264-GROUP", "The Matrix")]
    public void FromFolderName_strips_scene_tags(string input, string expected)
    {
        TitleCleaner.FromFolderName(input).Should().Be(expected);
    }

    [Fact]
    public void ShortFileLabel_uses_season_episode()
    {
        TitleCleaner.ShortFileLabel(@"D:\Show.S02E05.1080p.mkv").Should().Be("S02E05");
    }
}
