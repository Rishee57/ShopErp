using Microsoft.Extensions.DependencyInjection;
using ShopERP.Application.Interfaces;
using ShopERP.Application.Services;
using ShopERP.Domain.Interfaces.Repositories;
using ShopERP.Infrastructure.Database;
using ShopERP.Infrastructure.Repositories;

namespace ShopERP.Infrastructure.Bootstrap;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, string connectionString)
    {
        // Singleton — one factory for the app lifetime
        services.AddSingleton<IConnectionFactory>(_ => new ConnectionFactory(connectionString));

        // Singleton — runs once at startup
        services.AddSingleton<DatabaseInitializer>();

        // Transient — new instance per logical operation
        services.AddTransient<IUserRepository, UserRepository>();
        services.AddTransient<IProductRepository, ProductRepository>();
        services.AddTransient<ICustomerRepository, CustomerRepository>();
        services.AddTransient<IGoogleAccountRepository, GoogleAccountRepository>();
        services.AddTransient<IBackupHistoryRepository, BackupHistoryRepository>();
        services.AddTransient<IBackupSettingsRepository, BackupSettingsRepository>();
        services.AddTransient<ICustomerService, CustomerService>();
        services.AddTransient<IReportRepository>(_ => new ReportRepository(connectionString));

        return services;
    }
}
