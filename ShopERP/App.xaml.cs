using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ShopERP.Application.Bootstrap;
using ShopERP.Application.Interfaces;
using ShopERP.Application.Services;
using ShopERP.Infrastructure.Bootstrap;
using ShopERP.Infrastructure.Database;
using ShopERP.Services;
using ShopERP.Shared.Constants;
using ShopERP.ViewModels;
using ShopERP.ViewModels.Navigation;

namespace ShopERP;

public partial class App : global::System.Windows.Application
{
    private static readonly string LogDirectory  = Path.Combine(AppContext.BaseDirectory, "Logs");
    private static readonly string StartupLogPath = Path.Combine(LogDirectory, "startup.log");

    private IServiceProvider _services = null!;
    public static IServiceProvider ServiceProvider => ((App)global::System.Windows.Application.Current)._services;

    public App()
    {
        RegisterGlobalExceptionHandlers();
        WriteStartupLog("App constructor reached.");
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        WriteStartupLog("OnStartup entered.");

        // ── 1. Build DI container ─────────────────────────────────────────────
        var services = new ServiceCollection();

        services.AddLogging(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Debug);
            builder.AddConsole();
        });

        services.AddInfrastructure(AppConstants.ConnectionString);
        services.AddApplication();

        // Theme service — singleton so dark/light mode is consistent app-wide
        services.AddSingleton<IThemeService, ThemeService>();

        // Navigation (ViewModel-layer concern)
        services.AddSingleton<INavigationService, NavigationService>();

        // ViewModels — Transient so each navigation creates a fresh instance
        services.AddTransient<MainViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<RegisterViewModel>();
        services.AddTransient<ForgotPasswordViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<BillingViewModel>();
        services.AddTransient<InventoryViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<ReportsViewModel>();
        services.AddTransient<LicenseViewModel>();
        services.AddTransient<PlaceholderPageViewModel>();
        services.AddTransient<CustomersViewModel>();
        services.AddTransient<ProductsViewModel>();
        services.AddTransient<BackupSettingsViewModel>();

        _services = services.BuildServiceProvider();
        WriteStartupLog("DI container built.");

        // ── 2. Initialize localization ────────────────────────────────────────
        var localization = _services.GetRequiredService<ILocalizationService>();
        localization.Initialize();
        WriteStartupLog($"Localization initialized: {localization.CurrentCulture.Name}");

        // ── 2b. Initialize theme (dark / light) ──────────────────────────────
        var theme = _services.GetRequiredService<IThemeService>();
        theme.Initialize();
        WriteStartupLog($"Theme initialized: {(theme.IsDarkMode ? "Dark" : "Light")}");

        // ── 3. Initialize database ────────────────────────────────────────────
        try
        {
            WriteStartupLog("Initializing database...");
            var dbInit = _services.GetRequiredService<DatabaseInitializer>();
            await dbInit.InitializeAsync();
            WriteStartupLog("Database initialized successfully.");
        }
        catch (Exception ex)
        {
            WriteStartupLog($"Database initialization failed: {ex}");
        }

        // ── 4. Show LoginWindow → on success → MainWindow ────────────────────
        ShowLoginWindow();

        base.OnStartup(e);
        WriteStartupLog("OnStartup completed — LoginWindow shown.");
    }

    // ── Window Navigation Helpers ─────────────────────────────────────────────

    private void ShowLoginWindow()
    {
        var loginVm = _services.GetRequiredService<LoginViewModel>();
        var loginWindow = new Views.LoginWindow { DataContext = loginVm };

        loginVm.LoginSuccessful += (_, _) =>
        {
            WriteStartupLog($"Login successful — user: {loginVm.Username}");
            var mainVm = _services.GetRequiredService<MainViewModel>();
            var mainWindow = new MainWindow { DataContext = mainVm };
            mainWindow.Closed += (_, _) => Shutdown();
            mainWindow.Show();
            loginWindow.Close();
        };

        loginVm.CreateAccountRequested += (_, _) =>
        {
            ShowRegisterWindow();
            loginWindow.Close();
        };

        loginVm.ForgotPasswordRequested += (_, _) =>
        {
            ShowForgotPasswordWindow();
            loginWindow.Close();
        };

        loginWindow.Show();
    }

    private void ShowRegisterWindow()
    {
        var registerVm = _services.GetRequiredService<RegisterViewModel>();
        var registerWindow = new Views.RegisterWindow { DataContext = registerVm };

        registerVm.RegistrationSuccessful += (_, _) =>
        {
            ShowLoginWindow();
            registerWindow.Close();
        };

        registerVm.BackToLoginRequested += (_, _) =>
        {
            ShowLoginWindow();
            registerWindow.Close();
        };

        registerWindow.Show();
    }

    private void ShowForgotPasswordWindow()
    {
        var forgotVm = _services.GetRequiredService<ForgotPasswordViewModel>();
        var forgotWindow = new Views.ForgotPasswordWindow { DataContext = forgotVm };

        forgotVm.PasswordResetSuccessful += (_, _) =>
        {
            ShowLoginWindow();
            forgotWindow.Close();
        };

        forgotVm.BackToLoginRequested += (_, _) =>
        {
            ShowLoginWindow();
            forgotWindow.Close();
        };

        forgotWindow.Show();
    }

    // ── Global exception handlers ─────────────────────────────────────────────

    private void RegisterGlobalExceptionHandlers()
    {
        DispatcherUnhandledException              += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;
        TaskScheduler.UnobservedTaskException      += OnUnobservedTaskException;
        WriteStartupLog("Global exception handlers registered.");
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        => WriteStartupLog($"DispatcherUnhandledException: {e.Exception}");

    private static void OnCurrentDomainUnhandledException(object? sender, UnhandledExceptionEventArgs e)
        => WriteStartupLog($"CurrentDomain.UnhandledException: {e.ExceptionObject}");

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        => WriteStartupLog($"TaskScheduler.UnobservedTaskException: {e.Exception}");

    private static void WriteStartupLog(string message)
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} | {message}{Environment.NewLine}";
            File.AppendAllText(StartupLogPath, line, Encoding.UTF8);
        }
        catch
        {
            // Logging must never block startup
        }
    }
}
