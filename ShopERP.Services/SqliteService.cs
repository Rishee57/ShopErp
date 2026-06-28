using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace ShopERP.Services;

public sealed class SqliteService : ISqliteService
{
    private const string ConnectionString = "Data Source=ShopERP.db";

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        const string createUserTableSql = @"
CREATE TABLE IF NOT EXISTS Users
(
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,

    Username        TEXT NOT NULL UNIQUE,
    FullName        TEXT NOT NULL,

    Email           TEXT UNIQUE,
    Phone           TEXT,

    PasswordHash    TEXT NOT NULL,

    Role            TEXT NOT NULL DEFAULT 'Staff',
    IsActive        INTEGER NOT NULL DEFAULT 1,

    LastLoginAt     TEXT,
    CreatedAt       TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt       TEXT
);";

        try
        {
            using var connection = new SqliteConnection(ConnectionString);
            await connection.OpenAsync(cancellationToken);

            using var command = new SqliteCommand(createUserTableSql, connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            // Log failure or bubble up
            Console.WriteLine($"Failed to initialize SQLite database: {ex.Message}");
            throw;
        }
    }
}
