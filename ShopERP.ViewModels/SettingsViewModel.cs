using ShopERP.Application.DTOs;
using ShopERP.Application.Interfaces;
using ShopERP.Shared.Mvvm;

namespace ShopERP.ViewModels;

public sealed class SettingsViewModel : BaseViewModel
{
    private readonly ILocalizationService _localization;
    private readonly IThemeService _themeService;
    private bool _isDarkModeEnabled;
    private string _backupPath = @"D:\ERPBackups";
    private LanguageOptionDto? _selectedLanguage;

    public string CompanyName  { get; set; } = "ShopERP Solutions Pvt Ltd";
    public string GstNumber    { get; set; } = "27ABCDE1234F1Z5";
    public string PrinterName  { get; set; } = "Microsoft Print to PDF";
    public string LicenseTier  { get; set; } = "Business Pro";

    public SettingsViewModel(ILocalizationService localization, IThemeService themeService)
    {
        _localization = localization;
        _themeService = themeService;

        // Initialize dark mode toggle from persisted preference
        _isDarkModeEnabled = _themeService.IsDarkMode;

        AvailableLanguages =
        [
            new LanguageOptionDto { Code = "en", DisplayName = "English" },
            new LanguageOptionDto { Code = "bn", DisplayName = "বাংলা" },
        ];

        SelectedLanguage = AvailableLanguages.FirstOrDefault(x =>
            x.Code.Equals(_localization.CurrentCulture.TwoLetterISOLanguageName,
                StringComparison.OrdinalIgnoreCase))
            ?? AvailableLanguages[0];
    }

    public List<LanguageOptionDto> AvailableLanguages { get; }

    public bool IsDarkModeEnabled
    {
        get => _isDarkModeEnabled;
        set
        {
            if (!SetProperty(ref _isDarkModeEnabled, value)) return;
            _themeService.SetDarkMode(value);
        }
    }

    public string BackupPath
    {
        get => _backupPath;
        set => SetProperty(ref _backupPath, value);
    }

    public LanguageOptionDto? SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (!SetProperty(ref _selectedLanguage, value) || value is null) return;
            _localization.SetCulture(value.Code);
        }
    }
}

