namespace ShopERP.Application.DTOs.Backup;

/// <summary>
/// DTO for backup settings display and editing in the UI.
/// </summary>
public sealed class BackupSettingsDto
{
    public bool AutoBackupEnabled { get; set; }
    public string BackupFrequency { get; set; } = "Daily";
    public int RetentionCount { get; set; } = 5;
    public DateTime? LastBackupAt { get; set; }
    public DateTime? NextScheduledBackup { get; set; }

    /// <summary>Human-readable last backup time.</summary>
    public string LastBackupDisplay => LastBackupAt.HasValue
        ? LastBackupAt.Value.ToLocalTime().ToString("dd MMM yyyy, hh:mm tt")
        : "Never";
}
