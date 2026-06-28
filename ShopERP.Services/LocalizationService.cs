using System.Globalization;
using System.IO;
using System.Reflection;
using System.Resources;
using System.Text.Json;
using ShopERP.Helpers;

namespace ShopERP.Services;

public sealed class LocalizationService : BaseViewModel
{
    private const string DefaultCulture = "en";
    private static readonly ResourceManager ResourceManager = new("ShopERP.Resources.Strings", Assembly.Load("ShopERP"));
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ShopERP",
        "user-preferences.json");

    private CultureInfo _currentCulture = CultureInfo.GetCultureInfo(DefaultCulture);

    private LocalizationService()
    {
    }

    public static LocalizationService Instance { get; } = new();

    public CultureInfo CurrentCulture
    {
        get => _currentCulture;
        private set => SetProperty(ref _currentCulture, value);
    }

    public string this[string key] => ResourceManager.GetString(key, CurrentCulture) ?? key;

    public void Initialize()
    {
        var languageCode = LoadSavedLanguage();
        SetCulture(languageCode, shouldPersist: false);
    }

    public void SetCulture(string? languageCode, bool shouldPersist = true)
    {
        var code = NormalizeLanguageCode(languageCode);
        var culture = CultureInfo.GetCultureInfo(code);

        CurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        // Force indexer reevaluation in bindings like Path=[Dashboard].
        OnPropertyChanged("Item[]");
        OnPropertyChanged(string.Empty);

        if (shouldPersist)
        {
            SaveLanguage(code);
        }
    }

    private static string NormalizeLanguageCode(string? languageCode)
    {
        return languageCode?.StartsWith("bn", StringComparison.OrdinalIgnoreCase) == true ? "bn" : "en";
    }

    private static void SaveLanguage(string languageCode)
    {
        var directory = Path.GetDirectoryName(SettingsPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var data = JsonSerializer.Serialize(new LocalizationPreference { Language = languageCode });
        File.WriteAllText(SettingsPath, data);
    }

    private static string LoadSavedLanguage()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                return DefaultCulture;
            }

            var json = File.ReadAllText(SettingsPath);
            var preferences = JsonSerializer.Deserialize<LocalizationPreference>(json);
            return NormalizeLanguageCode(preferences?.Language);
        }
        catch
        {
            return DefaultCulture;
        }
    }

    private sealed class LocalizationPreference
    {
        public string Language { get; set; } = DefaultCulture;
    }
}
