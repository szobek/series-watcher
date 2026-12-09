using System.Windows;
using System.Windows.Media;
using FluentAssertions;
using SeriesWatcher.Services;
using MediaColor = System.Windows.Media.Color;

namespace SeriesWatcher.Tests;

public class ThemeServiceTests
{
    private readonly ThemeService _themes = new();

    [Fact]
    public void Themes_contains_four_built_in_themes()
    {
        _themes.Themes.Should().HaveCount(4);
        _themes.Themes.Select(t => t.Id).Should().BeEquivalentTo(
            ["midnight", "forest", "amber", "daylight"]);
    }

    [Fact]
    public void GetTheme_falls_back_to_midnight_for_unknown_id()
    {
        _themes.GetTheme(null).Id.Should().Be("midnight");
        _themes.GetTheme("").Id.Should().Be("midnight");
        _themes.GetTheme("nope").Id.Should().Be("midnight");
        _themes.GetTheme("FOREST").Id.Should().Be("forest");
    }

    [Fact]
    public void GetPalette_daylight_uses_light_background_and_dark_text()
    {
        var p = _themes.GetPalette("daylight");
        // Light bg: high luminance; dark text: low luminance
        Luminance(p.Bg).Should().BeGreaterThan(0.7);
        Luminance(p.Text).Should().BeLessThan(0.3);
        p.Accent.Should().NotBe(p.Bg);
    }

    [Fact]
    public void GetPalette_midnight_uses_dark_background()
    {
        var p = _themes.GetPalette("midnight");
        Luminance(p.Bg).Should().BeLessThan(0.2);
        Luminance(p.Text).Should().BeGreaterThan(0.7);
    }

    [Fact]
    public void Apply_sets_expected_brush_keys()
    {
        var resources = new ResourceDictionary();
        _themes.Apply("amber", resources);

        resources.Contains("BgBrush").Should().BeTrue();
        resources.Contains("ContinuePanelBrush").Should().BeTrue();
        resources.Contains("OnAccentBrush").Should().BeTrue();
        resources.Contains("HoverBrush").Should().BeTrue();
        resources.Contains("SelectedBrush").Should().BeTrue();
        resources.Contains("ProgressTrackBrush").Should().BeTrue();

        var accent = (SolidColorBrush)resources["AccentBrush"];
        accent.Color.Should().Be(_themes.GetPalette("amber").Accent);
    }

    private static double Luminance(MediaColor c)
    {
        // Relative luminance approximation in sRGB.
        static double Channel(byte v)
        {
            var s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }
}
