using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ShopERP.Application.DTOs.Backup;
using ShopERP.Application.Interfaces;
using ShopERP.Shared.Constants;
using ShopERP.Shared.Patterns;

namespace ShopERP.Application.Services;

/// <summary>
/// Manages backup file upload/download/listing on Google Drive.
/// Creates a dedicated "ShopERP_Backups" folder in the user's Drive.
/// </summary>
public sealed class GoogleDriveBackupService : IGoogleDriveBackupService
{
    private readonly IGoogleAuthService _authService;
    private readonly ILogger<GoogleDriveBackupService> _logger;
    private static readonly HttpClient HttpClient = new();

    public GoogleDriveBackupService(IGoogleAuthService authService, ILogger<GoogleDriveBackupService> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    public async Task<Result<string>> UploadBackupAsync(string filePath, int userId,
        IProgress<double>? progress = null, CancellationToken ct = default)
    {
        try
        {
            var tokenResult = await _authService.GetAccessTokenAsync(userId, ct);
            if (tokenResult.IsFailure)
                return Result<string>.Failure(tokenResult.Error);

            var accessToken = tokenResult.Value!;
            var folderId = await GetOrCreateBackupFolderAsync(accessToken, ct);
            if (folderId is null)
                return Result<string>.Failure("Failed to create backup folder on Google Drive.");

            progress?.Report(10);

            // Upload the file
            var fileName = Path.GetFileName(filePath);
            var fileSize = new FileInfo(filePath).Length;

            // Create file metadata
            var metadata = JsonSerializer.Serialize(new
            {
                name = fileName,
                parents = new[] { folderId },
                mimeType = "application/octet-stream"
            });

            using var fileStream = File.OpenRead(filePath);
            using var content = new MultipartContent("related");

            var metadataPart = new StringContent(metadata, System.Text.Encoding.UTF8, "application/json");
            content.Add(metadataPart);

            var filePart = new StreamContent(fileStream);
            filePart.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            content.Add(filePart);

            using var request = new HttpRequestMessage(HttpMethod.Post,
                "https://www.googleapis.com/upload/drive/v3/files?uploadType=multipart&fields=id,name,size");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Content = content;

            progress?.Report(30);

            var response = await HttpClient.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(ct);
                _logger.LogError("Google Drive upload failed: {StatusCode} - {Body}", response.StatusCode, errorBody);
                return Result<string>.Failure($"Google Drive upload failed: {response.StatusCode}");
            }

            var responseJson = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(responseJson);
            var driveFileId = doc.RootElement.GetProperty("id").GetString()!;

            progress?.Report(100);
            _logger.LogInformation("Backup uploaded to Google Drive: {FileId} ({FileName})", driveFileId, fileName);

            return Result<string>.Success(driveFileId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upload backup to Google Drive.");
            return Result<string>.Failure($"Upload failed: {ex.Message}");
        }
    }

    public async Task<Result<IReadOnlyList<BackupFileInfoDto>>> ListBackupsAsync(int userId, CancellationToken ct = default)
    {
        try
        {
            var tokenResult = await _authService.GetAccessTokenAsync(userId, ct);
            if (tokenResult.IsFailure)
                return Result<IReadOnlyList<BackupFileInfoDto>>.Failure(tokenResult.Error);

            var accessToken = tokenResult.Value!;
            var folderId = await GetOrCreateBackupFolderAsync(accessToken, ct);
            if (folderId is null)
                return Result<IReadOnlyList<BackupFileInfoDto>>.Failure("Backup folder not found.");

            var query = Uri.EscapeDataString($"'{folderId}' in parents and trashed=false");
            var url = $"https://www.googleapis.com/drive/v3/files?q={query}&fields=files(id,name,size,createdTime)&orderBy=createdTime desc";

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var response = await HttpClient.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
                return Result<IReadOnlyList<BackupFileInfoDto>>.Failure("Failed to list backups from Google Drive.");

            var json = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var files = doc.RootElement.GetProperty("files");

            var backups = new List<BackupFileInfoDto>();
            foreach (var file in files.EnumerateArray())
            {
                backups.Add(new BackupFileInfoDto
                {
                    FileName    = file.GetProperty("name").GetString()!,
                    DriveFileId = file.GetProperty("id").GetString()!,
                    BackupDate  = file.TryGetProperty("createdTime", out var ct2) ? DateTime.Parse(ct2.GetString()!) : DateTime.MinValue,
                    SizeBytes   = file.TryGetProperty("size", out var sz) ? long.Parse(sz.GetString()!) : 0,
                    Status      = "Completed",
                });
            }

            return Result<IReadOnlyList<BackupFileInfoDto>>.Success(backups.AsReadOnly());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to list Google Drive backups.");
            return Result<IReadOnlyList<BackupFileInfoDto>>.Failure($"Failed to list backups: {ex.Message}");
        }
    }

    public async Task<Result> DownloadBackupAsync(string driveFileId, string destinationPath,
        int userId, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        try
        {
            var tokenResult = await _authService.GetAccessTokenAsync(userId, ct);
            if (tokenResult.IsFailure) return Result.Failure(tokenResult.Error);

            var url = $"https://www.googleapis.com/drive/v3/files/{driveFileId}?alt=media";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenResult.Value!);

            progress?.Report(10);

            var response = await HttpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode) return Result.Failure($"Download failed: {response.StatusCode}");

            var dir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            await using var fileStream = File.Create(destinationPath);
            await using var downloadStream = await response.Content.ReadAsStreamAsync(ct);

            var totalBytes = response.Content.Headers.ContentLength ?? -1;
            var bytesRead = 0L;
            var buffer = new byte[81920];
            int read;

            while ((read = await downloadStream.ReadAsync(buffer, ct)) > 0)
            {
                await fileStream.WriteAsync(buffer.AsMemory(0, read), ct);
                bytesRead += read;
                if (totalBytes > 0)
                    progress?.Report(10 + 90.0 * bytesRead / totalBytes);
            }

            progress?.Report(100);
            _logger.LogInformation("Backup downloaded from Google Drive: {FileId} → {Path}", driveFileId, destinationPath);
            return Result.Success();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to download backup from Google Drive.");
            return Result.Failure($"Download failed: {ex.Message}");
        }
    }

    public async Task<Result> DeleteOldBackupsAsync(int userId, int keepCount, CancellationToken ct = default)
    {
        try
        {
            var listResult = await ListBackupsAsync(userId, ct);
            if (listResult.IsFailure) return Result.Failure(listResult.Error);

            var backups = listResult.Value!;
            if (backups.Count <= keepCount) return Result.Success();

            var tokenResult = await _authService.GetAccessTokenAsync(userId, ct);
            if (tokenResult.IsFailure) return Result.Failure(tokenResult.Error);

            var toDelete = backups.Skip(keepCount).ToList();
            foreach (var backup in toDelete)
            {
                if (string.IsNullOrEmpty(backup.DriveFileId)) continue;

                var url = $"https://www.googleapis.com/drive/v3/files/{backup.DriveFileId}";
                using var request = new HttpRequestMessage(HttpMethod.Delete, url);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenResult.Value!);
                await HttpClient.SendAsync(request, ct);
                _logger.LogInformation("Deleted old backup from Drive: {FileName}", backup.FileName);
            }

            return Result.Success();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete old backups.");
            return Result.Failure($"Cleanup failed: {ex.Message}");
        }
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private async Task<string?> GetOrCreateBackupFolderAsync(string accessToken, CancellationToken ct)
    {
        var folderName = AppConstants.Google.DriveBackupFolderName;

        // Search for existing folder
        var query = Uri.EscapeDataString(
            $"name='{folderName}' and mimeType='application/vnd.google-apps.folder' and trashed=false");
        var searchUrl = $"https://www.googleapis.com/drive/v3/files?q={query}&fields=files(id)";

        using var searchRequest = new HttpRequestMessage(HttpMethod.Get, searchUrl);
        searchRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var searchResponse = await HttpClient.SendAsync(searchRequest, ct);

        if (searchResponse.IsSuccessStatusCode)
        {
            var json = await searchResponse.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var files = doc.RootElement.GetProperty("files");
            if (files.GetArrayLength() > 0)
                return files[0].GetProperty("id").GetString();
        }

        // Create the folder
        var metadata = JsonSerializer.Serialize(new
        {
            name = folderName,
            mimeType = "application/vnd.google-apps.folder"
        });

        using var createRequest = new HttpRequestMessage(HttpMethod.Post,
            "https://www.googleapis.com/drive/v3/files?fields=id");
        createRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        createRequest.Content = new StringContent(metadata, System.Text.Encoding.UTF8, "application/json");

        var createResponse = await HttpClient.SendAsync(createRequest, ct);
        if (!createResponse.IsSuccessStatusCode) return null;

        var createJson = await createResponse.Content.ReadAsStringAsync(ct);
        using var createDoc = JsonDocument.Parse(createJson);
        return createDoc.RootElement.GetProperty("id").GetString();
    }
}
