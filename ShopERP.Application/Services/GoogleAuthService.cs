using System.Net;
using System.Net.Http;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ShopERP.Application.DTOs.Auth;
using ShopERP.Application.DTOs.Users;
using ShopERP.Application.Interfaces;
using ShopERP.Domain.Entities;
using ShopERP.Domain.Enums;
using ShopERP.Domain.Interfaces.Repositories;
using ShopERP.Shared.Constants;
using ShopERP.Shared.Patterns;

namespace ShopERP.Application.Services;

/// <summary>
/// Implements Google OAuth 2.0 Authorization Code Flow for desktop applications.
/// Opens system browser → listens on localhost for callback → exchanges code for tokens.
/// Auto-creates ShopERP users for new Google accounts.
/// </summary>
public sealed class GoogleAuthService : IGoogleAuthService
{
    private readonly IUserRepository _userRepo;
    private readonly IGoogleAccountRepository _googleRepo;
    private readonly ILogger<GoogleAuthService> _logger;
    private static readonly HttpClient HttpClient = new();

    public GoogleAuthService(
        IUserRepository userRepo,
        IGoogleAccountRepository googleRepo,
        ILogger<GoogleAuthService> logger)
    {
        _userRepo = userRepo;
        _googleRepo = googleRepo;
        _logger = logger;
    }

