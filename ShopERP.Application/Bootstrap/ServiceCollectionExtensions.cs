using Microsoft.Extensions.DependencyInjection;
using ShopERP.Application.Interfaces;
using ShopERP.Application.Services;

namespace ShopERP.Application.Bootstrap;

public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Singleton — one shared localization state for the app lifetime
        services.AddSingleton<ILocalizationService, LocalizationService>();

        // Singleton — one session for the app lifetime
        services.AddSingleton<ISessionService, SessionService>();

        // Transient — fresh instance per operation
        services.AddTransient<IUserService, UserService>();
        services.AddTransient<ICustomerService, CustomerService>();
        services.AddTransient<IProductService, ProductService>();
        services.AddTransient<IGoogleAuthService, GoogleAuthService>();
        services.AddTransient<IGoogleDriveBackupService, GoogleDriveBackupService>();
        services.AddTransient<IBackupService, BackupService>();
        services.AddTransient<IRestoreService, RestoreService>();

        return services;
    }
}
