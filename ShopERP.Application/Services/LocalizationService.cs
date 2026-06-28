using System.Globalization;
using System.IO;
using System.Reflection;
using System.Resources;
using System.Text.Json;
using ShopERP.Application.Interfaces;
using ShopERP.Shared.Mvvm;

namespace ShopERP.Application.Services;

/// <summary>
/// Manages application UI culture and string resources.
/// Singleton — one shared instance injected via DI.
/// </summary>
public sealed class LocalizationService : BaseViewModel, ILocalizationService
{
    public static LocalizationService Instance { get; private set; } = null!;

    public LocalizationService()
    {
        Instance = this;
    }

    private const string DefaultCulture = "en";

    private static readonly ResourceManager ResourceManager =
        new("ShopERP.Resources.Strings", Assembly.Load("ShopERP.UI"));

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ShopERP",
        "user-preferences.json");

    private CultureInfo _currentCulture = CultureInfo.GetCultureInfo(DefaultCulture);

    public CultureInfo CurrentCulture
    {
        get => _currentCulture;
        private set => SetProperty(ref _currentCulture, value);
    }

    public string this[string key] =>
        ResourceManager.GetString(key, CurrentCulture) ?? key;

    public void Initialize()
    {
        var code = LoadSavedLanguage();
        SetCulture(code, shouldPersist: false);
    }

    public void SetCulture(string? languageCode, bool shouldPersist = true)
    {
        var code = Normalize(languageCode);
        var culture = CultureInfo.GetCultureInfo(code);

        CurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        // Force all indexed bindings (Path=[Key]) to re-evaluate
        OnPropertyChanged("Item[]");
        OnPropertyChanged(string.Empty);

        if (shouldPersist)
            SaveLanguage(code);
    }

    private static string Normalize(string? code) =>
        code?.StartsWith("bn", StringComparison.OrdinalIgnoreCase) == true ? "bn" : "en";

    private static void SaveLanguage(string code)
    {
        var dir = Path.GetDirectoryName(SettingsPath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);
        File.WriteAllText(SettingsPath,
            JsonSerializer.Serialize(new Preference { Language = code }));
    }

    private static string LoadSavedLanguage()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return DefaultCulture;
            var json = File.ReadAllText(SettingsPath);
            return Normalize(JsonSerializer.Deserialize<Preference>(json)?.Language);
        }
        catch { return DefaultCulture; }
    }

    private sealed class Preference { public string Language { get; set; } = DefaultCulture; }
}
