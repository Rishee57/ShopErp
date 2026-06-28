namespace ShopERP.Models;

public sealed class RecentInvoice
{
    public string InvoiceNo { get; set; } = string.Empty;
    public string Customer { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
}
