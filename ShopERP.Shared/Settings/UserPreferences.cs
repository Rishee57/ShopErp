namespace ShopERP.Shared.Settings;

/// <summary>
/// Shared user preferences model — persisted as JSON to %LocalAppData%\ShopERP\user-preferences.json.
/// Used by both LocalizationService (language) and ThemeService (dark mode).
/// </summary>
public sealed class UserPreferences
{
    public string Language { get; set; } = "en";
    public bool IsDarkMode { get; set; } = false;
}
