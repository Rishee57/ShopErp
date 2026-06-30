using System.Windows;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;
using ShopERP.Application.Interfaces;
using ShopERP.Shared.Settings;

namespace ShopERP.Services;

/// <summary>
/// Applies dark/light theme at runtime by:
///   1. Switching MaterialDesign's <see cref="BaseTheme"/> via <see cref="PaletteHelper"/>.
///   2. Swapping the custom color brushes defined in Themes/Colors.xaml.
///   3. Persisting the preference to user-preferences.json.
/// </summary>
public sealed class ThemeService : IThemeService
{
    private readonly PaletteHelper _paletteHelper = new();

    public bool IsDarkMode { get; private set; }

    public void Initialize()
    {
        var prefs = UserPreferencesStore.Load();
        ApplyTheme(prefs.IsDarkMode);
        IsDarkMode = prefs.IsDarkMode;
    }

    public void SetDarkMode(bool isDark, bool shouldPersist = true)
    {
        if (IsDarkMode == isDark) return;

        ApplyTheme(isDark);
        IsDarkMode = isDark;

        if (shouldPersist)
            UserPreferencesStore.Save(p => p.IsDarkMode = isDark);
    }

    // ── Internals ──────────────────────────────────────────────────────────────

    private void ApplyTheme(bool isDark)
    {
        ApplyMaterialDesignBaseTheme(isDark);
        ApplyCustomBrushes(isDark);
    }

    /// <summary>Toggle MaterialDesign's base theme (affects all MD controls).</summary>
    private void ApplyMaterialDesignBaseTheme(bool isDark)
    {
        var theme = _paletteHelper.GetTheme();
        theme.SetBaseTheme(isDark ? BaseTheme.Dark : BaseTheme.Light);
        _paletteHelper.SetTheme(theme);
    }

    /// <summary>
    /// Swap our custom Color + Brush resources so that sidebar, cards,
    /// data-grids, captions, etc. match the dark or light palette.
    /// </summary>
    private static void ApplyCustomBrushes(bool isDark)
    {
        var res = System.Windows.Application.Current.Resources;

        var palette = isDark ? DarkPalette : LightPalette;

        foreach (var (key, color) in palette)
        {
            res[$"Color.{key}"] = color;
            res[$"Brush.{key}"] = new SolidColorBrush(color);
        }
    }

    // ── Color tables ───────────────────────────────────────────────────────────

    private static readonly Dictionary<string, Color> LightPalette = new()
    {
        // Backgrounds
        ["PageBackground"]    = ColorFromHex("#FFF4F8FC"),
        ["Surface"]           = ColorFromHex("#FFFFFFFF"),
        ["Panel"]             = ColorFromHex("#FFEAF2FB"),
        ["Border"]            = ColorFromHex("#FFD9E4F0"),
        ["SidebarBackground"] = ColorFromHex("#FFF8FBFF"),
        ["AccentSoft"]        = ColorFromHex("#FFDBEEFF"),
        ["AccentStrong"]      = ColorFromHex("#FF1565C0"),
        ["Caption"]           = ColorFromHex("#FF6E7D91"),
        // Text / Foregrounds
        ["TextPrimary"]       = ColorFromHex("#FF0F172A"),
        ["TextSecondary"]     = ColorFromHex("#FF64748B"),
        ["TextInverse"]       = ColorFromHex("#FFFFFFFF"),
        ["InputBackground"]   = ColorFromHex("#FFF8FAFC"),
        ["HoverBackground"]   = ColorFromHex("#FFF0F9FF"),
        ["OverlayBackground"] = ColorFromHex("#80FFFFFF"),
    };

    private static readonly Dictionary<string, Color> DarkPalette = new()
    {
        // Backgrounds
        ["PageBackground"]    = ColorFromHex("#FF0F1117"),
        ["Surface"]           = ColorFromHex("#FF1A1D27"),
        ["Panel"]             = ColorFromHex("#FF242836"),
        ["Border"]            = ColorFromHex("#FF3A3F4B"),
        ["SidebarBackground"] = ColorFromHex("#FF12141C"),
        ["AccentSoft"]        = ColorFromHex("#FF1A3A5C"),
        ["AccentStrong"]      = ColorFromHex("#FF64B5F6"),
        ["Caption"]           = ColorFromHex("#FF9EA7B4"),
        // Text / Foregrounds — high contrast for readability
        ["TextPrimary"]       = ColorFromHex("#FFF1F5F9"),
        ["TextSecondary"]     = ColorFromHex("#FF94A3B8"),
        ["TextInverse"]       = ColorFromHex("#FF0F172A"),
        ["InputBackground"]   = ColorFromHex("#FF1E2230"),
        ["HoverBackground"]   = ColorFromHex("#FF252B3B"),
        ["OverlayBackground"] = ColorFromHex("#B0000000"),
    };

    private static Color ColorFromHex(string hex)
        => (Color)ColorConverter.ConvertFromString(hex);
}
