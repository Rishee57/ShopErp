using System.Collections.ObjectModel;
using System.Windows.Input;
using ShopERP.Domain.Entities;
using ShopERP.Shared.Mvvm;

namespace ShopERP.ViewModels;

public sealed class BillingViewModel : BaseViewModel
{
    private string _selectedCustomer = "Walk-in Customer";
    private string _productSearch    = string.Empty;
    private string _barcode          = string.Empty;
    private readonly List<InvoiceLine> _catalog;

    public BillingViewModel()
    {
        Customers = new ObservableCollection<string>
        {
            "Walk-in Customer", "Apex Retail", "মা স্টোর", "SK Distributors"
        };

        _catalog =
        [
            new InvoiceLine { Sku = "PRD-101", Name = "Wireless Mouse",       Qty = 1, UnitPrice = 699m,  GstPercent = 18 },
            new InvoiceLine { Sku = "PRD-212", Name = "Thermal Printer Roll", Qty = 1, UnitPrice = 120m,  GstPercent = 12 },
            new InvoiceLine { Sku = "PRD-333", Name = "বাংলা খাতা A4",        Qty = 1, UnitPrice = 95m,   GstPercent = 5 },
            new InvoiceLine { Sku = "PRD-411", Name = "চা পাতা 250g",         Qty = 1, UnitPrice = 185m,  GstPercent = 5 },
        ];

        InvoiceItems = new ObservableCollection<InvoiceLine>
        {
            new() { Sku = "PRD-101", Name = "Wireless Mouse",  Qty = 2, UnitPrice = 699m,  GstPercent = 18 },
            new() { Sku = "PRD-333", Name = "বাংলা খাতা A4",  Qty = 3, UnitPrice = 95m,   GstPercent = 5 },
        };
        InvoiceItems.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(SubTotal));
            OnPropertyChanged(nameof(GstTotal));
            OnPropertyChanged(nameof(GrandTotal));
        };

        SaveCommand  = new RelayCommand(_ => { });
        PrintCommand = new RelayCommand(_ => { });
        ClearCommand = new RelayCommand(_ =>
        {
            InvoiceItems.Clear();
            OnPropertyChanged(nameof(SubTotal));
            OnPropertyChanged(nameof(GstTotal));
            OnPropertyChanged(nameof(GrandTotal));
        });
    }

    public ObservableCollection<string> Customers      { get; }
    public ObservableCollection<InvoiceLine> InvoiceItems { get; }
    public ICommand SaveCommand  { get; }
    public ICommand PrintCommand { get; }
    public ICommand ClearCommand { get; }

    public string SelectedCustomer
    {
        get => _selectedCustomer;
        set => SetProperty(ref _selectedCustomer, value);
    }

    public string ProductSearch
    {
        get => _productSearch;
        set
        {
            if (!SetProperty(ref _productSearch, value)) return;
            ApplySearchFilter();
        }
    }

    public string Barcode
    {
        get => _barcode;
        set => SetProperty(ref _barcode, value);
    }

    public decimal SubTotal   => InvoiceItems.Sum(x => x.Qty * x.UnitPrice);
    public decimal GstTotal   => InvoiceItems.Sum(x => x.Qty * x.UnitPrice * (x.GstPercent / 100m));
    public decimal GrandTotal => SubTotal + GstTotal;

    private void ApplySearchFilter()
    {
        if (string.IsNullOrWhiteSpace(ProductSearch)) return;

        var compare = System.Globalization.CultureInfo.CurrentCulture.CompareInfo;
        var matches = _catalog.Where(item =>
            compare.IndexOf(item.Name, ProductSearch,
                System.Globalization.CompareOptions.IgnoreCase |
                System.Globalization.CompareOptions.IgnoreNonSpace) >= 0
            || compare.IndexOf(item.Sku, ProductSearch,
                System.Globalization.CompareOptions.IgnoreCase |
                System.Globalization.CompareOptions.IgnoreNonSpace) >= 0)
            .ToList();

        if (matches.Count == 0) return;

        InvoiceItems.Clear();
        foreach (var match in matches)
        {
            InvoiceItems.Add(new InvoiceLine
            {
                Sku = match.Sku, Name = match.Name,
                Qty = 1, UnitPrice = match.UnitPrice, GstPercent = match.GstPercent
            });
        }
    }
}
