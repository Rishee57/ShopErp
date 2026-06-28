namespace ShopERP.Domain.Entities;

public sealed class Invoice
{
    public int Id { get; set; }
    public string InvoiceNo { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public string CustomerName { get; set; } = "Walk-in Customer";
    public string Status { get; set; } = Enums.InvoiceStatus.Draft;
    public decimal SubTotal { get; set; }
    public decimal GstTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public string? Notes { get; set; }

    // Added IssuedAt so Date can reference instance data (resolves CS0103 and CA1822).
    public DateTime IssuedAt { get; set; }

    public string Customer => CustomerName;
    public DateTime Date => IssuedAt;
    public decimal Amount => GrandTotal;

    public List<InvoiceLine> Lines { get; set; } = new List<InvoiceLine>();
}
