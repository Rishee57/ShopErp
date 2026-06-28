using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Threading;
using ShopERP.Application.Interfaces;
using ShopERP.Shared.Mvvm;
using ShopERP.ViewModels.Navigation;

namespace ShopERP.ViewModels;

public sealed class MainViewModel : BaseViewModel
{
    private readonly INavigationService _navigationService;
    private readonly ILocalizationService _localization;
    private readonly ISessionService _session;
    private readonly DispatcherTimer _clockTimer;
    private BaseViewModel _currentViewModel = null!;
    private bool _isSidebarExpanded = true;

    public MainViewModel(INavigationService navigationService, ILocalizationService localization, ISessionService session)
    {
        _navigationService = navigationService;
        _localization = localization;
        _session = session;

        _localization.PropertyChanged += (_, _) => OnPropertyChanged(nameof(StatusMessage));

        NavigateCommand      = new RelayCommand(ExecuteNavigate);
        ToggleSidebarCommand = new RelayCommand(_ => IsSidebarExpanded = !IsSidebarExpanded);

        CurrentViewModel = _navigationService.Navigate("Dashboard");
        SelectedMenu     = "Dashboard";

        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => OnPropertyChanged(nameof(CurrentDateTime));
        _clockTimer.Start();
    }

    public ICommand NavigateCommand      { get; }
    public ICommand ToggleSidebarCommand { get; }

    public string CurrentDateTime => DateTime.Now.ToString("ddd, dd MMM yyyy HH:mm:ss");
    public string CurrentUser     => _session.CurrentUser?.FullName ?? "User";
    public string CompanyName     => "ShopERP Solutions Pvt Ltd";
    public string StatusMessage   => _localization["SystemReady"];
    public string SelectedMenu    { get; private set; } = string.Empty;
    public double SidebarWidth    => IsSidebarExpanded ? 230 : 72;

    public bool IsSidebarExpanded
    {
        get => _isSidebarExpanded;
        set
        {
            if (!SetProperty(ref _isSidebarExpanded, value)) return;
            OnPropertyChanged(nameof(SidebarWidth));
        }
    }

    public BaseViewModel CurrentViewModel
    {
        get => _currentViewModel;
        private set => SetProperty(ref _currentViewModel, value);
    }

    public bool IsDashboardSelected => SelectedMenu == "Dashboard";
    public bool IsBillingSelected   => SelectedMenu == "Billing";
    public bool IsProductsSelected  => SelectedMenu == "Products";
    public bool IsInventorySelected => SelectedMenu == "Inventory";
    public bool IsCustomersSelected => SelectedMenu == "Customers";
    public bool IsSuppliersSelected => SelectedMenu == "Suppliers";
    public bool IsReportsSelected   => SelectedMenu == "Reports";
    public bool IsGstSelected       => SelectedMenu == "GST";
    public bool IsSettingsSelected  => SelectedMenu == "Settings";
    public bool IsLicenseSelected   => SelectedMenu == "License";

    private void ExecuteNavigate(object? parameter)
    {
        if (parameter is not string dest || string.IsNullOrWhiteSpace(dest)) return;

        CurrentViewModel = _navigationService.Navigate(dest);
        SelectedMenu     = dest;

        OnPropertyChanged(nameof(SelectedMenu));
        OnPropertyChanged(nameof(IsDashboardSelected));
        OnPropertyChanged(nameof(IsBillingSelected));
        OnPropertyChanged(nameof(IsProductsSelected));
        OnPropertyChanged(nameof(IsInventorySelected));
        OnPropertyChanged(nameof(IsCustomersSelected));
        OnPropertyChanged(nameof(IsSuppliersSelected));
        OnPropertyChanged(nameof(IsReportsSelected));
        OnPropertyChanged(nameof(IsGstSelected));
        OnPropertyChanged(nameof(IsSettingsSelected));
        OnPropertyChanged(nameof(IsLicenseSelected));
    }
}