using System.IO;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using ShopERP.Application.DTOs.Backup;
using ShopERP.Application.Interfaces;
using ShopERP.Domain.Entities;
using ShopERP.Domain.Enums;
using ShopERP.Domain.Interfaces.Repositories;
using ShopERP.Shared.Constants;
using ShopERP.Shared.Patterns;

namespace ShopERP.Application.Services;

/// <summary>
/// Orchestrates the full backup workflow: snapshot SQLite → encrypt → upload to Drive → record history.
/// </summary>
public sealed class BackupService : IBackupService
{
    private readonly IGoogleDriveBackupService _driveService;
    private readonly IBackupHistoryRepository _historyRepo;
    private readonly IBackupSettingsRepository _settingsRepo;
    private readonly ILogger<BackupService> _logger;

    // AES-256 key derived from a fixed passphrase — in production, derive from user's master key
    private static readonly byte[] EncryptionKey = SHA256.HashData(
        System.Text.Encoding.UTF8.GetBytes("ShopERP-Backup-AES256-Key-2026"));

    public BackupService(
        IGoogleDriveBackupService driveService,
        IBackupHistoryRepository historyRepo,
        IBackupSettingsRepository settingsRepo,
        ILogger<BackupService> logger)
    {
        _driveService = driveService;
        _historyRepo = historyRepo;
        _settingsRepo = settingsRepo;
        _logger = logger;
    }

    public async Task<Result> BackupNowAsync(int userId, IProgress<double>? progress = null,
        CancellationToken ct = default)
    {
        var backupDir = Path.Combine(AppContext.BaseDirectory, AppConstants.Backup.TempBackupDir);
        Directory.CreateDirectory(backupDir);

        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
        var backupFileName = $"ShopERP_Backup_{timestamp}.enc";
        var tempDbCopy = Path.Combine(backupDir, $"ShopERP_{timestamp}.db");
        var encryptedPath = Path.Combine(backupDir, backupFileName);

        try
        {
            _logger.LogInformation("Starting backup for user {UserId}...", userId);

            // Record backup as in-progress
            var history = new BackupHistory
            {
                BackupFileName = backupFileName,
                BackupDate     = DateTime.UtcNow,
                Status         = BackupStatus.InProgress,
                CreatedBy      = userId,
            };
            var backupId = await _historyRepo.CreateAsync(history, ct);
            progress?.Report(5);

            // 1. Copy the SQLite database file
            var dbPath = Path.Combine(AppContext.BaseDirectory, AppConstants.DatabaseFileName);
            File.Copy(dbPath, tempDbCopy, overwrite: true);
            progress?.Report(20);

            // 2. Encrypt the copy with AES-256
            await EncryptFileAsync(tempDbCopy, encryptedPath, ct);
            var encryptedSize = new FileInfo(encryptedPath).Length;
            progress?.Report(40);

            // 3. Upload to Google Drive
            var driveProgress = new Progress<double>(p => progress?.Report(40 + p * 0.5));
            var uploadResult = await _driveService.UploadBackupAsync(encryptedPath, userId, driveProgress, ct);

            if (uploadResult.IsFailure)
            {
                await _historyRepo.UpdateStatusAsync(backupId, BackupStatus.Failed, ct: ct);
                return Result.Failure(uploadResult.Error);
            }

            // 4. Update history with success
            await _historyRepo.UpdateStatusAsync(backupId, BackupStatus.Completed,
                size: encryptedSize, driveFileId: uploadResult.Value!, ct: ct);

            // 5. Update settings with last backup time
            var settings = await _settingsRepo.GetByUserIdAsync(userId, ct);
            if (settings is not null)
            {
                settings.LastBackupAt = DateTime.UtcNow;
                settings.NextScheduledBackup = CalculateNextBackup(settings.BackupFrequency);
                await _settingsRepo.CreateOrUpdateAsync(settings, ct);
            }

            // 6. Clean up old backups beyond retention
            var retentionCount = settings?.RetentionCount ?? AppConstants.Backup.DefaultRetentionCount;
            await _driveService.DeleteOldBackupsAsync(userId, retentionCount, ct);

            progress?.Report(100);
            _logger.LogInformation("Backup completed: {FileName} ({Size} bytes)", backupFileName, encryptedSize);
            return Result.Success();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Backup failed for user {UserId}.", userId);
            return Result.Failure($"Backup failed: {ex.Message}");
        }
        finally
        {
            // Clean up temp files
            if (File.Exists(tempDbCopy)) File.Delete(tempDbCopy);
            if (File.Exists(encryptedPath)) File.Delete(encryptedPath);
        }
    }

