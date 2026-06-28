namespace ShopERP.Application.DTOs.Backup;

/// <summary>
/// Represents a backup file available on Google Drive for listing/restore.
/// </summary>
public sealed class BackupFileInfoDto
{
    public string FileName { get; set; } = string.Empty;
    public string? DriveFileId { get; set; }
    public DateTime BackupDate { get; set; }
    public long SizeBytes { get; set; }
    public string Status { get; set; } = string.Empty;

    /// <summary>Human-readable file size (e.g. "12.5 MB").</summary>
    public string FormattedSize
    {
        get
        {
            if (SizeBytes < 1024) return $"{SizeBytes} B";
            if (SizeBytes < 1024 * 1024) return $"{SizeBytes / 1024.0:F1} KB";
            return $"{SizeBytes / (1024.0 * 1024.0):F1} MB";
        }
    }
}
