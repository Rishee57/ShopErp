using System;
using System.Windows.Input;
using ShopERP.Application.DTOs;
using ShopERP.Shared.Mvvm;

namespace ShopERP.ViewModels;

public sealed class ProductDialogViewModel : BaseViewModel
{
    public event Action<bool>? RequestClose;

    public bool IsEditMode { get; }
    public bool Confirmed  { get; private set; }

    public ProductDialogViewModel(ProductDto? existing = null)
    {
        IsEditMode = existing is not null;

        if (existing is not null)
        {
            Sku          = existing.Sku;
            ProductName  = existing.Name;
            Category     = existing.Category ?? string.Empty;
            UnitPrice    = existing.UnitPrice;
            GstPercent   = existing.GstPercent;
            CurrentStock = existing.CurrentStock;
            ReorderLevel = existing.ReorderLevel;
        }

        SaveCommand   = new RelayCommand(_ => Save());
        CancelCommand = new RelayCommand(_ => RequestClose?.Invoke(false));
    }

    // ── Form fields ───────────────────────────────────────────────────────────

    private string _sku = string.Empty;
    public string Sku
    {
        get => _sku;
        set { if (SetProperty(ref _sku, value)) ClearError(nameof(Sku)); }
    }

    private string _productName = string.Empty;
    public string ProductName
    {
        get => _productName;
        set { if (SetProperty(ref _productName, value)) ClearError(nameof(ProductName)); }
    }

    private string _category = string.Empty;
    public string Category
    {
        get => _category;
        set => SetProperty(ref _category, value);
    }

    private decimal _unitPrice;
    public decimal UnitPrice
    {
        get => _unitPrice;
        set => SetProperty(ref _unitPrice, value);
    }

    private decimal _gstPercent;
    public decimal GstPercent
    {
        get => _gstPercent;
        set => SetProperty(ref _gstPercent, value);
    }

    private int _currentStock;
    public int CurrentStock
    {
        get => _currentStock;
        set => SetProperty(ref _currentStock, value);
    }

    private int _reorderLevel = 5;
    public int ReorderLevel
    {
        get => _reorderLevel;
        set => SetProperty(ref _reorderLevel, value);
    }

    // Validation error
    private string _validationError = string.Empty;
    public string ValidationError
    {
        get => _validationError;
        set => SetProperty(ref _validationError, value);
    }

    public bool HasError => !string.IsNullOrEmpty(ValidationError);

    // ── Commands ──────────────────────────────────────────────────────────────

    public ICommand SaveCommand   { get; }
    public ICommand CancelCommand { get; }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(Sku))
        {
            ValidationError = "SKU is required.";
            return;
        }
        if (string.IsNullOrWhiteSpace(ProductName))
        {
            ValidationError = "Product Name is required.";
            return;
        }
        if (UnitPrice < 0)
        {
            ValidationError = "Unit Price cannot be negative.";
            return;
        }
        if (GstPercent < 0 || GstPercent > 100)
        {
            ValidationError = "GST Percent must be between 0 and 100.";
            return;
        }
        if (!IsEditMode && CurrentStock < 0)
        {
            ValidationError = "Current Stock cannot be negative.";
            return;
        }
        if (ReorderLevel < 0)
        {
            ValidationError = "Reorder Level cannot be negative.";
            return;
        }

        ValidationError = string.Empty;
        Confirmed = true;
        RequestClose?.Invoke(true);
    }

    private void ClearError(string _) => ValidationError = string.Empty;
}
