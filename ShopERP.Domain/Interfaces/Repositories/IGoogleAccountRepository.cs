using ShopERP.Domain.Entities;

namespace ShopERP.Domain.Interfaces.Repositories;

/// <summary>
/// Manages linked Google account records.
/// </summary>
public interface IGoogleAccountRepository
{
    Task<GoogleAccount?> GetByUserIdAsync(int userId, CancellationToken ct = default);
    Task<GoogleAccount?> GetByGoogleUserIdAsync(string googleUserId, CancellationToken ct = default);
    Task<int> CreateAsync(GoogleAccount account, CancellationToken ct = default);
    Task<bool> UpdateRefreshTokenAsync(int id, string encryptedToken, CancellationToken ct = default);
    Task<bool> UpdateLastUsedAsync(int id, CancellationToken ct = default);
    Task<bool> DisconnectAsync(int userId, CancellationToken ct = default);
}
