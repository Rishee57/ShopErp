using ShopERP.Application.DTOs.Backup;
using ShopERP.Domain.Entities;
using ShopERP.Shared.Patterns;

namespace ShopERP.Application.Interfaces;

/// <summary>
/// Orchestrates the full backup workflow — local snapshot, encryption, Drive upload, and history tracking.
/// </summary>
public interface IBackupService
{
    /// <summary>Performs a full backup: snapshot → encrypt → upload → record history.</summary>
    Task<Result> BackupNowAsync(int userId, IProgress<double>? progress = null, CancellationToken ct = default);

    /// <summary>Gets the backup settings for a user.</summary>
    Task<Result<BackupSettingsDto>> GetSettingsAsync(int userId, CancellationToken ct = default);

    /// <summary>Updates backup settings (frequency, retention, auto-backup).</summary>
    Task<Result> UpdateSettingsAsync(int userId, BackupSettingsDto dto, CancellationToken ct = default);

    /// <summary>Gets the backup history for a user.</summary>
    Task<Result<IReadOnlyList<BackupFileInfoDto>>> GetHistoryAsync(int userId, CancellationToken ct = default);
}
