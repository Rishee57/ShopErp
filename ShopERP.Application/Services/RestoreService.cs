using System.IO;
using Microsoft.Extensions.Logging;
using ShopERP.Application.DTOs.Backup;
using ShopERP.Application.Interfaces;
using ShopERP.Shared.Patterns;

namespace ShopERP.Application.Services;

/// <summary>
/// Handles restoring a backup from Google Drive — download, decrypt, validate, and replace local database.
/// </summary>
public sealed class RestoreService : IRestoreService
{
    private readonly IGoogleDriveBackupService _driveService;
    private readonly ILogger<RestoreService> _logger;

    public RestoreService(IGoogleDriveBackupService driveService, ILogger<RestoreService> logger)
    {
        _driveService = driveService;
        _logger = logger;
    }

    public async Task<Result> RestoreFromBackupAsync(string driveFileId, int userId,
        IProgress<double>? progress = null, CancellationToken ct = default)
    {
        var restoreDir = Path.Combine(AppContext.BaseDirectory, "Restore");
        Directory.CreateDirectory(restoreDir);

        var encryptedPath = Path.Combine(restoreDir, $"restore_{DateTime.UtcNow:yyyyMMddHHmmss}.enc");
        var decryptedPath = Path.Combine(restoreDir, $"restore_{DateTime.UtcNow:yyyyMMddHHmmss}.db");

        try
        {
            _logger.LogInformation("Starting restore from Drive file {FileId}...", driveFileId);

            // 1. Download from Google Drive
            var downloadProgress = new Progress<double>(p => progress?.Report(p * 0.4));
            var downloadResult = await _driveService.DownloadBackupAsync(
                driveFileId, encryptedPath, userId, downloadProgress, ct);

            if (downloadResult.IsFailure) return downloadResult;
            progress?.Report(40);

            // 2. Decrypt the backup
            await BackupService.DecryptFileAsync(encryptedPath, decryptedPath, ct);
            progress?.Report(60);

            // 3. Validate SQLite file integrity
            if (!await ValidateSqliteFileAsync(decryptedPath, ct))
                return Result.Failure("The backup file is corrupted or invalid.");
            progress?.Report(70);

            // 4. Replace the current database
            var dbPath = Path.Combine(AppContext.BaseDirectory, "ShopERP.db");
            var backupOfCurrent = dbPath + ".pre-restore";

            // Keep a safety copy of the current DB
            if (File.Exists(dbPath))
                File.Copy(dbPath, backupOfCurrent, overwrite: true);

            File.Copy(decryptedPath, dbPath, overwrite: true);
            progress?.Report(100);

            _logger.LogInformation("Database restored successfully from Google Drive backup.");
            return Result.Success();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Restore failed from Drive file {FileId}.", driveFileId);
            return Result.Failure($"Restore failed: {ex.Message}");
        }
        finally
        {
            if (File.Exists(encryptedPath)) File.Delete(encryptedPath);
            if (File.Exists(decryptedPath)) File.Delete(decryptedPath);
        }
    }

    public async Task<Result<IReadOnlyList<BackupFileInfoDto>>> GetAvailableBackupsAsync(
        int userId, CancellationToken ct = default)
    {
        return await _driveService.ListBackupsAsync(userId, ct);
    }

    private static async Task<bool> ValidateSqliteFileAsync(string path, CancellationToken ct)
    {
        try
        {
            await using var stream = File.OpenRead(path);
            var header = new byte[16];
            var bytesRead = await stream.ReadAsync(header, ct);
            if (bytesRead < 16) return false;

            // SQLite files start with "SQLite format 3\0"
            var headerStr = System.Text.Encoding.ASCII.GetString(header, 0, 15);
            return headerStr == "SQLite format 3";
        }
        catch
        {
            return false;
        }
    }
}
