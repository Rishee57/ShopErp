namespace ShopERP.Domain.Entities;

/// <summary>Full customer entity used across all layers.</summary>
public sealed class Customer
{
    public int     Id              { get; set; }
    public string  CustomerCode    { get; set; } = string.Empty;
    public string  FullName        { get; set; } = string.Empty;
    public string? Phone           { get; set; }
    public string? Email           { get; set; }
    public string? GstNumber       { get; set; }
    public string? Address         { get; set; }
    public string? City            { get; set; }
    public string? State           { get; set; }
    public decimal CreditLimit     { get; set; }
    public decimal CurrentBalance  { get; set; }
    public string  Status          { get; set; } = "Active";
    public DateTime CreatedAt      { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt     { get; set; }
}
