using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using ShopERP.Domain.Entities;
using ShopERP.Domain.Interfaces.Repositories;
using ShopERP.Infrastructure.Database;

namespace ShopERP.Infrastructure.Repositories;

public sealed class CustomerRepository : ICustomerRepository
{
    private readonly IConnectionFactory         _factory;
    private readonly ILogger<CustomerRepository> _logger;

    public CustomerRepository(IConnectionFactory factory, ILogger<CustomerRepository> logger)
    {
        _factory = factory;
        _logger  = logger;
    }

    // ── Reads ─────────────────────────────────────────────────────────────────

    public async Task<Customer?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Customers WHERE Id = @id LIMIT 1;";
        cmd.Parameters.AddWithValue("@id", id);
        using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<Customer?> GetByCodeAsync(string code, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Customers WHERE CustomerCode = @code LIMIT 1;";
        cmd.Parameters.AddWithValue("@code", code);
        using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken ct = default)
        => await QueryListAsync("SELECT * FROM Customers ORDER BY FullName;", [], ct);

    public async Task<IReadOnlyList<Customer>> SearchAsync(string query, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT * FROM Customers
            WHERE FullName    LIKE @q
               OR CustomerCode LIKE @q
               OR Phone        LIKE @q
               OR Email        LIKE @q
               OR City         LIKE @q
            ORDER BY FullName;
            """;
        cmd.Parameters.AddWithValue("@q", $"%{query}%");
        var list = new List<Customer>();
        using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(Map(r));
        return list.AsReadOnly();
    }

    public async Task<(IReadOnlyList<Customer> Items, int TotalCount)> GetPagedAsync(
        string searchQuery, int page, int pageSize, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);

        var where = string.IsNullOrWhiteSpace(searchQuery) ? "1=1" : """
            (FullName     LIKE @q OR
             CustomerCode LIKE @q OR
             Phone        LIKE @q OR
             Email        LIKE @q OR
             City         LIKE @q)
            """;

        // Count
        using var countCmd = conn.CreateCommand();
        countCmd.CommandText = $"SELECT COUNT(1) FROM Customers WHERE {where};";
        if (!string.IsNullOrWhiteSpace(searchQuery))
            countCmd.Parameters.AddWithValue("@q", $"%{searchQuery}%");
        var total = Convert.ToInt32(await countCmd.ExecuteScalarAsync(ct));

        // Data
        using var dataCmd = conn.CreateCommand();
        dataCmd.CommandText = $"""
            SELECT * FROM Customers
            WHERE {where}
            ORDER BY FullName
            LIMIT @ps OFFSET @off;
            """;
        if (!string.IsNullOrWhiteSpace(searchQuery))
            dataCmd.Parameters.AddWithValue("@q", $"%{searchQuery}%");
        dataCmd.Parameters.AddWithValue("@ps",  pageSize);
        dataCmd.Parameters.AddWithValue("@off", (page - 1) * pageSize);

        var list = new List<Customer>();
        using var r = await dataCmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(Map(r));

        return (list.AsReadOnly(), total);
    }

    public async Task<CustomerStats> GetStatsAsync(CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);

        static async Task<T> Scalar<T>(SqliteConnection conn, string sql, CancellationToken ct)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            var result = await cmd.ExecuteScalarAsync(ct);
            return (T)Convert.ChangeType(result ?? 0, typeof(T));
        }

        var total   = await Scalar<int>    (conn, "SELECT COUNT(*) FROM Customers;", ct);
        var active  = await Scalar<int>    (conn, "SELECT COUNT(*) FROM Customers WHERE Status='Active';", ct);
        var pending = await Scalar<double> (conn, "SELECT IFNULL(SUM(CurrentBalance),0) FROM Customers WHERE CurrentBalance>0;", ct);
        var newMonth= await Scalar<int>    (conn,
            "SELECT COUNT(*) FROM Customers WHERE strftime('%Y-%m',CreatedAt)=strftime('%Y-%m','now','localtime');", ct);

        return new CustomerStats(total, active, (decimal)pending, newMonth);
    }

    // ── Writes ────────────────────────────────────────────────────────────────

    public async Task<int> CreateAsync(Customer c, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Customers
                (CustomerCode, FullName, Phone, Email, GstNumber, Address, City, State,
                 CreditLimit, CurrentBalance, Status, CreatedAt)
            VALUES
                (@cc, @fn, @ph, @em, @gst, @addr, @city, @state,
                 @cl, @cb, @st, @ca);
            SELECT last_insert_rowid();
            """;
        AddParams(cmd, c);
        cmd.Parameters.AddWithValue("@ca", c.CreatedAt.ToString("O"));
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task<bool> UpdateAsync(Customer c, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE Customers SET
                CustomerCode=@cc, FullName=@fn, Phone=@ph, Email=@em,
                GstNumber=@gst, Address=@addr, City=@city, State=@state,
                CreditLimit=@cl, Status=@st, UpdatedAt=@ua
            WHERE Id=@id;
            """;
        AddParams(cmd, c);
        cmd.Parameters.AddWithValue("@ua", DateTime.UtcNow.ToString("O"));
        cmd.Parameters.AddWithValue("@id", c.Id);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Customers WHERE Id=@id;";
        cmd.Parameters.AddWithValue("@id", id);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<bool> ExistsAsync(string code, int excludeId = 0, CancellationToken ct = default)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM Customers WHERE CustomerCode=@code AND Id<>@ex;";
        cmd.Parameters.AddWithValue("@code", code);
        cmd.Parameters.AddWithValue("@ex",   excludeId);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct)) > 0;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static void AddParams(SqliteCommand cmd, Customer c)
    {
        cmd.Parameters.AddWithValue("@cc",   c.CustomerCode);
        cmd.Parameters.AddWithValue("@fn",   c.FullName);
        cmd.Parameters.AddWithValue("@ph",   (object?)c.Phone    ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@em",   (object?)c.Email    ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@gst",  (object?)c.GstNumber ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@addr", (object?)c.Address  ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@city", (object?)c.City     ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@state",(object?)c.State    ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@cl",   (double)c.CreditLimit);
        cmd.Parameters.AddWithValue("@cb",   (double)c.CurrentBalance);
        cmd.Parameters.AddWithValue("@st",   c.Status);
    }

    private async Task<IReadOnlyList<Customer>> QueryListAsync(
        string sql, SqliteParameter[] parameters, CancellationToken ct)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        if (parameters.Length > 0) cmd.Parameters.AddRange(parameters);
        var list = new List<Customer>();
        using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(Map(r));
        return list.AsReadOnly();
    }

    private static Customer Map(SqliteDataReader r) => new()
    {
        Id             = r.GetInt32(r.GetOrdinal("Id")),
        CustomerCode   = r.IsDBNull(r.GetOrdinal("CustomerCode"))   ? "" : r.GetString(r.GetOrdinal("CustomerCode")),
        FullName       = r.IsDBNull(r.GetOrdinal("FullName"))       ? "" : r.GetString(r.GetOrdinal("FullName")),
        Phone          = r.IsDBNull(r.GetOrdinal("Phone"))          ? null : r.GetString(r.GetOrdinal("Phone")),
        Email          = r.IsDBNull(r.GetOrdinal("Email"))          ? null : r.GetString(r.GetOrdinal("Email")),
        GstNumber      = r.IsDBNull(r.GetOrdinal("GstNumber"))      ? null : r.GetString(r.GetOrdinal("GstNumber")),
        Address        = r.IsDBNull(r.GetOrdinal("Address"))        ? null : r.GetString(r.GetOrdinal("Address")),
        City           = r.IsDBNull(r.GetOrdinal("City"))           ? null : r.GetString(r.GetOrdinal("City")),
        State          = r.IsDBNull(r.GetOrdinal("State"))          ? null : r.GetString(r.GetOrdinal("State")),
        CreditLimit    = r.IsDBNull(r.GetOrdinal("CreditLimit"))    ? 0 : (decimal)r.GetDouble(r.GetOrdinal("CreditLimit")),
        CurrentBalance = r.IsDBNull(r.GetOrdinal("CurrentBalance")) ? 0 : (decimal)r.GetDouble(r.GetOrdinal("CurrentBalance")),
        Status         = r.IsDBNull(r.GetOrdinal("Status"))         ? "Active" : r.GetString(r.GetOrdinal("Status")),
        CreatedAt      = r.IsDBNull(r.GetOrdinal("CreatedAt"))      ? DateTime.UtcNow : DateTime.Parse(r.GetString(r.GetOrdinal("CreatedAt"))),
        UpdatedAt      = r.IsDBNull(r.GetOrdinal("UpdatedAt"))      ? null : DateTime.Parse(r.GetString(r.GetOrdinal("UpdatedAt"))),
    };
}
