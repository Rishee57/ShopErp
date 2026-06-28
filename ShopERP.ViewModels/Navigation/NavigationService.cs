using ShopERP.Application.Interfaces;
using ShopERP.Shared.Mvvm;

namespace ShopERP.ViewModels.Navigation;

/// <summary>Maps navigation destination keys to ViewModel instances.</summary>
public sealed class NavigationService : INavigationService
{
    private readonly ILocalizationService _localization;
    private readonly System.IServiceProvider _serviceProvider;

    public NavigationService(ILocalizationService localization, System.IServiceProvider serviceProvider)
    {
        _localization = localization;
        _serviceProvider = serviceProvider;
    }

    public BaseViewModel Navigate(string destination) => destination switch
    {
        "Dashboard"      => (BaseViewModel)_serviceProvider.GetService(typeof(DashboardViewModel))!,
        "Billing"        => (BaseViewModel)_serviceProvider.GetService(typeof(BillingViewModel))!,
        "Inventory"      => (BaseViewModel)_serviceProvider.GetService(typeof(InventoryViewModel))!,
        "Reports"        => (BaseViewModel)_serviceProvider.GetService(typeof(ReportsViewModel))!,
        "Settings"       => (BaseViewModel)_serviceProvider.GetService(typeof(SettingsViewModel))!,
        "License"        => (BaseViewModel)_serviceProvider.GetService(typeof(LicenseViewModel))!,
        "Customers"      => (BaseViewModel)_serviceProvider.GetService(typeof(CustomersViewModel))!,
        "BackupSettings" => (BaseViewModel)_serviceProvider.GetService(typeof(BackupSettingsViewModel))!,
        "Products"       => new PlaceholderPageViewModel("Products",  "Catalog and SKU master management."),
        "Suppliers"      => new PlaceholderPageViewModel("Suppliers", "Vendor profiles and payable workflows."),
        "GST"            => new PlaceholderPageViewModel("GST",       "GST rates, filings, and reconciliation."),
        _                => (BaseViewModel)_serviceProvider.GetService(typeof(DashboardViewModel))!
    };
}
