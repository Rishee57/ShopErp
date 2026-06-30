using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace ShopERP.Infrastructure.Database;

/// <summary>
/// Runs on every startup: enables WAL mode, sets SQLite performance PRAGMAs,
/// and applies schema migrations in order using a _Migrations tracking table.
/// Safe to call repeatedly — each migration is applied at most once.
/// </summary>
public sealed class DatabaseInitializer
{
    private readonly IConnectionFactory _factory;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(IConnectionFactory factory, ILogger<DatabaseInitializer> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        _logger.LogInformation("Database initialization started.");

        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);

        // ── Performance & safety PRAGMAs ─────────────────────────────────────
        await ExecAsync(conn, "PRAGMA journal_mode=WAL;", ct);
        await ExecAsync(conn, "PRAGMA foreign_keys=ON;", ct);
        await ExecAsync(conn, "PRAGMA synchronous=NORMAL;", ct);
        await ExecAsync(conn, "PRAGMA cache_size=-65536;", ct);     // 64 MB
        await ExecAsync(conn, "PRAGMA temp_store=MEMORY;", ct);
        await ExecAsync(conn, "PRAGMA mmap_size=268435456;", ct);   // 256 MB

        // ── Schema migrations ─────────────────────────────────────────────────
        await EnsureMigrationsTableAsync(conn, ct);
        await ApplyMigrationsAsync(conn, ct);

        _logger.LogInformation("Database initialization complete.");
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private async Task ApplyMigrationsAsync(SqliteConnection conn, CancellationToken ct)
    {
        foreach (var (name, sql) in Migrations)
        {
            if (await MigrationAppliedAsync(conn, name, ct))
            {
                _logger.LogDebug("Migration '{Name}' already applied — skipping.", name);
                continue;
            }

            _logger.LogInformation("Applying migration '{Name}'…", name);

            // Microsoft.Data.Sqlite does NOT support multiple statements in one command.
            // Split on ';' and run each statement individually.
            var statements = sql
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(s => !string.IsNullOrWhiteSpace(s));

            foreach (var stmt in statements)
            {
                try
                {
                    await ExecAsync(conn, stmt + ";", ct);
                }
                catch (SqliteException ex) when (
                    // Ignore "duplicate column" errors from ALTER TABLE ADD COLUMN
                    ex.Message.Contains("duplicate column name", StringComparison.OrdinalIgnoreCase) ||
                    ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("Migration '{Name}': skipping already-applied statement: {Stmt}", name, stmt[..Math.Min(80, stmt.Length)]);
                }
            }

            await ExecAsync(conn,
                "INSERT INTO _Migrations (Name) VALUES (@n);", ct,
                new SqliteParameter("@n", name));
            _logger.LogInformation("Migration '{Name}' applied.", name);
        }
    }

    private static async Task EnsureMigrationsTableAsync(SqliteConnection conn, CancellationToken ct)
    {
        await ExecAsync(conn, """
            CREATE TABLE IF NOT EXISTS _Migrations (
                Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                Name      TEXT    NOT NULL UNIQUE,
                AppliedAt TEXT    NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            """, ct);
    }

