using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using ShopERP.Domain.Entities;
using ShopERP.Domain.Interfaces.Repositories;
using ShopERP.Infrastructure.Database;

namespace ShopERP.Infrastructure.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly IConnectionFactory _factory;
    private readonly ILogger<UserRepository> _logger;

    public UserRepository(IConnectionFactory factory, ILogger<UserRepository> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task<User?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Users WHERE Id = @id LIMIT 1;";
        cmd.Parameters.AddWithValue("@id", id);
        using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Users WHERE Username = @u AND IsActive = 1 LIMIT 1;";
        cmd.Parameters.AddWithValue("@u", username);
        using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default)
        => await QueryListAsync("SELECT * FROM Users ORDER BY FullName;", ct);

    public async Task<IReadOnlyList<User>> GetActiveUsersAsync(CancellationToken ct = default)
        => await QueryListAsync("SELECT * FROM Users WHERE IsActive = 1 ORDER BY FullName;", ct);

    public async Task<int> CreateAsync(User user, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Users (Username, FullName, Email, Phone, PasswordHash, Role, IsActive, SecurityQuestion, SecurityAnswerHash, CreatedAt)
            VALUES (@un, @fn, @em, @ph, @pw, @ro, @ia, @sq, @sa, @ca);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("@un", user.Username);
        cmd.Parameters.AddWithValue("@fn", user.FullName);
        cmd.Parameters.AddWithValue("@em", (object?)user.Email ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ph", (object?)user.Phone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@pw", user.PasswordHash);
        cmd.Parameters.AddWithValue("@ro", user.Role);
        cmd.Parameters.AddWithValue("@ia", user.IsActive ? 1 : 0);
        cmd.Parameters.AddWithValue("@sq", (object?)user.SecurityQuestion ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@sa", (object?)user.SecurityAnswerHash ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ca", DateTime.UtcNow.ToString("O"));
        var result = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result);
    }

    public async Task<bool> UpdateAsync(User user, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE Users
            SET FullName = @fn, Email = @em, Phone = @ph,
                Role = @ro, IsActive = @ia, UpdatedAt = @ua
            WHERE Id = @id;
            """;
        cmd.Parameters.AddWithValue("@id", user.Id);
        cmd.Parameters.AddWithValue("@fn", user.FullName);
        cmd.Parameters.AddWithValue("@em", (object?)user.Email ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ph", (object?)user.Phone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ro", user.Role);
        cmd.Parameters.AddWithValue("@ia", user.IsActive ? 1 : 0);
        cmd.Parameters.AddWithValue("@ua", DateTime.UtcNow.ToString("O"));
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<bool> DeactivateAsync(int id, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Users SET IsActive = 0, UpdatedAt = @ua WHERE Id = @id;";
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@ua", DateTime.UtcNow.ToString("O"));
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Users WHERE Email = @em AND IsActive = 1 LIMIT 1;";
        cmd.Parameters.AddWithValue("@em", email);
        using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<User?> GetByGoogleUserIdAsync(string googleUserId, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Users WHERE GoogleUserId = @gid AND IsActive = 1 LIMIT 1;";
        cmd.Parameters.AddWithValue("@gid", googleUserId);
        using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM Users WHERE Username = @u;";
        cmd.Parameters.AddWithValue("@u", username);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct)) > 0;
    }

    public async Task<bool> UpdateLastLoginAsync(int userId, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Users SET LastLoginAt = @la, UpdatedAt = @ua WHERE Id = @id;";
        cmd.Parameters.AddWithValue("@id", userId);
        cmd.Parameters.AddWithValue("@la", DateTime.UtcNow.ToString("O"));
        cmd.Parameters.AddWithValue("@ua", DateTime.UtcNow.ToString("O"));
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM Users WHERE Email = @em;";
        cmd.Parameters.AddWithValue("@em", email);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct)) > 0;
    }

    public async Task<bool> UpdatePasswordAsync(int userId, string newPasswordHash, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Users SET PasswordHash = @pw, UpdatedAt = @ua WHERE Id = @id;";
        cmd.Parameters.AddWithValue("@id", userId);
        cmd.Parameters.AddWithValue("@pw", newPasswordHash);
        cmd.Parameters.AddWithValue("@ua", DateTime.UtcNow.ToString("O"));
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<string?> GetSecurityQuestionByUsernameAsync(string username, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT SecurityQuestion FROM Users WHERE Username = @u LIMIT 1;";
        cmd.Parameters.AddWithValue("@u", username);
        var result = await cmd.ExecuteScalarAsync(ct);
        return result is DBNull or null ? null : result.ToString();
    }

    public async Task<User?> GetByUsernameIncludeInactiveAsync(string username, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Users WHERE Username = @u LIMIT 1;";
        cmd.Parameters.AddWithValue("@u", username);
        using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private async Task<IReadOnlyList<User>> QueryListAsync(string sql, CancellationToken ct)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        var list = new List<User>();
        using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(Map(r));
        return list.AsReadOnly();
    }

    private static User Map(SqliteDataReader r)
    {
        string? GetNullableString(string col)
        {
            var ord = r.GetOrdinal(col);
            return r.IsDBNull(ord) ? null : r.GetString(ord);
        }

        return new User
        {
            Id                  = r.GetInt32(r.GetOrdinal("Id")),
            Username            = r.GetString(r.GetOrdinal("Username")),
            FullName            = r.GetString(r.GetOrdinal("FullName")),
            Email               = GetNullableString("Email"),
            Phone               = GetNullableString("Phone"),
            PasswordHash        = r.GetString(r.GetOrdinal("PasswordHash")),
            Role                = r.GetString(r.GetOrdinal("Role")),
            IsActive            = r.GetInt32(r.GetOrdinal("IsActive")) == 1,
            LastLoginAt         = GetNullableString("LastLoginAt") is { } la ? DateTime.Parse(la) : null,
            CreatedAt           = DateTime.Parse(r.GetString(r.GetOrdinal("CreatedAt"))),
            UpdatedAt           = GetNullableString("UpdatedAt") is { } ua ? DateTime.Parse(ua) : null,
            GoogleUserId        = GetNullableString("GoogleUserId"),
            GoogleEmail         = GetNullableString("GoogleEmail"),
            ProfilePictureUrl   = GetNullableString("ProfilePictureUrl"),
            SecurityQuestion    = GetNullableString("SecurityQuestion"),
            SecurityAnswerHash  = GetNullableString("SecurityAnswerHash"),
        };
    }
}
