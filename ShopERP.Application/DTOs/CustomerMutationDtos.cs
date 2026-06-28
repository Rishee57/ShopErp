namespace ShopERP.Application.DTOs;

public sealed class CreateCustomerDto
{
    public string  CustomerCode   { get; set; } = string.Empty;
    public string  FullName       { get; set; } = string.Empty;
    public string? Phone          { get; set; }
    public string? Email          { get; set; }
    public string? GstNumber      { get; set; }
    public string? Address        { get; set; }
    public string? City           { get; set; }
    public string? State          { get; set; }
    public decimal CreditLimit    { get; set; }
    public string  Status         { get; set; } = "Active";
}

public sealed class UpdateCustomerDto
{
    public int     Id             { get; set; }
    public string  CustomerCode   { get; set; } = string.Empty;
    public string  FullName       { get; set; } = string.Empty;
    public string? Phone          { get; set; }
    public string? Email          { get; set; }
    public string? GstNumber      { get; set; }
    public string? Address        { get; set; }
    public string? City           { get; set; }
    public string? State          { get; set; }
    public decimal CreditLimit    { get; set; }
    public string  Status         { get; set; } = "Active";
}
