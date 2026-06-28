using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using ShopERP.Domain.Entities;
using ShopERP.Domain.Interfaces.Repositories;
using ShopERP.Infrastructure.Database;

namespace ShopERP.Infrastructure.Repositories;

public sealed class BackupSettingsRepository : IBackupSettingsRepository
{
    private readonly IConnectionFactory _factory;
    private readonly ILogger<BackupSettingsRepository> _logger;

    public BackupSettingsRepository(IConnectionFactory factory, ILogger<BackupSettingsRepository> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task<BackupSettings?> GetByUserIdAsync(int userId, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM BackupSettings WHERE UserId = @uid LIMIT 1;";
        cmd.Parameters.AddWithValue("@uid", userId);
        using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<int> CreateOrUpdateAsync(BackupSettings settings, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO BackupSettings (UserId, AutoBackupEnabled, BackupFrequency, RetentionCount, LastBackupAt, NextScheduledBackup, CreatedAt, UpdatedAt)
            VALUES (@uid, @abe, @bf, @rc, @lba, @nsb, @ca, @ua)
            ON CONFLICT(UserId) DO UPDATE SET
                AutoBackupEnabled   = excluded.AutoBackupEnabled,
                BackupFrequency     = excluded.BackupFrequency,
                RetentionCount      = excluded.RetentionCount,
                LastBackupAt        = excluded.LastBackupAt,
                NextScheduledBackup = excluded.NextScheduledBackup,
                UpdatedAt           = excluded.UpdatedAt;
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("@uid", settings.UserId);
        cmd.Parameters.AddWithValue("@abe", settings.AutoBackupEnabled ? 1 : 0);
        cmd.Parameters.AddWithValue("@bf", settings.BackupFrequency);
        cmd.Parameters.AddWithValue("@rc", settings.RetentionCount);
        cmd.Parameters.AddWithValue("@lba", settings.LastBackupAt.HasValue ? (object)settings.LastBackupAt.Value.ToString("O") : DBNull.Value);
        cmd.Parameters.AddWithValue("@nsb", settings.NextScheduledBackup.HasValue ? (object)settings.NextScheduledBackup.Value.ToString("O") : DBNull.Value);
        cmd.Parameters.AddWithValue("@ca", DateTime.UtcNow.ToString("O"));
        cmd.Parameters.AddWithValue("@ua", DateTime.UtcNow.ToString("O"));
        var result = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result);
    }

    private static BackupSettings Map(SqliteDataReader r)
    {
        string? GetNullableString(string col)
        {
            var ord = r.GetOrdinal(col);
            return r.IsDBNull(ord) ? null : r.GetString(ord);
        }

        return new BackupSettings
        {
            Id                  = r.GetInt32(r.GetOrdinal("Id")),
            UserId              = r.GetInt32(r.GetOrdinal("UserId")),
            AutoBackupEnabled   = r.GetInt32(r.GetOrdinal("AutoBackupEnabled")) == 1,
            BackupFrequency     = r.GetString(r.GetOrdinal("BackupFrequency")),
            RetentionCount      = r.GetInt32(r.GetOrdinal("RetentionCount")),
            LastBackupAt        = GetNullableString("LastBackupAt") is { } la ? DateTime.Parse(la) : null,
            NextScheduledBackup = GetNullableString("NextScheduledBackup") is { } ns ? DateTime.Parse(ns) : null,
            CreatedAt           = DateTime.Parse(r.GetString(r.GetOrdinal("CreatedAt"))),
            UpdatedAt           = GetNullableString("UpdatedAt") is { } ua ? DateTime.Parse(ua) : null,
        };
    }
}
