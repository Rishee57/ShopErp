namespace ShopERP.Application.Interfaces;

/// <summary>
/// Abstracts dark/light theme switching so ViewModels can toggle
/// without depending on WPF or MaterialDesign.
/// </summary>
public interface IThemeService
{
    /// <summary>Whether the application is currently in dark mode.</summary>
    bool IsDarkMode { get; }

    /// <summary>Switch between dark and light mode at runtime.</summary>
    /// <param name="isDark">True for dark mode, false for light.</param>
    /// <param name="shouldPersist">Whether to save the preference to disk.</param>
    void SetDarkMode(bool isDark, bool shouldPersist = true);

    /// <summary>Load the saved preference and apply the theme on startup.</summary>
    void Initialize();
}
