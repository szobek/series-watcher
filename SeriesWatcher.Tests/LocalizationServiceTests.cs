using FluentAssertions;
using SeriesWatcher.Services;

namespace SeriesWatcher.Tests;

public class LocalizationServiceTests
{
    [Fact]
    public void Default_language_is_english()
    {
        var loc = new LocalizationService();
        loc.CurrentId.Should().Be("en");
        loc.T("btn.stats").Should().Be("Statistics");
    }

    [Fact]
    public void SetLanguage_switches_to_hungarian()
    {
        var loc = new LocalizationService();
        loc.SetLanguage("hu");
        loc.T("btn.stats").Should().Be("Statisztika");
        loc.T("btn.add_folder").Should().Be("Mappa hozzáadása");
    }

    [Fact]
    public void Unknown_language_falls_back_to_english()
    {
        var loc = new LocalizationService();
        loc.GetLanguage("nope").Id.Should().Be("en");
        loc.GetLanguage(null).Id.Should().Be("en");
    }

    [Fact]
    public void Missing_key_falls_back_to_english_or_key()
    {
        var loc = new LocalizationService();
        loc.SetLanguage("hu");
        loc.T("btn.stats").Should().NotBeNullOrWhiteSpace();
        loc.T("totally.missing.key").Should().Be("totally.missing.key");
    }
}
