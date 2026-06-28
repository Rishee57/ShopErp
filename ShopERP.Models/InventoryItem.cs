namespace ShopERP.Models;

public sealed class InventoryItem
{
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int CurrentStock { get; set; }
    public int ReorderLevel { get; set; }
    public bool IsLowStock => CurrentStock <= ReorderLevel;
}
