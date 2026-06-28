using System.Collections.ObjectModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using ShopERP.Application.DTOs;
using ShopERP.Application.Interfaces;
using ShopERP.Shared.Mvvm;
using WpfApp = global::System.Windows.Application;

namespace ShopERP.ViewModels;

public sealed class CustomersViewModel : BaseViewModel
{
    private readonly ICustomerService            _customerService;
    private readonly ILogger<CustomersViewModel> _logger;

    /// <summary>
    /// Injected by the UI layer (CustomersPage code-behind) to open the Add/Edit dialog.
    /// This keeps ViewModels free of UI assembly references.
    /// </summary>
    public Func<CustomerDialogViewModel, Task>? ShowDialogAsync { get; set; }

    private CancellationTokenSource _searchCts = new();

    public CustomersViewModel(ICustomerService customerService, ILogger<CustomersViewModel> logger)
    {
        _customerService = customerService;
        _logger          = logger;

        Customers = new ObservableCollection<CustomerDto>();

        AddCommand        = new RelayCommand(_ => OpenDialog(null));
        EditCommand       = new RelayCommand(p => OpenDialog(p as CustomerDto), p => p is CustomerDto);
        DeactivateCommand = new RelayCommand(async p => await DeactivateAsync(p as CustomerDto), p => p is CustomerDto);
        RefreshCommand    = new RelayCommand(async _ => await LoadAsync());
        NextPageCommand   = new RelayCommand(async _ => await GoPageAsync(CurrentPage + 1), _ => CurrentPage < TotalPages);
        PrevPageCommand   = new RelayCommand(async _ => await GoPageAsync(CurrentPage - 1), _ => CurrentPage > 1);
        ExportCsvCommand  = new RelayCommand(async _ => await ExportCsvAsync());

        _ = LoadAsync();
    }

    // ── Collections & state ───────────────────────────────────────────────────

    public ObservableCollection<CustomerDto> Customers { get; }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    private bool _isEmpty;
    public bool IsEmpty
    {
        get => _isEmpty;
        set => SetProperty(ref _isEmpty, value);
    }

    private string _toastMessage = string.Empty;
    public string ToastMessage
    {
        get => _toastMessage;
        set => SetProperty(ref _toastMessage, value);
    }

    private bool _toastVisible;
    public bool ToastVisible
    {
        get => _toastVisible;
        set => SetProperty(ref _toastVisible, value);
    }

    // ── Search ────────────────────────────────────────────────────────────────

