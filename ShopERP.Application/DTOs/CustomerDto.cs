namespace ShopERP.Application.DTOs;

/// <summary>Read-only projection of a Customer for the UI layer.</summary>
public sealed class CustomerDto
{
    public int     Id             { get; init; }
    public string  CustomerCode   { get; init; } = string.Empty;
    public string  FullName       { get; init; } = string.Empty;
    public string? Phone          { get; init; }
    public string? Email          { get; init; }
    public string? GstNumber      { get; init; }
    public string? Address        { get; init; }
    public string? City           { get; init; }
    public string? State          { get; init; }
    public decimal CreditLimit    { get; init; }
    public decimal CurrentBalance { get; init; }
    public string  Status         { get; init; } = "Active";
    public DateTime CreatedAt     { get; init; }

    /// <summary>Computed initials for avatar display (e.g. "PR" from "Priya Raut").</summary>
    public string Initials
    {
        get
        {
            var parts = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length >= 2
                ? $"{parts[0][0]}{parts[^1][0]}".ToUpper()
                : FullName.Length > 0 ? FullName[0].ToString().ToUpper() : "?";
        }
    }

    public bool IsActive => Status == "Active";
}
