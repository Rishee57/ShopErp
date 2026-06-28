using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using ShopERP.Domain.Entities;
using ShopERP.Domain.Interfaces.Repositories;
using ShopERP.Infrastructure.Database;

namespace ShopERP.Infrastructure.Repositories;

public sealed class GoogleAccountRepository : IGoogleAccountRepository
{
    private readonly IConnectionFactory _factory;
    private readonly ILogger<GoogleAccountRepository> _logger;

    public GoogleAccountRepository(IConnectionFactory factory, ILogger<GoogleAccountRepository> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task<GoogleAccount?> GetByUserIdAsync(int userId, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM GoogleAccounts WHERE UserId = @uid AND IsActive = 1 LIMIT 1;";
        cmd.Parameters.AddWithValue("@uid", userId);
        using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<GoogleAccount?> GetByGoogleUserIdAsync(string googleUserId, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM GoogleAccounts WHERE GoogleUserId = @gid AND IsActive = 1 LIMIT 1;";
        cmd.Parameters.AddWithValue("@gid", googleUserId);
        using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<int> CreateAsync(GoogleAccount account, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO GoogleAccounts (UserId, GoogleUserId, Email, FullName, ProfilePictureUrl, RefreshToken, ConnectedAt, IsActive)
            VALUES (@uid, @gid, @em, @fn, @pic, @rt, @ca, 1);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("@uid", account.UserId);
        cmd.Parameters.AddWithValue("@gid", account.GoogleUserId);
        cmd.Parameters.AddWithValue("@em", account.Email);
        cmd.Parameters.AddWithValue("@fn", account.FullName);
        cmd.Parameters.AddWithValue("@pic", (object?)account.ProfilePictureUrl ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@rt", account.RefreshToken);
        cmd.Parameters.AddWithValue("@ca", DateTime.UtcNow.ToString("O"));
        var result = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result);
    }

    public async Task<bool> UpdateRefreshTokenAsync(int id, string encryptedToken, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE GoogleAccounts SET RefreshToken = @rt, LastUsedAt = @lu WHERE Id = @id;";
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@rt", encryptedToken);
        cmd.Parameters.AddWithValue("@lu", DateTime.UtcNow.ToString("O"));
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<bool> UpdateLastUsedAsync(int id, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE GoogleAccounts SET LastUsedAt = @lu WHERE Id = @id;";
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@lu", DateTime.UtcNow.ToString("O"));
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<bool> DisconnectAsync(int userId, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE GoogleAccounts SET IsActive = 0 WHERE UserId = @uid;";
        cmd.Parameters.AddWithValue("@uid", userId);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    private static GoogleAccount Map(SqliteDataReader r)
    {
        string? GetNullableString(string col)
        {
            var ord = r.GetOrdinal(col);
            return r.IsDBNull(ord) ? null : r.GetString(ord);
        }

        return new GoogleAccount
        {
            Id                = r.GetInt32(r.GetOrdinal("Id")),
            UserId            = r.GetInt32(r.GetOrdinal("UserId")),
            GoogleUserId      = r.GetString(r.GetOrdinal("GoogleUserId")),
            Email             = r.GetString(r.GetOrdinal("Email")),
            FullName          = r.GetString(r.GetOrdinal("FullName")),
            ProfilePictureUrl = GetNullableString("ProfilePictureUrl"),
            RefreshToken      = r.GetString(r.GetOrdinal("RefreshToken")),
            ConnectedAt       = DateTime.Parse(r.GetString(r.GetOrdinal("ConnectedAt"))),
            LastUsedAt        = GetNullableString("LastUsedAt") is { } lu ? DateTime.Parse(lu) : null,
            IsActive          = r.GetInt32(r.GetOrdinal("IsActive")) == 1,
        };
    }
}
