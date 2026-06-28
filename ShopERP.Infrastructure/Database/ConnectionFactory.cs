using Microsoft.Data.Sqlite;

namespace ShopERP.Infrastructure.Database;

/// <summary>Creates configured SQLite connections from a fixed connection string.</summary>
public sealed class ConnectionFactory : IConnectionFactory
{
    private readonly string _connectionString;

    public ConnectionFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    public SqliteConnection CreateConnection() => new(_connectionString);
}
