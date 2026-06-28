namespace ShopERP.Domain.Entities;

/// <summary>
/// Records each backup operation — local or Google Drive upload.
/// Tracks file name, Drive file ID, size, and completion status.
/// </summary>
public sealed class BackupHistory
{
    public int BackupId { get; set; }
    public string BackupFileName { get; set; } = string.Empty;
    public string? GoogleDriveFileId { get; set; }
    public DateTime BackupDate { get; set; } = DateTime.UtcNow;
    public long BackupSize { get; set; }
    public string Status { get; set; } = Enums.BackupStatus.InProgress;
    public int CreatedBy { get; set; }
}
