using FluentAssertions;
using SeriesWatcher.Services;

namespace SeriesWatcher.Tests;

public class PlaybackTimeTests
{
    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(65, "1:05")]
    [InlineData(3723, "1:02:03")]
    [InlineData(-5, "0:00")]
    public void Format_renders_expected_values(int seconds, string expected)
    {
        PlaybackTime.Format(seconds).Should().Be(expected);
    }

    [Theory]
    [InlineData("1:05", 65)]
    [InlineData("01:05", 65)]
    [InlineData("1:02:03", 3723)]
    [InlineData("90", 90)]
    public void TryParse_accepts_valid_formats(string text, int expected)
    {
        PlaybackTime.TryParse(text, out var seconds).Should().BeTrue();
        seconds.Should().Be(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1:2:3:4")]
    [InlineData("-1:00")]
    public void TryParse_rejects_invalid_formats(string text)
    {
        PlaybackTime.TryParse(text, out _).Should().BeFalse();
    }
}
