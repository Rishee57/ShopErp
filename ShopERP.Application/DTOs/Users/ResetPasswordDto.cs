namespace ShopERP.Application.DTOs.Users;

public sealed class ResetPasswordDto
{
    public string Username { get; set; } = string.Empty;
    public string SecurityAnswer { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
    public string ConfirmNewPassword { get; set; } = string.Empty;
}
