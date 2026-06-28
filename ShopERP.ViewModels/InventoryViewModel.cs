using System.Collections.ObjectModel;
using System.Windows.Input;
using ShopERP.Domain.Entities;
using ShopERP.Shared.Mvvm;

namespace ShopERP.ViewModels;

public sealed class InventoryViewModel : BaseViewModel
{
    public InventoryViewModel()
    {
        Items = new ObservableCollection<Product>
        {
            new() { Sku = "PRD-101", Name = "Wireless Mouse",        Category = "Peripherals",  CurrentStock = 35, ReorderLevel = 20 },
            new() { Sku = "PRD-202", Name = "Mechanical Keyboard",   Category = "Peripherals",  CurrentStock = 11, ReorderLevel = 15 },
            new() { Sku = "PRD-333", Name = "Barcode Scanner",       Category = "POS",          CurrentStock = 9,  ReorderLevel = 10 },
            new() { Sku = "PRD-402", Name = "Printer Ink Cartridge", Category = "Consumables",  CurrentStock = 52, ReorderLevel = 20 },
        };

        AddStockCommand     = new RelayCommand(_ => { });
        PurchaseEntryCommand = new RelayCommand(_ => { });
    }

    public ObservableCollection<Product> Items { get; }
    public ICommand AddStockCommand      { get; }
    public ICommand PurchaseEntryCommand { get; }
}
