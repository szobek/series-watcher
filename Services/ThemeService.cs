using System.Windows;
using System.Windows.Media;
using SeriesWatcher.Models;
using MediaColor = System.Windows.Media.Color;

namespace SeriesWatcher.Services;

public sealed class ThemeService
{
    public const string DefaultThemeId = "midnight";

    private static readonly IReadOnlyList<AppTheme> ThemesList =
    [
        new() { Id = "midnight", DisplayName = "Midnight" },
        new() { Id = "forest", DisplayName = "Forest" },
        new() { Id = "amber", DisplayName = "Amber" },
        new() { Id = "daylight", DisplayName = "Daylight" }
    ];

    public IReadOnlyList<AppTheme> Themes => ThemesList;

    public AppTheme GetTheme(string? themeId)
    {
        var id = string.IsNullOrWhiteSpace(themeId) ? DefaultThemeId : themeId.Trim().ToLowerInvariant();
        return ThemesList.FirstOrDefault(t => t.Id == id) ?? ThemesList[0];
    }

    public void Apply(string? themeId, ResourceDictionary? resources = null)
    {
        resources ??= System.Windows.Application.Current?.Resources
            ?? throw new InvalidOperationException("No Application.Current resources available.");

        var palette = GetPalette(GetTheme(themeId).Id);
        SetBrush(resources, "BgBrush", palette.Bg);
        SetBrush(resources, "PanelBrush", palette.Panel);
        SetBrush(resources, "PanelAltBrush", palette.PanelAlt);
        SetBrush(resources, "BorderBrushKey", palette.Border);
        SetBrush(resources, "TextBrush", palette.Text);
        SetBrush(resources, "MutedBrush", palette.Muted);
        SetBrush(resources, "AccentBrush", palette.Accent);
        SetBrush(resources, "AccentDarkBrush", palette.AccentDark);
        SetBrush(resources, "DangerBrush", palette.Danger);
        SetBrush(resources, "HoverBrush", palette.Hover);
        SetBrush(resources, "SelectedBrush", palette.Selected);
        SetBrush(resources, "ProgressTrackBrush", palette.ProgressTrack);
        SetBrush(resources, "OnAccentBrush", palette.OnAccent);
        SetBrush(resources, "ContinuePanelBrush", palette.ContinuePanel);
    }

    public ThemePalette GetPalette(string themeId) => themeId switch
    {
        "forest" => new ThemePalette(
            Bg: ColorFrom("#0F1A14"),
            Panel: ColorFrom("#1A2B22"),
            PanelAlt: ColorFrom("#243830"),
            Border: ColorFrom("#355044"),
            Text: ColorFrom("#F0FDF4"),
            Muted: ColorFrom("#86A899"),
            Accent: ColorFrom("#4ADE80"),
            AccentDark: ColorFrom("#16A34A"),
            Danger: ColorFrom("#F87171"),
            Hover: ColorFrom("#2D4A3C"),
            Selected: ColorFrom("#1E3D2F"),
            ProgressTrack: ColorFrom("#355044"),
            OnAccent: ColorFrom("#052E16"),
            ContinuePanel: ColorFrom("#13261C")),
        "amber" => new ThemePalette(
            Bg: ColorFrom("#1A1410"),
            Panel: ColorFrom("#2A211A"),
            PanelAlt: ColorFrom("#3A2E24"),
            Border: ColorFrom("#5C4A3A"),
            Text: ColorFrom("#FFF7ED"),
            Muted: ColorFrom("#A89080"),
            Accent: ColorFrom("#FB923C"),
            AccentDark: ColorFrom("#EA580C"),
            Danger: ColorFrom("#F87171"),
            Hover: ColorFrom("#4A3A2E"),
            Selected: ColorFrom("#3D2A1A"),
            ProgressTrack: ColorFrom("#5C4A3A"),
            OnAccent: ColorFrom("#431407"),
            ContinuePanel: ColorFrom("#261A12")),
        "daylight" => new ThemePalette(
            Bg: ColorFrom("#F4F7FB"),
            Panel: ColorFrom("#FFFFFF"),
            PanelAlt: ColorFrom("#E8EEF5"),
            Border: ColorFrom("#C5D0DC"),
            Text: ColorFrom("#0F172A"),
            Muted: ColorFrom("#475569"),
            Accent: ColorFrom("#0369A1"),
            AccentDark: ColorFrom("#075985"),
            Danger: ColorFrom("#DC2626"),
            Hover: ColorFrom("#D6E0EB"),
            Selected: ColorFrom("#DBEAFE"),
            ProgressTrack: ColorFrom("#D0D8E2"),
            OnAccent: ColorFrom("#FFFFFF"),
            ContinuePanel: ColorFrom("#F0F9FF")),
        _ => new ThemePalette(
            Bg: ColorFrom("#111827"),
            Panel: ColorFrom("#1F2937"),
            PanelAlt: ColorFrom("#273449"),
            Border: ColorFrom("#374151"),
            Text: ColorFrom("#F9FAFB"),
            Muted: ColorFrom("#9CA3AF"),
            Accent: ColorFrom("#38BDF8"),
            AccentDark: ColorFrom("#0284C7"),
            Danger: ColorFrom("#F87171"),
            Hover: ColorFrom("#334155"),
            Selected: ColorFrom("#1E3A4C"),
            ProgressTrack: ColorFrom("#374151"),
            OnAccent: ColorFrom("#0F172A"),
            ContinuePanel: ColorFrom("#152033"))
    };

    private static void SetBrush(ResourceDictionary resources, string key, MediaColor color)
    {
        resources[key] = new SolidColorBrush(color);
    }

    private static MediaColor ColorFrom(string hex) =>
        (MediaColor)System.Windows.Media.ColorConverter.ConvertFromString(hex)!;
}

public readonly record struct ThemePalette(
    MediaColor Bg,
    MediaColor Panel,
    MediaColor PanelAlt,
    MediaColor Border,
    MediaColor Text,
    MediaColor Muted,
    MediaColor Accent,
    MediaColor AccentDark,
    MediaColor Danger,
    MediaColor Hover,
    MediaColor Selected,
    MediaColor ProgressTrack,
    MediaColor OnAccent,
    MediaColor ContinuePanel);
