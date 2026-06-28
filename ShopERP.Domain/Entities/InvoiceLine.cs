namespace ShopERP.Domain.Entities;

public sealed class InvoiceLine
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public int? ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Qty { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal GstPercent { get; set; }
    public decimal LineTotal => Qty * UnitPrice * (1 + GstPercent / 100m);
}