    public async Task<Result<UserDto>> SignInWithGoogleAsync(CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation("Starting Google OAuth sign-in flow...");

            // 1. Start local HTTP listener for OAuth redirect
            var redirectUri = AppConstants.Google.RedirectUri;
            using var listener = new HttpListener();
            listener.Prefixes.Add(redirectUri);
            listener.Start();

            // 2. Build authorization URL and open browser
            var state = Guid.NewGuid().ToString("N");
            var authUrl = BuildAuthorizationUrl(redirectUri, state);

            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = authUrl,
                UseShellExecute = true
            });

            _logger.LogInformation("Browser opened for Google consent. Waiting for callback...");

            // 3. Wait for the redirect callback
            var context = await listener.GetContextAsync().WaitAsync(TimeSpan.FromMinutes(3), ct);
            var code = context.Request.QueryString["code"];
            var returnedState = context.Request.QueryString["state"];

            // Send success response to browser
            var responseHtml = """
                <html><body style="font-family:Segoe UI,sans-serif;text-align:center;padding-top:80px;">
                <h2 style="color:#4CAF50;">✅ Authentication Successful</h2>
                <p>You can close this window and return to ShopERP.</p>
                </body></html>
                """;
            var buffer = System.Text.Encoding.UTF8.GetBytes(responseHtml);
            context.Response.ContentType = "text/html";
            context.Response.ContentLength64 = buffer.Length;
            await context.Response.OutputStream.WriteAsync(buffer, ct);
            context.Response.Close();
            listener.Stop();

            if (string.IsNullOrEmpty(code) || returnedState != state)
                return Result<UserDto>.Failure("Google authentication was cancelled or failed.");

            // 4. Exchange authorization code for tokens
            var tokenResult = await ExchangeCodeForTokensAsync(code, redirectUri, ct);
            if (tokenResult is null)
                return Result<UserDto>.Failure("Failed to exchange authorization code for tokens.");

            // 5. Get user info from Google
            var googleUser = await GetGoogleUserInfoAsync(tokenResult.AccessToken, ct);
            if (googleUser is null)
                return Result<UserDto>.Failure("Failed to retrieve Google user profile.");

            _logger.LogInformation("Google user retrieved: {Email} ({GoogleId})", googleUser.Email, googleUser.GoogleUserId);

            // 6. Find or create ShopERP user
            var user = await _userRepo.GetByGoogleUserIdAsync(googleUser.GoogleUserId, ct)
                    ?? await _userRepo.GetByEmailAsync(googleUser.Email, ct);

            if (user is null)
            {
                // Auto-create new user from Google profile
                user = new User
                {
                    Username          = googleUser.Email.Split('@')[0],
                    FullName          = googleUser.FullName,
                    Email             = googleUser.Email,
                    PasswordHash      = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString()),
                    Role              = UserRole.Staff,
                    IsActive          = true,
                    GoogleUserId      = googleUser.GoogleUserId,
                    GoogleEmail       = googleUser.Email,
                    ProfilePictureUrl = googleUser.ProfilePictureUrl,
                };

                // Handle duplicate username
                if (await _userRepo.UsernameExistsAsync(user.Username, ct))
                    user.Username = $"{user.Username}_{DateTime.UtcNow:yyyyMMddHHmmss}";

                user.Id = await _userRepo.CreateAsync(user, ct);
                _logger.LogInformation("Created new ShopERP user from Google: {Username} (ID={Id})", user.Username, user.Id);
            }
            else
            {
                // Update Google fields on existing user
                user.GoogleUserId = googleUser.GoogleUserId;
                user.GoogleEmail = googleUser.Email;
                user.ProfilePictureUrl = googleUser.ProfilePictureUrl;
                await _userRepo.UpdateAsync(user, ct);
            }

            await _userRepo.UpdateLastLoginAsync(user.Id, ct);

            // 7. Save/update Google account link with encrypted refresh token
            var encryptedRefresh = ProtectToken(tokenResult.RefreshToken ?? "");
            var existingAccount = await _googleRepo.GetByUserIdAsync(user.Id, ct);
            if (existingAccount is null)
            {
                await _googleRepo.CreateAsync(new GoogleAccount
                {
                    UserId            = user.Id,
                    GoogleUserId      = googleUser.GoogleUserId,
                    Email             = googleUser.Email,
                    FullName          = googleUser.FullName,
                    ProfilePictureUrl = googleUser.ProfilePictureUrl,
                    RefreshToken      = encryptedRefresh,
                }, ct);
            }
            else
            {
                await _googleRepo.UpdateRefreshTokenAsync(existingAccount.Id, encryptedRefresh, ct);
                await _googleRepo.UpdateLastUsedAsync(existingAccount.Id, ct);
            }

            return Result<UserDto>.Success(MapToDto(user));
        }
        catch (OperationCanceledException)
        {
            return Result<UserDto>.Failure("Google sign-in was cancelled.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Google OAuth sign-in failed.");
            return Result<UserDto>.Failure($"Google sign-in failed: {ex.Message}");
        }
    }

    public async Task<Result> DisconnectGoogleAccountAsync(int userId, CancellationToken ct = default)
    {
        try
        {
            var disconnected = await _googleRepo.DisconnectAsync(userId, ct);
            return disconnected ? Result.Success() : Result.Failure("No Google account found to disconnect.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to disconnect Google account for user {UserId}.", userId);
            return Result.Failure("Failed to disconnect Google account.");
        }
    }

    public async Task<Result<string>> GetAccessTokenAsync(int userId, CancellationToken ct = default)
    {
        try
        {
            var account = await _googleRepo.GetByUserIdAsync(userId, ct);
            if (account is null)
                return Result<string>.Failure("No Google account connected.");

            var refreshToken = UnprotectToken(account.RefreshToken);
            if (string.IsNullOrEmpty(refreshToken))
                return Result<string>.Failure("Invalid refresh token. Please reconnect Google account.");

            var tokenResult = await RefreshAccessTokenAsync(refreshToken, ct);
            if (tokenResult is null)
                return Result<string>.Failure("Failed to refresh Google access token.");

            await _googleRepo.UpdateLastUsedAsync(account.Id, ct);
            return Result<string>.Success(tokenResult.AccessToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get access token for user {UserId}.", userId);
            return Result<string>.Failure("Failed to get Google access token.");
        }
    }

    public async Task<bool> IsGoogleAccountConnectedAsync(int userId, CancellationToken ct = default)
    {
        var account = await _googleRepo.GetByUserIdAsync(userId, ct);
        return account is not null;
    }

    public async Task<Result<GoogleUserInfoDto>> GetConnectedAccountInfoAsync(int userId, CancellationToken ct = default)
    {
        var account = await _googleRepo.GetByUserIdAsync(userId, ct);
        if (account is null)
            return Result<GoogleUserInfoDto>.Failure("No Google account connected.");

        return Result<GoogleUserInfoDto>.Success(new GoogleUserInfoDto
        {
            GoogleUserId      = account.GoogleUserId,
            FullName          = account.FullName,
            Email             = account.Email,
            ProfilePictureUrl = account.ProfilePictureUrl,
        });
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static string BuildAuthorizationUrl(string redirectUri, string state)
    {
        var scopes = Uri.EscapeDataString(
            "openid email profile https://www.googleapis.com/auth/drive.file");

        return $"https://accounts.google.com/o/oauth2/v2/auth" +
               $"?client_id={Uri.EscapeDataString(AppConstants.Google.ClientId)}" +
               $"&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
               $"&response_type=code" +
               $"&scope={scopes}" +
               $"&state={state}" +
               $"&access_type=offline" +
               $"&prompt=consent";
    }

    private sealed record TokenResponse(string AccessToken, string? RefreshToken, int ExpiresIn);

    private static async Task<TokenResponse?> ExchangeCodeForTokensAsync(
        string code, string redirectUri, CancellationToken ct)
    {
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["code"] = code,
            ["client_id"] = AppConstants.Google.ClientId,
            ["client_secret"] = AppConstants.Google.ClientSecret,
            ["redirect_uri"] = redirectUri,
            ["grant_type"] = "authorization_code",
        });

        var response = await HttpClient.PostAsync("https://oauth2.googleapis.com/token", content, ct);
        if (!response.IsSuccessStatusCode) return null;

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        return new TokenResponse(
            root.GetProperty("access_token").GetString()!,
            root.TryGetProperty("refresh_token", out var rt) ? rt.GetString() : null,
            root.GetProperty("expires_in").GetInt32()
        );
    }

    private static async Task<TokenResponse?> RefreshAccessTokenAsync(string refreshToken, CancellationToken ct)
    {
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["refresh_token"] = refreshToken,
            ["client_id"] = AppConstants.Google.ClientId,
            ["client_secret"] = AppConstants.Google.ClientSecret,
            ["grant_type"] = "refresh_token",
        });

        var response = await HttpClient.PostAsync("https://oauth2.googleapis.com/token", content, ct);
        if (!response.IsSuccessStatusCode) return null;

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        return new TokenResponse(
            root.GetProperty("access_token").GetString()!,
            null,
            root.GetProperty("expires_in").GetInt32()
        );
    }

    private static async Task<GoogleUserInfoDto?> GetGoogleUserInfoAsync(string accessToken, CancellationToken ct)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "https://www.googleapis.com/oauth2/v2/userinfo");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

        var response = await HttpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) return null;

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        return new GoogleUserInfoDto
        {
            GoogleUserId      = root.GetProperty("id").GetString()!,
            FullName          = root.TryGetProperty("name", out var n) ? n.GetString()! : "",
            Email             = root.GetProperty("email").GetString()!,
            ProfilePictureUrl = root.TryGetProperty("picture", out var p) ? p.GetString() : null,
        };
    }

    /// <summary>Encrypts a token using Windows DPAPI (CurrentUser scope).</summary>
    private static string ProtectToken(string token)
    {
        if (string.IsNullOrEmpty(token)) return string.Empty;
        var bytes = System.Text.Encoding.UTF8.GetBytes(token);
        var encrypted = System.Security.Cryptography.ProtectedData.Protect(
            bytes, null, System.Security.Cryptography.DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(encrypted);
    }

    /// <summary>Decrypts a DPAPI-protected token.</summary>
    private static string UnprotectToken(string protectedToken)
    {
        if (string.IsNullOrEmpty(protectedToken)) return string.Empty;
        try
        {
            var encrypted = Convert.FromBase64String(protectedToken);
            var decrypted = System.Security.Cryptography.ProtectedData.Unprotect(
                encrypted, null, System.Security.Cryptography.DataProtectionScope.CurrentUser);
            return System.Text.Encoding.UTF8.GetString(decrypted);
        }
        catch
        {
            return string.Empty;
        }
    }

    private static UserDto MapToDto(User u) => new()
    {
        Id       = u.Id,
        Username = u.Username,
        FullName = u.FullName,
        Email    = u.Email,
        Phone    = u.Phone,
        Role     = u.Role,
        IsActive = u.IsActive,
    };
}
