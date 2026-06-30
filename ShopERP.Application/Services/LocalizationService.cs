using System.Globalization;
using System.Reflection;
using System.Resources;
using ShopERP.Application.Interfaces;
using ShopERP.Shared.Mvvm;
using ShopERP.Shared.Settings;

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
            UserPreferencesStore.Save(p => p.Language = code);
    }

    private static string Normalize(string? code) =>
        code?.StartsWith("bn", StringComparison.OrdinalIgnoreCase) == true ? "bn" : "en";

    private static string LoadSavedLanguage()
    {
        var prefs = UserPreferencesStore.Load();
        return Normalize(prefs.Language);
    }
}
