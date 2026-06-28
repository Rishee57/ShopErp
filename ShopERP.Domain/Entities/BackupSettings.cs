namespace ShopERP.Domain.Entities;

/// <summary>
/// Per-user backup configuration — frequency, retention, and schedule state.
/// </summary>
public sealed class BackupSettings
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public bool AutoBackupEnabled { get; set; }
    public string BackupFrequency { get; set; } = Enums.BackupFrequency.Daily;
    public int RetentionCount { get; set; } = 5;
    public DateTime? LastBackupAt { get; set; }
    public DateTime? NextScheduledBackup { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
