using FluentAssertions;
using SeriesWatcher.Services;

namespace SeriesWatcher.Tests;

public class VlcHttpPlaybackTrackerTests
{
    [Fact]
    public void TryReadStatus_parses_time_and_length()
    {
        const string xml =
            """
            <?xml version="1.0" encoding="utf-8" standalone="yes" ?>
            <root>
              <time>754</time>
              <length>2654</length>
              <state>playing</state>
            </root>
            """;

        VlcHttpPlaybackTracker.TryReadStatus(xml, out var time, out var length).Should().BeTrue();
        time.Should().Be(754);
        length.Should().Be(2654);
    }

    [Fact]
    public void TryReadStatus_returns_false_for_invalid_xml()
    {
        VlcHttpPlaybackTracker.TryReadStatus("not-xml", out _, out _).Should().BeFalse();
    }

    [Fact]
    public void TryReadStatus_parses_filename_from_meta()
    {
        const string xml =
            """
            <?xml version="1.0" encoding="utf-8" standalone="yes" ?>
            <root>
              <time>120</time>
              <length>900</length>
              <information>
                <category name="meta">
                  <info name="filename">Show.S01E02.mkv</info>
                </category>
              </information>
            </root>
            """;

        VlcHttpPlaybackTracker.TryReadStatus(xml, out var time, out var length, out var media).Should().BeTrue();
        time.Should().Be(120);
        length.Should().Be(900);
        media.Should().Be("Show.S01E02.mkv");
    }
}
