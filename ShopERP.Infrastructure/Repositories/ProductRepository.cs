using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using ShopERP.Domain.Entities;
using ShopERP.Domain.Interfaces.Repositories;
using ShopERP.Infrastructure.Database;

namespace ShopERP.Infrastructure.Repositories;

public sealed class ProductRepository : IProductRepository
{
    private readonly IConnectionFactory _factory;
    private readonly ILogger<ProductRepository> _logger;

    public ProductRepository(IConnectionFactory factory, ILogger<ProductRepository> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Products WHERE Id = @id LIMIT 1;";
        cmd.Parameters.AddWithValue("@id", id);
        using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<Product?> GetBySkuAsync(string sku, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Products WHERE Sku = @sku AND IsActive = 1 LIMIT 1;";
        cmd.Parameters.AddWithValue("@sku", sku);
        using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken ct = default)
        => await QueryListAsync("SELECT * FROM Products WHERE IsActive = 1 ORDER BY Name;", ct);

    public async Task<IReadOnlyList<Product>> GetLowStockAsync(CancellationToken ct = default)
        => await QueryListAsync(
            "SELECT * FROM Products WHERE IsActive = 1 AND CurrentStock <= ReorderLevel ORDER BY Name;", ct);

    public async Task<IReadOnlyList<Product>> SearchAsync(string query, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT * FROM Products
            WHERE IsActive = 1
              AND (Name LIKE @q OR Sku LIKE @q OR Category LIKE @q)
            ORDER BY Name;
            """;
        cmd.Parameters.AddWithValue("@q", $"%{query}%");
        var list = new List<Product>();
        using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(Map(r));
        return list.AsReadOnly();
    }

    public async Task<int> CreateAsync(Product p, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Products (Sku, Name, Category, UnitPrice, GstPercent, CurrentStock, ReorderLevel, IsActive, CreatedAt)
            VALUES (@sk, @nm, @ca, @up, @gp, @cs, @rl, 1, @ct);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("@sk", p.Sku);
        cmd.Parameters.AddWithValue("@nm", p.Name);
        cmd.Parameters.AddWithValue("@ca", (object?)p.Category ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@up", (double)p.UnitPrice);
        cmd.Parameters.AddWithValue("@gp", (double)p.GstPercent);
        cmd.Parameters.AddWithValue("@cs", p.CurrentStock);
        cmd.Parameters.AddWithValue("@rl", p.ReorderLevel);
        cmd.Parameters.AddWithValue("@ct", DateTime.UtcNow.ToString("O"));
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task<bool> UpdateAsync(Product p, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE Products
            SET Name=@nm, Category=@ca, UnitPrice=@up, GstPercent=@gp,
                ReorderLevel=@rl, UpdatedAt=@ua
            WHERE Id=@id;
            """;
        cmd.Parameters.AddWithValue("@id", p.Id);
        cmd.Parameters.AddWithValue("@nm", p.Name);
        cmd.Parameters.AddWithValue("@ca", (object?)p.Category ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@up", (double)p.UnitPrice);
        cmd.Parameters.AddWithValue("@gp", (double)p.GstPercent);
        cmd.Parameters.AddWithValue("@rl", p.ReorderLevel);
        cmd.Parameters.AddWithValue("@ua", DateTime.UtcNow.ToString("O"));
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<bool> UpdateStockAsync(int id, int newStock, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Products SET CurrentStock=@s, UpdatedAt=@ua WHERE Id=@id;";
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@s", newStock);
        cmd.Parameters.AddWithValue("@ua", DateTime.UtcNow.ToString("O"));
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<bool> DeactivateAsync(int id, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Products SET IsActive=0, UpdatedAt=@ua WHERE Id=@id;";
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@ua", DateTime.UtcNow.ToString("O"));
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private async Task<IReadOnlyList<Product>> QueryListAsync(string sql, CancellationToken ct)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        var list = new List<Product>();
        using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(Map(r));
        return list.AsReadOnly();
    }

    private static Product Map(SqliteDataReader r) => new()
    {
        Id           = r.GetInt32(r.GetOrdinal("Id")),
        Sku          = r.GetString(r.GetOrdinal("Sku")),
        Name         = r.GetString(r.GetOrdinal("Name")),
        Category     = r.IsDBNull(r.GetOrdinal("Category")) ? null : r.GetString(r.GetOrdinal("Category")),
        UnitPrice    = (decimal)r.GetDouble(r.GetOrdinal("UnitPrice")),
        GstPercent   = (decimal)r.GetDouble(r.GetOrdinal("GstPercent")),
        CurrentStock = r.GetInt32(r.GetOrdinal("CurrentStock")),
        ReorderLevel = r.GetInt32(r.GetOrdinal("ReorderLevel")),
        IsActive     = r.GetInt32(r.GetOrdinal("IsActive")) == 1,
        CreatedAt    = DateTime.Parse(r.GetString(r.GetOrdinal("CreatedAt"))),
        UpdatedAt    = r.IsDBNull(r.GetOrdinal("UpdatedAt")) ? null : DateTime.Parse(r.GetString(r.GetOrdinal("UpdatedAt"))),
    };
}
