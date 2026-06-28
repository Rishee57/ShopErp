using ShopERP.Application.DTOs.Backup;
using ShopERP.Shared.Patterns;

namespace ShopERP.Application.Interfaces;

/// <summary>
/// Handles restoring a backup from Google Drive — download, decrypt, and replace local database.
/// </summary>
public interface IRestoreService
{
    /// <summary>Restores the database from a specific Google Drive backup.</summary>
    Task<Result> RestoreFromBackupAsync(string driveFileId, int userId,
        IProgress<double>? progress = null, CancellationToken ct = default);

    /// <summary>Lists all available backups that can be restored.</summary>
    Task<Result<IReadOnlyList<BackupFileInfoDto>>> GetAvailableBackupsAsync(int userId, CancellationToken ct = default);
}
