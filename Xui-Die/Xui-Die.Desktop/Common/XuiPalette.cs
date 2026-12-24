using Avalonia.Media;
using Avalonia.Styling;

namespace v2rayN.Desktop.Common;

/// <summary>
/// Palette for the redesigned desktop UI. The theme-specific brushes live in
/// Assets/XuiTheme.axaml; only the accent brush instances are shared and updated here.
/// </summary>
public static class XuiPalette
{
    public const string DefaultAccent = "green";

    public sealed record AccentColors(
        string Accent,
        string AccentHover,
        string Solid,
        string SolidHover,
        string Soft,
        string Soft2,
        string Selected,
        string Ring);

    public static IReadOnlyList<string> AccentKeys { get; } = [DefaultAccent, "blue", "violet", "orange"];

    private static readonly Dictionary<string, (AccentColors Light, AccentColors Dark)> Accents = new()
    {
        ["green"] = (
            new("#157a52", "#116643", "#157a52", "#116643", "#e7f4ee", "#f3faf7", "#eaf5f0", "#33157a52"),
            new("#7bd7b0", "#a7e8cd", "#157a52", "#116647", "#2b48be8b", "#1348be8b", "#102e25", "#3d7bd7b0")),
        ["blue"] = (
            new("#2563eb", "#1d4ed8", "#2563eb", "#1d4ed8", "#eaf2ff", "#f5f9ff", "#edf4ff", "#332563eb"),
            new("#7db1ff", "#a4c8ff", "#2e6de2", "#3c7bef", "#2b5491f4", "#135491f4", "#172a42", "#3d7db1ff")),
        ["violet"] = (
            new("#6554d9", "#5241bd", "#6252d3", "#5142bc", "#eeecfd", "#f7f6fe", "#f0eeff", "#336554d9"),
            new("#b6a8ff", "#cfc6ff", "#6b59d9", "#7b6aeb", "#308b78f4", "#178b78f4", "#242342", "#3db6a8ff")),
        ["orange"] = (
            new("#b65a1b", "#9b4a12", "#bf5f1f", "#a44f16", "#fcf0e6", "#fef8f3", "#fdf3ea", "#33b65a1b"),
            new("#f2b178", "#ffc899", "#c76a28", "#dc7a35", "#2ede863a", "#17de863a", "#33261c", "#3df2b178")),
    };

    public static string NormalizeAccent(string? accent)
    {
        return !accent.IsNullOrEmpty() && Accents.ContainsKey(accent) ? accent : DefaultAccent;
    }

    /// <summary>Applies the requested theme and accent to the application resources.</summary>
    public static void Apply(string? theme, string? accent)
    {
        var app = Application.Current;
        if (app is null)
        {
            return;
        }

        var isDark = IsDark(theme);
        var variant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
        app.RequestedThemeVariant = variant;

        accent = NormalizeAccent(accent);
        var colors = isDark ? Accents[accent].Dark : Accents[accent].Light;

        SetBrush(app, "XuiAccentBrush", colors.Accent, variant);
        SetBrush(app, "XuiAccentHoverBrush", colors.AccentHover, variant);
        SetBrush(app, "XuiAccentSolidBrush", colors.Solid, variant);
        SetBrush(app, "XuiAccentSolidHoverBrush", colors.SolidHover, variant);
        SetBrush(app, "XuiAccentSoftBrush", colors.Soft, variant);
        SetBrush(app, "XuiAccentSoft2Brush", colors.Soft2, variant);
        SetBrush(app, "XuiAccentSelectedBrush", colors.Selected, variant);
        SetBrush(app, "XuiAccentRingBrush", colors.Ring, variant);

        // Keep the remaining Semi controls on the same accent.
        SetBrush(app, "SemiColorPrimary", colors.Solid, variant);
        SetBrush(app, "SemiColorPrimaryPointerover", colors.SolidHover, variant);
        SetBrush(app, "SemiColorPrimaryActive", colors.SolidHover, variant);
        SetBrush(app, "SemiColorPrimaryLight", colors.Soft, variant);
        SetBrush(app, "SemiColorPrimaryLightPointerover", colors.Soft2, variant);
        SetBrush(app, "SemiColorPrimaryLightActive", colors.Soft, variant);
        SetBrush(app, "SemiColorFocusBorder", colors.Accent, variant);
    }

    public static bool IsDark(string? theme)
    {
        return theme is nameof(ETheme.Dark) or "Dark" or "Dusk" or "NightSky";
    }

    public static Color GetColor(string hex)
    {
        return Color.Parse(hex);
    }

    private static void SetBrush(Application app, string key, string hex, ThemeVariant variant)
    {
        if (app.TryGetResource(key, variant, out var value) && value is SolidColorBrush brush)
        {
            brush.Color = Color.Parse(hex);
            return;
        }

        // Token not found in the current theme: add an application-level brush.
        app.Resources[key] = new SolidColorBrush(Color.Parse(hex));
    }
}
