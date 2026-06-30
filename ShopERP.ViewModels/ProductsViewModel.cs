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

public sealed class ProductsViewModel : BaseViewModel
{
    private readonly IProductService              _productService;
    private readonly ILogger<ProductsViewModel>   _logger;

    /// <summary>
    /// Injected by the UI layer (ProductsPage code-behind) to open the Add/Edit dialog.
    /// This keeps ViewModels free of UI assembly references.
    /// </summary>
    public Func<ProductDialogViewModel, Task>? ShowDialogAsync { get; set; }

    private CancellationTokenSource _searchCts = new();

    public ProductsViewModel(IProductService productService, ILogger<ProductsViewModel> logger)
    {
        _productService = productService;
        _logger         = logger;

        Products = new ObservableCollection<ProductDto>();

        AddCommand        = new RelayCommand(_ => OpenDialog(null));
        EditCommand       = new RelayCommand(p => OpenDialog(p as ProductDto), p => p is ProductDto);
        DeactivateCommand = new RelayCommand(async p => await DeactivateAsync(p as ProductDto), p => p is ProductDto);
        RefreshCommand    = new RelayCommand(async _ => await LoadAsync());
        NextPageCommand   = new RelayCommand(async _ => await GoPageAsync(CurrentPage + 1), _ => CurrentPage < TotalPages);
        PrevPageCommand   = new RelayCommand(async _ => await GoPageAsync(CurrentPage - 1), _ => CurrentPage > 1);
        ExportCsvCommand  = new RelayCommand(async _ => await ExportCsvAsync());

        _ = LoadAsync();
    }

    // ── Collections & state ───────────────────────────────────────────────────

    public ObservableCollection<ProductDto> Products { get; }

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

    private int _totalProducts;
    public int TotalProducts
    {
        get => _totalProducts;
        set => SetProperty(ref _totalProducts, value);
    }

    private int _activeProducts;
    public int ActiveProducts
    {
        get => _activeProducts;
        set => SetProperty(ref _activeProducts, value);
    }

    private int _lowStockCount;
    public int LowStockCount
    {
        get => _lowStockCount;
        set => SetProperty(ref _lowStockCount, value);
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
            var stats = await _productService.GetStatsAsync(ct);
            TotalProducts  = stats.TotalProducts;
            ActiveProducts = stats.ActiveProducts;
            LowStockCount  = stats.LowStockCount;
            NewThisMonth   = stats.NewThisMonth;

            // Paged data
            var (items, total) = await _productService.GetPagedAsync(_searchText, CurrentPage, PageSize, ct);
            TotalCount = total;
            TotalPages = Math.Max(1, (int)Math.Ceiling((double)total / PageSize));

            WpfApp.Current.Dispatcher.Invoke(() =>
            {
                Products.Clear();
                foreach (var p in items) Products.Add(p);
            });

            IsEmpty = Products.Count == 0;
        }
        catch (OperationCanceledException) { /* search debounce */ }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading products");
            ShowToast("Failed to load products.");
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

    private async void OpenDialog(ProductDto? existing)
    {
        var dialogVm = new ProductDialogViewModel(existing);

        if (ShowDialogAsync is not null)
        {
            await ShowDialogAsync(dialogVm);
        }

        if (!dialogVm.Confirmed) return;

        if (existing is null)
        {
            var dto = new CreateProductDto
            {
                Sku          = dialogVm.Sku,
                Name         = dialogVm.ProductName,
                Category     = string.IsNullOrWhiteSpace(dialogVm.Category) ? null : dialogVm.Category,
                UnitPrice    = dialogVm.UnitPrice,
                GstPercent   = dialogVm.GstPercent,
                CurrentStock = dialogVm.CurrentStock,
                ReorderLevel = dialogVm.ReorderLevel
            };
            var (_, msg, _) = await _productService.CreateAsync(dto);
            ShowToast(msg);
        }
        else
        {
            var dto = new UpdateProductDto
            {
                Id           = existing.Id,
                Sku          = dialogVm.Sku,
                Name         = dialogVm.ProductName,
                Category     = string.IsNullOrWhiteSpace(dialogVm.Category) ? null : dialogVm.Category,
                UnitPrice    = dialogVm.UnitPrice,
                GstPercent   = dialogVm.GstPercent,
                ReorderLevel = dialogVm.ReorderLevel
            };
            var (_, msg) = await _productService.UpdateAsync(dto);
            ShowToast(msg);
        }

        await LoadAsync();
    }

    private async Task DeactivateAsync(ProductDto? product)
    {
        if (product is null) return;

        var result = MessageBox.Show(
            $"Deactivate product '{product.Name}' (SKU: {product.Sku})?\nIt will be hidden from active lists.",
            "Confirm Deactivate", MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes) return;

        var (ok, msg) = await _productService.DeactivateAsync(product.Id);
        ShowToast(msg);
        if (ok) await LoadAsync();
    }

    private async Task ExportCsvAsync()
    {
        try
        {
            var csv  = await _productService.ExportToCsvAsync();
            var path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                $"Products_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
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
