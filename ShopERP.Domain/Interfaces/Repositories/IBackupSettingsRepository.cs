using ShopERP.Domain.Entities;

namespace ShopERP.Domain.Interfaces.Repositories;

/// <summary>
/// Per-user backup settings persistence.
/// </summary>
public interface IBackupSettingsRepository
{
    Task<BackupSettings?> GetByUserIdAsync(int userId, CancellationToken ct = default);
    Task<int> CreateOrUpdateAsync(BackupSettings settings, CancellationToken ct = default);
}
