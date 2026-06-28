using Microsoft.Data.Sqlite;

namespace ShopERP.Infrastructure.Database;

/// <summary>Contract for creating SQLite connections.</summary>
public interface IConnectionFactory
{
    SqliteConnection CreateConnection();
}
