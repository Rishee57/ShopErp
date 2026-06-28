namespace ShopERP.Models;

public sealed class InvoiceItem
{
    public string ProductCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Qty { get; set; }
    public decimal Price { get; set; }
    public decimal GstPercent { get; set; }
    public decimal Total => Qty * Price * (1 + GstPercent / 100m);
}
