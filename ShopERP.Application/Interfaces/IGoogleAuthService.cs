using ShopERP.Application.DTOs.Auth;
using ShopERP.Application.DTOs.Users;
using ShopERP.Shared.Patterns;

namespace ShopERP.Application.Interfaces;

/// <summary>
/// Handles Google OAuth 2.0 authentication and account linking.
/// </summary>
public interface IGoogleAuthService
{
    /// <summary>Signs in via Google OAuth and returns the authenticated ShopERP user.</summary>
    Task<Result<UserDto>> SignInWithGoogleAsync(CancellationToken ct = default);

    /// <summary>Disconnects the Google account for the given user.</summary>
    Task<Result> DisconnectGoogleAccountAsync(int userId, CancellationToken ct = default);

    /// <summary>Gets a valid access token for the given user (refreshes if needed).</summary>
    Task<Result<string>> GetAccessTokenAsync(int userId, CancellationToken ct = default);

    /// <summary>Checks whether the user has a connected Google account.</summary>
    Task<bool> IsGoogleAccountConnectedAsync(int userId, CancellationToken ct = default);

    /// <summary>Gets the Google profile info for the connected account.</summary>
    Task<Result<GoogleUserInfoDto>> GetConnectedAccountInfoAsync(int userId, CancellationToken ct = default);
}
