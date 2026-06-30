namespace ShopERP.Application.DTOs;

public sealed class CreateProductDto
{
    public string  Sku          { get; set; } = string.Empty;
    public string  Name         { get; set; } = string.Empty;
    public string? Category     { get; set; }
    public decimal UnitPrice    { get; set; }
    public decimal GstPercent   { get; set; }
    public int     CurrentStock { get; set; }
    public int     ReorderLevel { get; set; } = 5;
}

public sealed class UpdateProductDto
{
    public int     Id           { get; set; }
    public string  Sku          { get; set; } = string.Empty;
    public string  Name         { get; set; } = string.Empty;
    public string? Category     { get; set; }
    public decimal UnitPrice    { get; set; }
    public decimal GstPercent   { get; set; }
    public int     ReorderLevel { get; set; } = 5;
}
