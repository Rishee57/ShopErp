namespace ShopERP.Domain.Entities;

public sealed class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = Enums.UserRole.Staff;
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // ── Google OAuth fields ───────────────────────────────────────────────
    public string? GoogleUserId { get; set; }
    public string? GoogleEmail { get; set; }
    public string? ProfilePictureUrl { get; set; }

    // ── Security Question (for offline password reset) ────────────────────
    public string? SecurityQuestion { get; set; }
    public string? SecurityAnswerHash { get; set; }
}
