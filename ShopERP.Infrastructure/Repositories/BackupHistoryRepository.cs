using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using ShopERP.Domain.Entities;
using ShopERP.Domain.Interfaces.Repositories;
using ShopERP.Infrastructure.Database;

namespace ShopERP.Infrastructure.Repositories;

public sealed class BackupHistoryRepository : IBackupHistoryRepository
{
    private readonly IConnectionFactory _factory;
    private readonly ILogger<BackupHistoryRepository> _logger;

    public BackupHistoryRepository(IConnectionFactory factory, ILogger<BackupHistoryRepository> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task<IReadOnlyList<BackupHistory>> GetByUserIdAsync(int userId, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM BackupHistory WHERE CreatedBy = @uid ORDER BY BackupDate DESC;";
        cmd.Parameters.AddWithValue("@uid", userId);
        var list = new List<BackupHistory>();
        using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(Map(r));
        return list.AsReadOnly();
    }

    public async Task<BackupHistory?> GetLatestAsync(int userId, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT * FROM BackupHistory
            WHERE CreatedBy = @uid AND Status = 'Completed'
            ORDER BY BackupDate DESC LIMIT 1;
            """;
        cmd.Parameters.AddWithValue("@uid", userId);
        using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<int> CreateAsync(BackupHistory history, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO BackupHistory (BackupFileName, GoogleDriveFileId, BackupDate, BackupSize, Status, CreatedBy)
            VALUES (@fn, @did, @bd, @bs, @st, @cb);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("@fn", history.BackupFileName);
        cmd.Parameters.AddWithValue("@did", (object?)history.GoogleDriveFileId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@bd", history.BackupDate.ToString("O"));
        cmd.Parameters.AddWithValue("@bs", history.BackupSize);
        cmd.Parameters.AddWithValue("@st", history.Status);
        cmd.Parameters.AddWithValue("@cb", history.CreatedBy);
        var result = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result);
    }

    public async Task<bool> UpdateStatusAsync(int backupId, string status, long? size = null,
        string? driveFileId = null, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE BackupHistory
            SET Status = @st,
                BackupSize = COALESCE(@bs, BackupSize),
                GoogleDriveFileId = COALESCE(@did, GoogleDriveFileId)
            WHERE BackupId = @id;
            """;
        cmd.Parameters.AddWithValue("@id", backupId);
        cmd.Parameters.AddWithValue("@st", status);
        cmd.Parameters.AddWithValue("@bs", size.HasValue ? (object)size.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@did", (object?)driveFileId ?? DBNull.Value);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    private static BackupHistory Map(SqliteDataReader r)
    {
        string? GetNullableString(string col)
        {
            var ord = r.GetOrdinal(col);
            return r.IsDBNull(ord) ? null : r.GetString(ord);
        }

        return new BackupHistory
        {
            BackupId          = r.GetInt32(r.GetOrdinal("BackupId")),
            BackupFileName    = r.GetString(r.GetOrdinal("BackupFileName")),
            GoogleDriveFileId = GetNullableString("GoogleDriveFileId"),
            BackupDate        = DateTime.Parse(r.GetString(r.GetOrdinal("BackupDate"))),
            BackupSize        = r.GetInt64(r.GetOrdinal("BackupSize")),
            Status            = r.GetString(r.GetOrdinal("Status")),
            CreatedBy         = r.GetInt32(r.GetOrdinal("CreatedBy")),
        };
    }
}
