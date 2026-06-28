namespace ShopERP.Application.DTOs.Auth;

/// <summary>
/// Holds Google profile information retrieved during OAuth sign-in.
/// </summary>
public sealed class GoogleUserInfoDto
{
    public string GoogleUserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? ProfilePictureUrl { get; set; }
}
