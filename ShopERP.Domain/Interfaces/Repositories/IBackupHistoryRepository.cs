using ShopERP.Domain.Entities;

namespace ShopERP.Domain.Interfaces.Repositories;

/// <summary>
/// Manages backup history records for tracking each backup/restore operation.
/// </summary>
public interface IBackupHistoryRepository
{
    Task<IReadOnlyList<BackupHistory>> GetByUserIdAsync(int userId, CancellationToken ct = default);
    Task<BackupHistory?> GetLatestAsync(int userId, CancellationToken ct = default);
    Task<int> CreateAsync(BackupHistory history, CancellationToken ct = default);
    Task<bool> UpdateStatusAsync(int backupId, string status, long? size = null, string? driveFileId = null, CancellationToken ct = default);
}
