namespace ShopERP.Application.DTOs;

/// <summary>Read-only projection of a Product for the UI layer.</summary>
public sealed class ProductDto
{
    public int      Id           { get; init; }
    public string   Sku          { get; init; } = string.Empty;
    public string   Name         { get; init; } = string.Empty;
    public string?  Category     { get; init; }
    public decimal  UnitPrice    { get; init; }
    public decimal  GstPercent   { get; init; }
    public int      CurrentStock { get; init; }
    public int      ReorderLevel { get; init; }
    public bool     IsActive     { get; init; }
    public DateTime CreatedAt    { get; init; }

    /// <summary>Whether current stock is at or below reorder level.</summary>
    public bool IsLowStock => CurrentStock <= ReorderLevel;

    /// <summary>Human-readable stock status for badge display.</summary>
    public string StockStatus => CurrentStock == 0 ? "Out of Stock"
                               : IsLowStock        ? "Low Stock"
                                                   : "In Stock";

    /// <summary>Computed initials for avatar display (e.g., "RI" from "Rice Basmati").</summary>
    public string Initials
    {
        get
        {
            var parts = Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length >= 2
                ? $"{parts[0][0]}{parts[^1][0]}".ToUpper()
                : Name.Length > 0 ? Name[0].ToString().ToUpper() : "?";
        }
    }
}
