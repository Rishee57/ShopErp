using ShopERP.Application.DTOs.Backup;
using ShopERP.Shared.Patterns;

namespace ShopERP.Application.Interfaces;

/// <summary>
/// Handles uploading, listing, and downloading backup files from Google Drive.
/// </summary>
public interface IGoogleDriveBackupService
{
    /// <summary>Uploads an encrypted backup file to the ShopERP_Backups folder in Google Drive.</summary>
    Task<Result<string>> UploadBackupAsync(string filePath, int userId,
        IProgress<double>? progress = null, CancellationToken ct = default);

    /// <summary>Lists all available backups from Google Drive.</summary>
    Task<Result<IReadOnlyList<BackupFileInfoDto>>> ListBackupsAsync(int userId, CancellationToken ct = default);

    /// <summary>Downloads a backup file from Google Drive to a local path.</summary>
    Task<Result> DownloadBackupAsync(string driveFileId, string destinationPath,
        int userId, IProgress<double>? progress = null, CancellationToken ct = default);

    /// <summary>Deletes old backups beyond the retention count.</summary>
    Task<Result> DeleteOldBackupsAsync(int userId, int keepCount, CancellationToken ct = default);
}