    private static async Task<bool> MigrationAppliedAsync(
        SqliteConnection conn, string name, CancellationToken ct)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM _Migrations WHERE Name = @n;";
        cmd.Parameters.AddWithValue("@n", name);
        var result = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt64(result) > 0;
    }

    private static async Task ExecAsync(SqliteConnection conn, string sql, CancellationToken ct,
        params SqliteParameter[] parameters)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        if (parameters.Length > 0) cmd.Parameters.AddRange(parameters);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    // ── Migration definitions (applied in declared order) ────────────────────
    private static readonly IReadOnlyList<(string Name, string Sql)> Migrations =
    [
        ("001_CreateUsersTable", """
            CREATE TABLE IF NOT EXISTS Users (
                Id           INTEGER PRIMARY KEY AUTOINCREMENT,
                Username     TEXT    NOT NULL UNIQUE,
                FullName     TEXT    NOT NULL,
                Email        TEXT    UNIQUE,
                Phone        TEXT,
                PasswordHash TEXT    NOT NULL,
                Role         TEXT    NOT NULL DEFAULT 'Staff',
                IsActive     INTEGER NOT NULL DEFAULT 1,
                LastLoginAt  TEXT,
                CreatedAt    TEXT    NOT NULL DEFAULT CURRENT_TIMESTAMP,
                UpdatedAt    TEXT
            );
            CREATE INDEX IF NOT EXISTS IX_Users_Username ON Users(Username);
            """),

        ("002_CreateProductsTable", """
            CREATE TABLE IF NOT EXISTS Products (
                Id           INTEGER PRIMARY KEY AUTOINCREMENT,
                Sku          TEXT    NOT NULL UNIQUE,
                Name         TEXT    NOT NULL,
                Category     TEXT,
                UnitPrice    REAL    NOT NULL DEFAULT 0,
                GstPercent   REAL    NOT NULL DEFAULT 0,
                CurrentStock INTEGER NOT NULL DEFAULT 0,
                ReorderLevel INTEGER NOT NULL DEFAULT 5,
                IsActive     INTEGER NOT NULL DEFAULT 1,
                CreatedAt    TEXT    NOT NULL DEFAULT CURRENT_TIMESTAMP,
                UpdatedAt    TEXT
            );
            CREATE INDEX IF NOT EXISTS IX_Products_Sku ON Products(Sku);
            """),

        ("003_CreateCustomersTable", """
            CREATE TABLE IF NOT EXISTS Customers (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                Name        TEXT    NOT NULL,
                Phone       TEXT,
                Email       TEXT,
                GstNumber   TEXT,
                Address     TEXT,
                CreditLimit REAL    NOT NULL DEFAULT 0,
                IsActive    INTEGER NOT NULL DEFAULT 1,
                CreatedAt   TEXT    NOT NULL DEFAULT CURRENT_TIMESTAMP,
                UpdatedAt   TEXT
            );
            """),

        ("004_CreateInvoicesTable", """
            CREATE TABLE IF NOT EXISTS Invoices (
                Id           INTEGER PRIMARY KEY AUTOINCREMENT,
                InvoiceNo    TEXT    NOT NULL UNIQUE,
                CustomerId   INTEGER,
                CustomerName TEXT    NOT NULL DEFAULT 'Walk-in Customer',
                Status       TEXT    NOT NULL DEFAULT 'Draft',
                SubTotal     REAL    NOT NULL DEFAULT 0,
                GstTotal     REAL    NOT NULL DEFAULT 0,
                GrandTotal   REAL    NOT NULL DEFAULT 0,
                Notes        TEXT,
                IssuedAt     TEXT    NOT NULL DEFAULT CURRENT_TIMESTAMP,
                UpdatedAt    TEXT,
                FOREIGN KEY (CustomerId) REFERENCES Customers(Id)
            );
            CREATE INDEX IF NOT EXISTS IX_Invoices_Status   ON Invoices(Status);
            CREATE INDEX IF NOT EXISTS IX_Invoices_IssuedAt ON Invoices(IssuedAt);
            CREATE INDEX IF NOT EXISTS IX_Invoices_CustomerId ON Invoices(CustomerId);

            CREATE TABLE IF NOT EXISTS InvoiceLines (
                Id         INTEGER PRIMARY KEY AUTOINCREMENT,
                InvoiceId  INTEGER NOT NULL,
                ProductId  INTEGER,
                Sku        TEXT    NOT NULL DEFAULT '',
                Name       TEXT    NOT NULL,
                Qty        INTEGER NOT NULL DEFAULT 1,
                UnitPrice  REAL    NOT NULL DEFAULT 0,
                GstPercent REAL    NOT NULL DEFAULT 0,
                LineTotal  REAL    NOT NULL DEFAULT 0,
                FOREIGN KEY (InvoiceId) REFERENCES Invoices(Id) ON DELETE CASCADE,
                FOREIGN KEY (ProductId) REFERENCES Products(Id)
            );
            CREATE INDEX IF NOT EXISTS IX_InvoiceLines_InvoiceId ON InvoiceLines(InvoiceId);
            """),

        ("005_ExpandCustomersTable", """
            ALTER TABLE Customers ADD COLUMN CustomerCode    TEXT NOT NULL DEFAULT '';
            ALTER TABLE Customers ADD COLUMN FullName        TEXT NOT NULL DEFAULT '';
            ALTER TABLE Customers ADD COLUMN City            TEXT;
            ALTER TABLE Customers ADD COLUMN State           TEXT;
            ALTER TABLE Customers ADD COLUMN CurrentBalance  REAL NOT NULL DEFAULT 0;
            ALTER TABLE Customers ADD COLUMN Status          TEXT NOT NULL DEFAULT 'Active';
            CREATE UNIQUE INDEX IF NOT EXISTS IX_Customers_Code  ON Customers(CustomerCode);
            CREATE INDEX IF NOT EXISTS IX_Customers_Phone ON Customers(Phone);
            CREATE INDEX IF NOT EXISTS IX_Customers_Email ON Customers(Email);
            """),

        // Ensures any columns missed by 005 (due to single-statement bug) are added.
        ("006_EnsureCustomerColumnsMissed", """
            ALTER TABLE Customers ADD COLUMN CustomerCode    TEXT NOT NULL DEFAULT '';
            ALTER TABLE Customers ADD COLUMN FullName        TEXT NOT NULL DEFAULT '';
            ALTER TABLE Customers ADD COLUMN City            TEXT;
            ALTER TABLE Customers ADD COLUMN State           TEXT;
            ALTER TABLE Customers ADD COLUMN CurrentBalance  REAL NOT NULL DEFAULT 0;
            ALTER TABLE Customers ADD COLUMN Status          TEXT NOT NULL DEFAULT 'Active';
            CREATE UNIQUE INDEX IF NOT EXISTS IX_Customers_Code  ON Customers(CustomerCode);
            CREATE INDEX IF NOT EXISTS IX_Customers_Phone ON Customers(Phone);
            CREATE INDEX IF NOT EXISTS IX_Customers_Email ON Customers(Email);
            """),

        // ── Login Module + Google OAuth + Backup migrations ──────────────────

        ("007_ExpandUsersForGoogleOAuth", """
            ALTER TABLE Users ADD COLUMN GoogleUserId      TEXT;
            ALTER TABLE Users ADD COLUMN GoogleEmail       TEXT;
            ALTER TABLE Users ADD COLUMN ProfilePictureUrl TEXT;
            CREATE INDEX IF NOT EXISTS IX_Users_GoogleUserId ON Users(GoogleUserId);
            CREATE INDEX IF NOT EXISTS IX_Users_Email ON Users(Email);
            """),

        ("008_CreateGoogleAccountsTable", """
            CREATE TABLE IF NOT EXISTS GoogleAccounts (
                Id                 INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId             INTEGER NOT NULL,
                GoogleUserId       TEXT    NOT NULL,
                Email              TEXT    NOT NULL,
                FullName           TEXT    NOT NULL,
                ProfilePictureUrl  TEXT,
                RefreshToken       TEXT    NOT NULL,
                ConnectedAt        TEXT    NOT NULL DEFAULT CURRENT_TIMESTAMP,
                LastUsedAt         TEXT,
                IsActive           INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (UserId) REFERENCES Users(Id)
            );
            CREATE UNIQUE INDEX IF NOT EXISTS IX_GoogleAccounts_UserId ON GoogleAccounts(UserId);
            CREATE INDEX IF NOT EXISTS IX_GoogleAccounts_GoogleUserId ON GoogleAccounts(GoogleUserId);
            """),

        ("009_CreateBackupHistoryTable", """
            CREATE TABLE IF NOT EXISTS BackupHistory (
                BackupId          INTEGER PRIMARY KEY AUTOINCREMENT,
                BackupFileName    TEXT    NOT NULL,
                GoogleDriveFileId TEXT,
                BackupDate        TEXT    NOT NULL DEFAULT CURRENT_TIMESTAMP,
                BackupSize        INTEGER NOT NULL DEFAULT 0,
                Status            TEXT    NOT NULL DEFAULT 'InProgress',
                CreatedBy         INTEGER NOT NULL,
                FOREIGN KEY (CreatedBy) REFERENCES Users(Id)
            );
            CREATE INDEX IF NOT EXISTS IX_BackupHistory_CreatedBy ON BackupHistory(CreatedBy);
            CREATE INDEX IF NOT EXISTS IX_BackupHistory_BackupDate ON BackupHistory(BackupDate);
            """),

        ("010_CreateBackupSettingsTable", """
            CREATE TABLE IF NOT EXISTS BackupSettings (
                Id                   INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId               INTEGER NOT NULL UNIQUE,
                AutoBackupEnabled    INTEGER NOT NULL DEFAULT 0,
                BackupFrequency      TEXT    NOT NULL DEFAULT 'Daily',
                RetentionCount       INTEGER NOT NULL DEFAULT 5,
                LastBackupAt         TEXT,
                NextScheduledBackup  TEXT,
                CreatedAt            TEXT    NOT NULL DEFAULT CURRENT_TIMESTAMP,
                UpdatedAt            TEXT,
                FOREIGN KEY (UserId) REFERENCES Users(Id)
            );
            """),

        ("011_SeedDefaultAdminUser", """
            INSERT OR IGNORE INTO Users (Username, FullName, Email, PasswordHash, Role, IsActive, CreatedAt)
            VALUES (
                'admin',
                'System Administrator',
                'admin@shoperp.local',
                '$2a$11$K2x3QdKOIHRVSSPYq0dBOeNi7JM8/OygJ9Dqo8GKfE3cL/XsRKi6y',
                'Admin',
                1,
                CURRENT_TIMESTAMP
            );
            """),

        ("012_AddSecurityQuestionToUsers", """
            ALTER TABLE Users ADD COLUMN SecurityQuestion   TEXT;
            ALTER TABLE Users ADD COLUMN SecurityAnswerHash  TEXT;
            """),
    ];
}
