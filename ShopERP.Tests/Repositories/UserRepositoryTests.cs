using Xunit;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using ShopERP.Domain.Entities;
using ShopERP.Infrastructure.Database;
using ShopERP.Infrastructure.Repositories;

namespace ShopERP.Tests.Repositories;

/// <summary>
/// Integration-style tests for UserRepository using an in-memory SQLite database.
/// Each test gets a fresh database — no test isolation issues.
/// </summary>
public sealed class UserRepositoryTests : IDisposable
{
    private readonly SqliteConnection _conn;
    private readonly ConnectionFactory _factory;
    private readonly UserRepository _sut;

    public UserRepositoryTests()
    {
        // Use a unique in-memory DB per test class instance
        _conn = new SqliteConnection("Data Source=:memory:");
        _conn.Open();
        CreateSchema(_conn);

        _factory = new ConnectionFactory("Data Source=:memory:");
        _sut = new UserRepository(_factory, NullLogger<UserRepository>.Instance);
    }

    [Fact]
    public async Task CreateAsync_ShouldInsertUser_AndReturnId()
    {
        // This test uses a real connection to verify the full round-trip
        // Arrange
        var factory = new InMemoryConnectionFactory(_conn);
        var repo = new UserRepository(factory, NullLogger<UserRepository>.Instance);

        var user = new User
        {
            Username = "testuser", FullName = "Test User",
            PasswordHash = "hash", Role = "Staff", IsActive = true
        };

        // Act
        var id = await repo.CreateAsync(user);

        // Assert
        Assert.True(id > 0);
    }

    [Fact]
    public async Task GetByUsernameAsync_ShouldReturnNull_WhenUserDoesNotExist()
    {
        var factory = new InMemoryConnectionFactory(_conn);
        var repo = new UserRepository(factory, NullLogger<UserRepository>.Instance);

        var result = await repo.GetByUsernameAsync("nonexistent");

        Assert.Null(result);
    }

    [Fact]
    public async Task UsernameExistsAsync_ShouldReturnFalse_WhenNotInDb()
    {
        var factory = new InMemoryConnectionFactory(_conn);
        var repo = new UserRepository(factory, NullLogger<UserRepository>.Instance);

        var exists = await repo.UsernameExistsAsync("nobody");

        Assert.False(exists);
    }

    public void Dispose() => _conn.Dispose();

    private static void CreateSchema(SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT NOT NULL UNIQUE,
                FullName TEXT NOT NULL,
                Email TEXT,
                Phone TEXT,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL DEFAULT 'Staff',
                IsActive INTEGER NOT NULL DEFAULT 1,
                LastLoginAt TEXT,
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                UpdatedAt TEXT
            );
            """;
        cmd.ExecuteNonQuery();
    }

    /// <summary>Returns the shared in-memory connection (same instance = same DB).</summary>
    private sealed class InMemoryConnectionFactory : IConnectionFactory
    {
        private readonly SqliteConnection _conn;
        public InMemoryConnectionFactory(SqliteConnection conn) => _conn = conn;
        public SqliteConnection CreateConnection() => _conn;
    }
}
