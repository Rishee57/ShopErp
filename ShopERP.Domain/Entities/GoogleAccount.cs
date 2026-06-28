namespace ShopERP.Domain.Entities;

/// <summary>
/// Stores the linked Google account information for a ShopERP user.
/// Used for Google Sign-In and Google Drive backup operations.
/// </summary>
public sealed class GoogleAccount
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string GoogleUserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? ProfilePictureUrl { get; set; }
    public string RefreshToken { get; set; } = string.Empty;   // Encrypted via DPAPI
    public DateTime ConnectedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastUsedAt { get; set; }
    public bool IsActive { get; set; } = true;
}