    public async Task<Result<BackupSettingsDto>> GetSettingsAsync(int userId, CancellationToken ct = default)
    {
        try
        {
            var settings = await _settingsRepo.GetByUserIdAsync(userId, ct);
            if (settings is null)
            {
                return Result<BackupSettingsDto>.Success(new BackupSettingsDto
                {
                    AutoBackupEnabled = false,
                    BackupFrequency = BackupFrequency.Daily,
                    RetentionCount = AppConstants.Backup.DefaultRetentionCount,
                });
            }

            return Result<BackupSettingsDto>.Success(new BackupSettingsDto
            {
                AutoBackupEnabled   = settings.AutoBackupEnabled,
                BackupFrequency     = settings.BackupFrequency,
                RetentionCount      = settings.RetentionCount,
                LastBackupAt        = settings.LastBackupAt,
                NextScheduledBackup = settings.NextScheduledBackup,
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get backup settings for user {UserId}.", userId);
            return Result<BackupSettingsDto>.Failure("Failed to load backup settings.");
        }
    }

    public async Task<Result> UpdateSettingsAsync(int userId, BackupSettingsDto dto, CancellationToken ct = default)
    {
        try
        {
            var settings = new Domain.Entities.BackupSettings
            {
                UserId              = userId,
                AutoBackupEnabled   = dto.AutoBackupEnabled,
                BackupFrequency     = dto.BackupFrequency,
                RetentionCount      = dto.RetentionCount,
                LastBackupAt        = dto.LastBackupAt,
                NextScheduledBackup = dto.AutoBackupEnabled ? CalculateNextBackup(dto.BackupFrequency) : null,
            };

            await _settingsRepo.CreateOrUpdateAsync(settings, ct);
            _logger.LogInformation("Backup settings updated for user {UserId}.", userId);
            return Result.Success();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update backup settings for user {UserId}.", userId);
            return Result.Failure("Failed to save backup settings.");
        }
    }

    public async Task<Result<IReadOnlyList<BackupFileInfoDto>>> GetHistoryAsync(int userId, CancellationToken ct = default)
    {
        try
        {
            var history = await _historyRepo.GetByUserIdAsync(userId, ct);
            var dtos = history.Select(h => new BackupFileInfoDto
            {
                FileName    = h.BackupFileName,
                DriveFileId = h.GoogleDriveFileId,
                BackupDate  = h.BackupDate,
                SizeBytes   = h.BackupSize,
                Status      = h.Status,
            }).ToList().AsReadOnly();

            return Result<IReadOnlyList<BackupFileInfoDto>>.Success(dtos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get backup history for user {UserId}.", userId);
            return Result<IReadOnlyList<BackupFileInfoDto>>.Failure("Failed to load backup history.");
        }
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static async Task EncryptFileAsync(string inputPath, string outputPath, CancellationToken ct)
    {
        using var aes = Aes.Create();
        aes.Key = EncryptionKey;
        aes.GenerateIV();

        await using var outputStream = File.Create(outputPath);
        // Write IV first (16 bytes for AES)
        await outputStream.WriteAsync(aes.IV, ct);

        await using var cryptoStream = new CryptoStream(outputStream, aes.CreateEncryptor(), CryptoStreamMode.Write);
        await using var inputStream = File.OpenRead(inputPath);
        await inputStream.CopyToAsync(cryptoStream, ct);
    }

    internal static async Task DecryptFileAsync(string inputPath, string outputPath, CancellationToken ct)
    {
        using var aes = Aes.Create();
        aes.Key = EncryptionKey;

        await using var inputStream = File.OpenRead(inputPath);
        // Read IV from the first 16 bytes
        var iv = new byte[16];
        await inputStream.ReadExactlyAsync(iv, ct);
        aes.IV = iv;

        await using var outputStream = File.Create(outputPath);
        await using var cryptoStream = new CryptoStream(inputStream, aes.CreateDecryptor(), CryptoStreamMode.Read);
        await cryptoStream.CopyToAsync(outputStream, ct);
    }

    private static DateTime CalculateNextBackup(string frequency) => frequency switch
    {
        BackupFrequency.Daily   => DateTime.UtcNow.AddDays(1).Date.AddHours(2),    // 2:00 AM next day
        BackupFrequency.Weekly  => DateTime.UtcNow.AddDays(7).Date.AddHours(2),
        BackupFrequency.Monthly => DateTime.UtcNow.AddMonths(1).Date.AddHours(2),
        _                       => DateTime.UtcNow.AddDays(1).Date.AddHours(2),
    };
}
