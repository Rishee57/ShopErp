using System.IO;
using System.Text.Json;

namespace ShopERP.Shared.Settings;

/// <summary>
/// Central read/write for the shared user-preferences.json file.
/// Both LocalizationService and ThemeService use this to avoid
/// overwriting each other's settings.
/// </summary>
public static class UserPreferencesStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ShopERP",
        "user-preferences.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    /// <summary>Load preferences from disk (returns defaults if file missing or corrupt).</summary>
    public static UserPreferences Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return new UserPreferences();

            var json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<UserPreferences>(json, JsonOptions)
                   ?? new UserPreferences();
        }
        catch
        {
            return new UserPreferences();
        }
    }

    /// <summary>
    /// Persist a single field without overwriting the other.
    /// Reads the current file, applies the mutation, then writes back.
    /// </summary>
    public static void Save(Action<UserPreferences> mutate)
    {
        var prefs = Load();
        mutate(prefs);

        var dir = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllText(FilePath,
            JsonSerializer.Serialize(prefs, JsonOptions));
    }
}
