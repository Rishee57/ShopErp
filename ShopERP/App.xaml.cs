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

        // Navigation (ViewModel-layer concern)
        services.AddSingleton<INavigationService, NavigationService>();

        // ViewModels — Transient so each navigation creates a fresh instance
        services.AddTransient<MainViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<BillingViewModel>();
        services.AddTransient<InventoryViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<ReportsViewModel>();
        services.AddTransient<LicenseViewModel>();
        services.AddTransient<PlaceholderPageViewModel>();
        services.AddTransient<CustomersViewModel>();
        services.AddTransient<BackupSettingsViewModel>();

        _services = services.BuildServiceProvider();
        WriteStartupLog("DI container built.");

        // ── 2. Initialize localization ────────────────────────────────────────
        var localization = _services.GetRequiredService<ILocalizationService>();
        localization.Initialize();
        WriteStartupLog($"Localization initialized: {localization.CurrentCulture.Name}");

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
        var loginVm = _services.GetRequiredService<LoginViewModel>();
        var loginWindow = new Views.LoginWindow { DataContext = loginVm };

        loginVm.LoginSuccessful += (_, _) =>
        {
            WriteStartupLog($"Login successful — user: {loginVm.Username}");
            var mainVm = _services.GetRequiredService<MainViewModel>();
            var mainWindow = new MainWindow { DataContext = mainVm };
            mainWindow.Show();
            loginWindow.Close();
        };

        loginWindow.Show();

        base.OnStartup(e);
        WriteStartupLog("OnStartup completed — LoginWindow shown.");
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