    private string _searchText = string.Empty;
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                _ = DebounceSearchAsync(value);
        }
    }

    // ── Pagination ────────────────────────────────────────────────────────────

    private int _currentPage = 1;
    public int CurrentPage
    {
        get => _currentPage;
        set => SetProperty(ref _currentPage, value);
    }

    private int _totalPages = 1;
    public int TotalPages
    {
        get => _totalPages;
        set => SetProperty(ref _totalPages, value);
    }

    private int _totalCount;
    public int TotalCount
    {
        get => _totalCount;
        set => SetProperty(ref _totalCount, value);
    }

    public int PageSize { get; } = 15;

    // ── Stats cards ───────────────────────────────────────────────────────────

    private int _totalCustomers;
    public int TotalCustomers
    {
        get => _totalCustomers;
        set => SetProperty(ref _totalCustomers, value);
    }

    private int _activeCustomers;
    public int ActiveCustomers
    {
        get => _activeCustomers;
        set => SetProperty(ref _activeCustomers, value);
    }

    private string _pendingBalance = "₹0";
    public string PendingBalance
    {
        get => _pendingBalance;
        set => SetProperty(ref _pendingBalance, value);
    }

    private int _newThisMonth;
    public int NewThisMonth
    {
        get => _newThisMonth;
        set => SetProperty(ref _newThisMonth, value);
    }

    // ── Commands ──────────────────────────────────────────────────────────────

    public ICommand AddCommand       { get; }
    public ICommand EditCommand      { get; }
    public ICommand DeactivateCommand { get; }
    public ICommand RefreshCommand   { get; }
    public ICommand NextPageCommand  { get; }
    public ICommand PrevPageCommand  { get; }
    public ICommand ExportCsvCommand { get; }

    // ── Load / Search / Paging ────────────────────────────────────────────────

    private async Task LoadAsync(CancellationToken ct = default)
    {
        IsBusy = true;
        try
        {
            // Stats
            var stats = await _customerService.GetStatsAsync(ct);
            TotalCustomers  = stats.TotalCustomers;
            ActiveCustomers = stats.ActiveCustomers;
            PendingBalance  = $"₹{stats.PendingBalance:N0}";
            NewThisMonth    = stats.NewThisMonth;

            // Paged data
            var (items, total) = await _customerService.GetPagedAsync(_searchText, CurrentPage, PageSize, ct);
            TotalCount = total;
            TotalPages = Math.Max(1, (int)Math.Ceiling((double)total / PageSize));

            WpfApp.Current.Dispatcher.Invoke(() =>
            {
                Customers.Clear();
                foreach (var c in items) Customers.Add(c);
            });

            IsEmpty = Customers.Count == 0;
        }
        catch (OperationCanceledException) { /* search debounce */ }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading customers");
            ShowToast("Failed to load customers.");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task DebounceSearchAsync(string query)
    {
        _searchCts.Cancel();
        _searchCts = new CancellationTokenSource();
        var ct = _searchCts.Token;

        try
        {
            await Task.Delay(300, ct);   // 300ms debounce
            CurrentPage = 1;
            await LoadAsync(ct);
        }
        catch (OperationCanceledException) { }
    }

    private async Task GoPageAsync(int page)
    {
        CurrentPage = page;
        await LoadAsync();
    }

    // ── CRUD ──────────────────────────────────────────────────────────────────

    private async void OpenDialog(CustomerDto? existing)
    {
        var dialogVm = new CustomerDialogViewModel(existing);

        if (ShowDialogAsync is not null)
        {
            await ShowDialogAsync(dialogVm);
        }

        if (!dialogVm.Confirmed) return;

        if (existing is null)
        {
            var dto = new CreateCustomerDto
            {
                CustomerCode = dialogVm.CustomerCode,
                FullName     = dialogVm.FullName,
                Phone        = dialogVm.Phone,
                Email        = dialogVm.Email,
                GstNumber    = dialogVm.GstNumber,
                Address      = dialogVm.Address,
                City         = dialogVm.City,
                State        = dialogVm.State,
                CreditLimit  = dialogVm.CreditLimit,
                Status       = dialogVm.Status
            };
            var (_, msg, _) = await _customerService.CreateAsync(dto);
            ShowToast(msg);
        }
        else
        {
            var dto = new UpdateCustomerDto
            {
                Id           = existing.Id,
                CustomerCode = dialogVm.CustomerCode,
                FullName     = dialogVm.FullName,
                Phone        = dialogVm.Phone,
                Email        = dialogVm.Email,
                GstNumber    = dialogVm.GstNumber,
                Address      = dialogVm.Address,
                City         = dialogVm.City,
                State        = dialogVm.State,
                CreditLimit  = dialogVm.CreditLimit,
                Status       = dialogVm.Status
            };
            var (_, msg) = await _customerService.UpdateAsync(dto);
            ShowToast(msg);
        }

        await LoadAsync();
    }

    private async Task DeactivateAsync(CustomerDto? customer)
    {
        if (customer is null) return;

        var result = MessageBox.Show(
            $"Deactivate customer '{customer.FullName}'?\nTheir status will be set to Inactive.",
            "Confirm Deactivate", MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes) return;

        var (ok, msg) = await _customerService.DeactivateAsync(customer.Id);
        ShowToast(msg);
        if (ok) await LoadAsync();
    }

    private async Task ExportCsvAsync()
    {
        try
        {
            var csv  = await _customerService.ExportToCsvAsync();
            var path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                $"Customers_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            await File.WriteAllTextAsync(path, csv);
            ShowToast($"Exported to {path}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CSV export failed");
            ShowToast("Export failed.");
        }
    }

    private async void ShowToast(string message)
    {
        ToastMessage = message;
        ToastVisible = true;
        await Task.Delay(3500);
        ToastVisible = false;
    }
}
