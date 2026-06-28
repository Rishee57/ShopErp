# ShopERP — Enterprise Architecture Refactoring Guide

> **Scope**: Full analysis of the current ShopERP codebase, identification of architectural weaknesses, and a complete enterprise-grade refactoring roadmap using Clean Architecture, MVVM, Repository Pattern, and Dependency Injection on WPF .NET 8 + SQLite.

---

## Table of Contents

1. [Current Architecture — Diagnosis](#1-current-architecture--diagnosis)
2. [Problems Found in Current Codebase](#2-problems-found-in-current-codebase)
3. [Recommended Enterprise Architecture](#3-recommended-enterprise-architecture)
4. [Final Solution Folder Structure](#4-final-solution-folder-structure)
5. [Migration Map — What Moves Where](#5-migration-map--what-moves-where)
6. [Repository Pattern Design](#6-repository-pattern-design)
7. [Result\<T\> Wrapper Pattern](#7-resultt-wrapper-pattern)
8. [Database Initialization Flow](#8-database-initialization-flow)
9. [Dependency Injection Setup](#9-dependency-injection-setup)
10. [Application Startup Flow](#10-application-startup-flow)
11. [Example Implementations](#11-example-implementations)
12. [Naming Conventions](#12-naming-conventions)
13. [SQLite Optimization Practices](#13-sqlite-optimization-practices)
14. [Logging with Serilog](#14-logging-with-serilog)
15. [Async & Transaction Best Practices](#15-async--transaction-best-practices)
16. [Future Scaling Roadmap](#16-future-scaling-roadmap)

---

## 1. Current Architecture — Diagnosis

### What Exists Today

```
ShopERP/                    ← WPF Presentation + App startup
ShopERP.ViewModels/         ← ViewModels (also contains NavigationService!)
ShopERP.Services/           ← Localization, SqliteService (stub)
ShopERP.Data/               ← Generic DataManager (raw SQL runner)
ShopERP.Models/             ← 4 domain entities (InvoiceItem, InventoryItem, etc.)
ShopERP.Helpers/            ← BaseViewModel, RelayCommand, converters
ShopERP.Common/             ← Empty (no source files)
```

### Current Dependency Graph

```mermaid
graph LR
    UI[ShopERP - WPF] --> VM[ShopERP.ViewModels]
    UI --> Services[ShopERP.Services]
    VM --> Services
    VM --> Models[ShopERP.Models]
    VM --> Helpers[ShopERP.Helpers]
    Services --> Helpers
    Data[ShopERP.Data] -.->|isolated / not consumed| X((not wired))
```

> **Critical Finding**: `ShopERP.Data` is **completely isolated** — no other project references it.  
> The `DataManager` exists but is never used. ViewModels use **hardcoded mock data**.

---

## 2. Problems Found in Current Codebase

### 🔴 Critical Issues

| # | Problem                                                                        | Location                                | Impact                       |
| :-| :----------------------------------------------------------------------------- | :-------------------------------------- | :--------------------------- |
| 1 | **ViewModels use hardcoded mock data** — no real database calls                | `DashboardViewModel`, `BillingViewModel`| No production functionality  |
| 2 | **ShopERP.Data is completely unreferenced** — dead code island                 | `ShopERP.Data.csproj` has no consumers  | All DB work is orphaned      |
| 3 | **NavigationService is in the ViewModel project**                              | `MainViewModel.cs` line 102             | Violates SRP, wrong layer    |
| 4 | **MainViewModel creates dependencies with `new()`**                            | `MainViewModel` constructor             | Hard-coupled, untestable     |
| 5 | **No Dependency Injection** — services are singletons or `new()`-constructed   | Everywhere                              | Untestable, tightly coupled  |
| 6 | **SkillBuddy namespace leaked into ShopERP project**                           | `DataConnection.cs`, `DataManager.cs`   | Namespace mismatch, tech debt|
| 7 | **DataAccessBase and SkillBuddy.data.General do not exist**                    | `DataConnection.cs` line 5, 9           | Build failure on ShopERP.Data|

### 🟡 Architecture Smells

| #  | Problem                                                       | Location                                                 |
| :--| :-----------------------------------------------------------  | :------------------------------------------------------- |
| 8  | `BaseViewModel` lives in `ShopERP.Helpers`                    | Wrong project — should be in a shared Abstractions layer |
| 9  | `LocalizationService` inherits `BaseViewModel`                | Service layer should not depend on MVVM base class       |
| 10 | `ShopERP.Common` is empty                                     | Unused project generating noise                          |
| 11 | No Repository interfaces                                      | No contract between services and data access             |
| 12 | No DTO layer                                                  | Domain entities are reused everywhere, leaking DB to UI  |
| 13 | `DataManager` uses `SkillBuddy.data.DataBaseManager` namespace| Wrong namespace throughout                               |
| 14 | No error/result handling pattern                              | Services would return raw exceptions into ViewModels     |
| 15 | `SqliteService` is a stub returning `Task.CompletedTask`      | Database never initializes in real builds                |
 
---

## 3. Recommended Enterprise Architecture

### Clean Architecture Layers

```
┌─────────────────────────────────────────────────────────────────┐
│                    PRESENTATION LAYER                           │
│   ShopERP (WPF)  +  ShopERP.ViewModels                          │
│   Views, Controls, DataTemplates, App.xaml, DI Bootstrapper     │
└───────────────────────────┬─────────────────────────────────────┘
                            │ consumes interfaces only
┌───────────────────────────▼─────────────────────────────────────┐
│                    APPLICATION LAYER                            │
│   ShopERP.Application                                           │
│   Interfaces (IUserService, IBillingService...)                 │
│   DTOs (UserDto, InvoiceDto...)                                 │
│   Result<T> pattern                                             │
│   Service implementations (business logic only)                 │  
└───────────────────────────┬─────────────────────────────────────┘
                            │ calls repository interfaces
┌───────────────────────────▼─────────────────────────────────────┐
│                    DOMAIN LAYER                                 │
│   ShopERP.Domain                                                │
│   Domain entities (User, Invoice, Product...)                   │
│   Domain constants and enums                                    │
│   Repository interfaces (IUserRepository...)                    │
└───────────────────────────┬─────────────────────────────────────┘
                            │ implemented by
┌───────────────────────────▼─────────────────────────────────────┐
│                    INFRASTRUCTURE LAYER                         │
│   ShopERP.Infrastructure                                        │
│   Repository implementations (UserRepository...)                │
│   DatabaseInitializer (WAL + schema creation)                   │
│   DbContext / ConnectionFactory                                 │
│   Serilog setup                                                 │
└─────────────────────────────────────────────────────────────────┘
                            │ shared across layers
┌─────────────────────────────────────────────────────────────────┐
│                    CROSS-CUTTING                                │
│   ShopERP.Shared                                                │
│   BaseViewModel, RelayCommand, converters, extensions           │
│   AppConstants, Result<T>                                       │
└─────────────────────────────────────────────────────────────────┘
```

### Dependency Rule (Clean Architecture)
> Inner layers **NEVER** reference outer layers. Outer layers implement interfaces defined in inner layers.

```mermaid
graph TD
    P[ShopERP Presentation] --> APP[ShopERP.Application]
    P --> SH[ShopERP.Shared]
    VM[ShopERP.ViewModels] --> APP
    VM --> SH
    APP --> D[ShopERP.Domain]
    APP --> SH
    INFRA[ShopERP.Infrastructure] --> D
    INFRA --> SH
    D --> SH
    style D fill:#EC4899,stroke:#BE185D,color:#fff
    style APP fill:#10B981,stroke:#047857,color:#fff
    style INFRA fill:#F59E0B,stroke:#D97706,color:#fff
    style P fill:#4F46E5,stroke:#312E81,color:#fff
    style VM fill:#4F46E5,stroke:#312E81,color:#fff
    style SH fill:#8B5CF6,stroke:#6D28D9,color:#fff
```

---

## 4. Final Solution Folder Structure

### Projects in `ShopERP.slnx`

```
ShopERP.sln
│
├── ShopERP/                         ← WPF App (net8.0-windows)
├── ShopERP.ViewModels/              ← MVVM ViewModels (net8.0-windows)
├── ShopERP.Application/             ← [NEW] Services + DTOs + Interfaces
├── ShopERP.Domain/                  ← [RENAME from .Models] Domain Entities + Repo Interfaces
├── ShopERP.Infrastructure/          ← [RENAME from .Data] Repositories + DB Init
└── ShopERP.Shared/                  ← [MERGE .Helpers + .Common] Shared Utilities
```

> **DELETE**: `ShopERP.Services`, `ShopERP.Common`, `ShopERP.Helpers`, `ShopERP.Models`, `ShopERP.Data`  
> These are replaced by the new projects above.

---

### Detailed Folder Layout

```
ShopERP/                                    ← Presentation (WPF)
├── App.xaml / App.xaml.cs                  ← DI container setup, startup
├── MainWindow.xaml / .cs
├── Views/
│   └── Pages/
│       ├── DashboardPage.xaml
│       ├── BillingPage.xaml
│       ├── InventoryPage.xaml
│       ├── CustomersPage.xaml
│       ├── ReportsPage.xaml
│       ├── GstPage.xaml
│       └── SettingsPage.xaml
├── Controls/                               ← Reusable XAML User Controls
├── Resources/                              ← Strings, icons, themes
├── Themes/                                 ← Resource Dictionaries
└── Bootstrap/
    └── ServiceCollectionExtensions.cs      ← DI registrations for Presentation

ShopERP.ViewModels/                         ← Application UI Logic
├── Base/
│   └── PageViewModel.cs                    ← Base class with IsBusy, Error, LoadAsync()
├── Shell/
│   └── MainViewModel.cs                    ← Navigation shell
├── Dashboard/
│   └── DashboardViewModel.cs
├── Billing/
│   ├── BillingViewModel.cs
│   └── InvoiceLineViewModel.cs             ← Per-row binding wrapper
├── Inventory/
│   └── InventoryViewModel.cs
├── Customers/
│   └── CustomersViewModel.cs
├── Settings/
│   └── SettingsViewModel.cs
├── Reports/
│   └── ReportsViewModel.cs
├── Navigation/
│   ├── INavigationService.cs
│   └── NavigationService.cs
└── ShopERP.ViewModels.csproj

ShopERP.Application/                        ← Business Logic / Use Cases
├── Interfaces/
│   ├── IUserService.cs
│   ├── IBillingService.cs
│   ├── IInventoryService.cs
│   ├── ICustomerService.cs
│   ├── IReportService.cs
│   └── ILocalizationService.cs
├── Services/
│   ├── UserService.cs
│   ├── BillingService.cs
│   ├── InventoryService.cs
│   ├── CustomerService.cs
│   └── ReportService.cs
├── DTOs/
│   ├── Users/
│   │   ├── UserDto.cs
│   │   └── CreateUserDto.cs
│   ├── Billing/
│   │   ├── InvoiceDto.cs
│   │   └── InvoiceLineDto.cs
│   ├── Inventory/
│   │   └── ProductDto.cs
│   └── Dashboard/
│       └── DashboardSummaryDto.cs
└── ShopERP.Application.csproj

ShopERP.Domain/                             ← Domain Entities (pure C#)
├── Entities/
│   ├── User.cs
│   ├── Invoice.cs
│   ├── InvoiceLine.cs
│   ├── Product.cs
│   ├── Customer.cs
│   └── Supplier.cs
├── Enums/
│   ├── UserRole.cs
│   ├── InvoiceStatus.cs
│   └── GstCategory.cs
├── Interfaces/
│   ├── Repositories/
│   │   ├── IUserRepository.cs
│   │   ├── IInvoiceRepository.cs
│   │   ├── IProductRepository.cs
│   │   └── ICustomerRepository.cs
│   └── IUnitOfWork.cs                      ← Future UoW support
└── ShopERP.Domain.csproj

ShopERP.Infrastructure/                     ← Data Access (SQLite)
├── Database/
│   ├── ConnectionFactory.cs                ← SqliteConnection factory (WAL enabled)
│   ├── DatabaseInitializer.cs              ← Schema creation on startup
│   └── Migrations/
│       ├── 001_CreateUsersTable.sql
│       ├── 002_CreateProductsTable.sql
│       └── 003_CreateInvoicesTable.sql
├── Repositories/
│   ├── UserRepository.cs
│   ├── InvoiceRepository.cs
│   ├── ProductRepository.cs
│   └── CustomerRepository.cs
├── Bootstrap/
│   └── ServiceCollectionExtensions.cs      ← Infrastructure DI registrations
└── ShopERP.Infrastructure.csproj

ShopERP.Shared/                             ← Cross-cutting utilities
├── Mvvm/
│   ├── BaseViewModel.cs
│   ├── PageViewModel.cs
│   └── RelayCommand.cs
├── Patterns/
│   └── Result.cs                           ← Result<T> wrapper
├── Constants/
│   └── AppConstants.cs
├── Extensions/
│   ├── StringExtensions.cs
│   └── DateTimeExtensions.cs
├── Converters/
│   └── BoolToVisibilityConverter.cs
└── ShopERP.Shared.csproj
```

---

## 5. Migration Map — What Moves Where

### Files to DELETE
| File                                                       | Reason                                                |
| :--------------------------------------------------------- | :---------------------------------------------------- |
| `ShopERP.Common/` (entire project)                         | Empty — no source files exist                         |
| `ShopERP.Data/DatabaseManager/DataManager.cs`              | Replaced by specific repositories                     |
| `ShopERP.Data/DatabaseManager/DataConnection.cs`           | Replaced by `ConnectionFactory.cs`                    |
| `ShopERP.Helpers/Class1.cs`                                | Placeholder file, has no content                      |
| `ShopERP.Services/ISqliteService.cs` + `SqliteService.cs`  | Replaced by `DatabaseInitializer` in Infrastructure   |

### Files to RENAME / MOVE

| Current Location                               |New Location                                            | Reason                   |
| :--------------------------------------------- | :----------------------------------------------------- | :----------------------- |
| `ShopERP.Models/InventoryItem.cs`              | `ShopERP.Domain/Entities/Product.cs`                   | Domain entity            |
| `ShopERP.Models/InvoiceItem.cs`                | `ShopERP.Domain/Entities/InvoiceLine.cs`               | Domain entity            |
| `ShopERP.Models/RecentInvoice.cs`              | `ShopERP.Domain/Entities/Invoice.cs`                   | Domain entity            |
| `ShopERP.Models/LanguageOption.cs`             | `ShopERP.Application/DTOs/LanguageOptionDto.cs`        | Not a domain entity      |
| `ShopERP.Helpers/BaseViewModel.cs`             | `ShopERP.Shared/Mvvm/BaseViewModel.cs`                 | Belongs in shared layer  |
| `ShopERP.Helpers/RelayCommand.cs`              | `ShopERP.Shared/Mvvm/RelayCommand.cs`                  | Belongs in shared layer  |
| `ShopERP.Helpers/BoolToVisibilityConverter.cs` | `ShopERP.Shared/Converters/`                           | Belongs in shared layer  |
| `ShopERP.Services/LocalizationService.cs`      | `ShopERP.Application/Services/LocalizationService.cs`  | Application service      |
| `ShopERP.Services/INavigationService.cs`       | `ShopERP.ViewModels/Navigation/INavigationService.cs`  | ViewModel concern        |
| `MainViewModel.cs` → `NavigationService` class | `ShopERP.ViewModels/Navigation/NavigationService.cs`   | Extract into own file    |

### Namespace Fix (Critical)
Replace ALL occurrences of:
```csharp
// OLD — wrong namespace leftover from SkillBuddy project
namespace SkillBuddy.data.DataBaseManager

// NEW — correct namespace
namespace ShopERP.Infrastructure.Database
```

---

## 6. Repository Pattern Design

### Why Repository Pattern?

The current `DataManager` is a **generic raw SQL executor** — any code anywhere can fire any query. This means:
- No contract defines what database operations are valid per domain
- Business logic and SQL are mixed at call sites
- Testing requires a real database

The Repository Pattern introduces **typed, interface-driven contracts** per aggregate root:

```mermaid
graph LR
    Service[UserService] --> IRepo[IUserRepository]
    IRepo --> Repo[UserRepository]
    Repo --> Factory[ConnectionFactory]
    Factory --> DB[(ShopERP.db)]
    style IRepo fill:#10B981,stroke:#047857,color:#fff
    style Repo fill:#F59E0B,stroke:#D97706,color:#fff
```

### Repository Interface Template

```csharp
// ShopERP.Domain/Interfaces/Repositories/IUserRepository.cs
namespace ShopERP.Domain.Interfaces.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default);
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<User>> GetActiveUsersAsync(CancellationToken ct = default);
    Task<int> CreateAsync(User user, CancellationToken ct = default);
    Task<bool> UpdateAsync(User user, CancellationToken ct = default);
    Task<bool> DeactivateAsync(int id, CancellationToken ct = default);
    Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default);
}
```

---

## 7. Result\<T\> Wrapper Pattern

### Why Result\<T\>?

Without a result pattern, services `throw` exceptions that bubble up to ViewModels and cause application crashes. The `Result<T>` pattern:
- Returns success/failure without exceptions
- Carries error messages consumable by the UI
- Makes async error handling explicit and readable

```csharp
// ShopERP.Shared/Patterns/Result.cs
namespace ShopERP.Shared.Patterns;

public sealed class Result<T>
{
    private Result() { }

    public bool IsSuccess { get; private init; }
    public bool IsFailure => !IsSuccess;
    public T? Value { get; private init; }
    public string Error { get; private init; } = string.Empty;

    public static Result<T> Success(T value) =>
        new() { IsSuccess = true, Value = value };

    public static Result<T> Failure(string error) =>
        new() { IsSuccess = false, Error = error };
}

public sealed class Result
{
    private Result() { }

    public bool IsSuccess { get; private init; }
    public bool IsFailure => !IsSuccess;
    public string Error { get; private init; } = string.Empty;

    public static Result Success() =>
        new() { IsSuccess = true };

    public static Result Failure(string error) =>
        new() { IsSuccess = false, Error = error };
}
```

### Usage in a ViewModel

```csharp
// BillingViewModel.cs
private async Task SaveInvoiceAsync()
{
    IsBusy = true;
    ErrorMessage = string.Empty;

    var result = await _billingService.SaveInvoiceAsync(_currentInvoice);

    if (result.IsFailure)
    {
        ErrorMessage = result.Error;
        IsBusy = false;
        return;
    }

    // success — navigate or show confirmation
    IsBusy = false;
}
```

---

## 8. Database Initialization Flow

### DatabaseInitializer Design

The `DatabaseInitializer` replaces the stub `SqliteService`. It:
1. Opens a connection and enables **WAL mode** for concurrency
2. Runs all migration SQL files in order
3. Is idempotent — safe to run on every startup

```csharp
// ShopERP.Infrastructure/Database/DatabaseInitializer.cs
using Microsoft.Data.Sqlite;

namespace ShopERP.Infrastructure.Database;

public sealed class DatabaseInitializer
{
    private readonly IConnectionFactory _connectionFactory;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(IConnectionFactory connectionFactory, ILogger<DatabaseInitializer> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        _logger.LogInformation("Starting database initialization...");

        using var conn = _connectionFactory.CreateConnection();
        await conn.OpenAsync(ct);

        // Enable WAL mode — improves concurrent reads during writes
        await ExecuteAsync(conn, "PRAGMA journal_mode=WAL;", ct);

        // Enable foreign key enforcement
        await ExecuteAsync(conn, "PRAGMA foreign_keys=ON;", ct);

        // Tune for desktop workloads
        await ExecuteAsync(conn, "PRAGMA synchronous=NORMAL;", ct);
        await ExecuteAsync(conn, "PRAGMA cache_size=-65536;", ct);   // 64MB cache

        // Apply schema migrations
        await ApplyMigrationsAsync(conn, ct);

        _logger.LogInformation("Database initialization complete.");
    }

    private static async Task ApplyMigrationsAsync(SqliteConnection conn, CancellationToken ct)
    {
        // Ensure migration tracking table exists
        await ExecuteAsync(conn, """
            CREATE TABLE IF NOT EXISTS _Migrations (
                Id      INTEGER PRIMARY KEY AUTOINCREMENT,
                Name    TEXT    NOT NULL UNIQUE,
                AppliedAt TEXT  NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            """, ct);

        foreach (var migration in GetMigrations())
        {
            var exists = await MigrationAppliedAsync(conn, migration.Name, ct);
            if (exists) continue;

            await ExecuteAsync(conn, migration.Sql, ct);
            await ExecuteAsync(conn,
                "INSERT INTO _Migrations (Name) VALUES (@name);",
                ct, new SqliteParameter("@name", migration.Name));
        }
    }

    private static async Task<bool> MigrationAppliedAsync(
        SqliteConnection conn, string name, CancellationToken ct)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM _Migrations WHERE Name = @name;";
        cmd.Parameters.AddWithValue("@name", name);
        var result = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt64(result) > 0;
    }

    private static async Task ExecuteAsync(
        SqliteConnection conn, string sql, CancellationToken ct,
        params SqliteParameter[] parameters)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddRange(parameters);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static IEnumerable<(string Name, string Sql)> GetMigrations() =>
    [
        ("001_CreateUsersTable", Sql_001_Users),
        ("002_CreateProductsTable", Sql_002_Products),
        ("003_CreateInvoicesTable", Sql_003_Invoices),
        // ... plus migrations 004-006 for Customers
        ("007_AddGoogleFieldsToUsers", Sql_007_GoogleFields),
        ("008_CreateGoogleAccountsTable", Sql_008_GoogleAccounts),
        ("009_CreateBackupHistoryTable", Sql_009_BackupHistory),
        ("010_CreateBackupSettingsTable", Sql_010_BackupSettings),
        ("011_SeedDefaultAdminUser", Sql_011_SeedAdmin),
    ];

    #region Migration SQL

    private const string Sql_001_Users = """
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
        """;

    private const string Sql_002_Products = """
        CREATE TABLE IF NOT EXISTS Products (
            Id            INTEGER PRIMARY KEY AUTOINCREMENT,
            Sku           TEXT    NOT NULL UNIQUE,
            Name          TEXT    NOT NULL,
            Category      TEXT,
            UnitPrice     REAL    NOT NULL DEFAULT 0,
            GstPercent    REAL    NOT NULL DEFAULT 0,
            CurrentStock  INTEGER NOT NULL DEFAULT 0,
            ReorderLevel  INTEGER NOT NULL DEFAULT 5,
            IsActive      INTEGER NOT NULL DEFAULT 1,
            CreatedAt     TEXT    NOT NULL DEFAULT CURRENT_TIMESTAMP,
            UpdatedAt     TEXT
        );
        """;

    private const string Sql_003_Invoices = """
        CREATE TABLE IF NOT EXISTS Invoices (
            Id           INTEGER PRIMARY KEY AUTOINCREMENT,
            InvoiceNo    TEXT    NOT NULL UNIQUE,
            CustomerId   INTEGER,
            Status       TEXT    NOT NULL DEFAULT 'Draft',
            SubTotal     REAL    NOT NULL DEFAULT 0,
            GstTotal     REAL    NOT NULL DEFAULT 0,
            GrandTotal   REAL    NOT NULL DEFAULT 0,
            Notes        TEXT,
            IssuedAt     TEXT    NOT NULL DEFAULT CURRENT_TIMESTAMP,
            UpdatedAt    TEXT,
            FOREIGN KEY (CustomerId) REFERENCES Customers(Id)
        );

        CREATE TABLE IF NOT EXISTS InvoiceLines (
            Id         INTEGER PRIMARY KEY AUTOINCREMENT,
            InvoiceId  INTEGER NOT NULL,
            ProductId  INTEGER,
            Sku        TEXT,
            Name       TEXT    NOT NULL,
            Qty        INTEGER NOT NULL DEFAULT 1,
            UnitPrice  REAL    NOT NULL DEFAULT 0,
            GstPercent REAL    NOT NULL DEFAULT 0,
            LineTotal  REAL    NOT NULL DEFAULT 0,
            FOREIGN KEY (InvoiceId) REFERENCES Invoices(Id) ON DELETE CASCADE,
            FOREIGN KEY (ProductId) REFERENCES Products(Id)
        );
        """;

    #endregion
}
```

---

## 9. Dependency Injection Setup

### Why DI?

Currently `MainViewModel` does:
```csharp
_navigationService = new NavigationService();  // hard coupling
```

This makes it impossible to:
- Replace `NavigationService` with a test double
- Inject a different implementation per environment
- Control service lifetimes

With DI, all services are registered once and resolved automatically:

### ConnectionFactory

```csharp
// ShopERP.Infrastructure/Database/ConnectionFactory.cs
namespace ShopERP.Infrastructure.Database;

public interface IConnectionFactory
{
    SqliteConnection CreateConnection();
}

public sealed class ConnectionFactory : IConnectionFactory
{
    private readonly string _connectionString;

    public ConnectionFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    public SqliteConnection CreateConnection() =>
        new(_connectionString);
}
```

### Infrastructure DI Extension

```csharp
// ShopERP.Infrastructure/Bootstrap/ServiceCollectionExtensions.cs
using Microsoft.Extensions.DependencyInjection;
using ShopERP.Domain.Interfaces.Repositories;
using ShopERP.Infrastructure.Database;
using ShopERP.Infrastructure.Repositories;

namespace ShopERP.Infrastructure.Bootstrap;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, string connectionString)
    {
        services.AddSingleton<IConnectionFactory>(
            _ => new ConnectionFactory(connectionString));

        services.AddSingleton<DatabaseInitializer>();

        // Repositories — Transient: short-lived, one per operation
        services.AddTransient<IUserRepository, UserRepository>();
        services.AddTransient<IInvoiceRepository, InvoiceRepository>();
        services.AddTransient<IProductRepository, ProductRepository>();
        services.AddTransient<ICustomerRepository, CustomerRepository>();
        services.AddTransient<IGoogleAccountRepository, GoogleAccountRepository>();
        services.AddTransient<IBackupHistoryRepository, BackupHistoryRepository>();
        services.AddTransient<IBackupSettingsRepository, BackupSettingsRepository>();

        return services;
    }
}
```

### Application DI Extension

```csharp
// ShopERP.Application/Bootstrap/ServiceCollectionExtensions.cs
using Microsoft.Extensions.DependencyInjection;
using ShopERP.Application.Interfaces;
using ShopERP.Application.Services;

namespace ShopERP.Application.Bootstrap;

public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddTransient<IUserService, UserService>();
        services.AddTransient<IBillingService, BillingService>();
        services.AddTransient<IInventoryService, InventoryService>();
        services.AddTransient<ICustomerService, CustomerService>();
        services.AddTransient<IGoogleAuthService, GoogleAuthService>();
        services.AddTransient<IGoogleDriveBackupService, GoogleDriveBackupService>();
        services.AddTransient<IBackupService, BackupService>();
        services.AddTransient<IRestoreService, RestoreService>();

        // Localization is Singleton — one shared instance across lifetime
        services.AddSingleton<ILocalizationService, LocalizationService>();
        // Session is Singleton — user context shared across entire app
        services.AddSingleton<ISessionService, SessionService>();

        return services;
    }
}
```

### Presentation DI Extension

```csharp
// ShopERP/Bootstrap/ServiceCollectionExtensions.cs
using Microsoft.Extensions.DependencyInjection;

namespace ShopERP.Bootstrap;

public static class PresentationServiceExtensions
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        // Navigation service — Singleton: shared shell navigation state
        services.AddSingleton<INavigationService, NavigationService>();

        // ViewModels — Transient: created fresh on each navigation
        services.AddTransient<MainViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<BillingViewModel>();
        services.AddTransient<InventoryViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<BackupSettingsViewModel>();

        return services;
    }
}
```

---

## 10. Application Startup Flow

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant App as App.xaml.cs
    participant DI as ServiceCollection
    participant DBInit as DatabaseInitializer
    participant LoginVM as LoginViewModel
    participant LoginWin as LoginWindow
    participant MainVM as MainViewModel
    participant MainWin as MainWindow

    User->>App: Launch .exe
    App->>DI: Configure Logging
    App->>DI: AddInfrastructure("Data Source=ShopERP.db")
    App->>DI: AddApplication()
    App->>DI: AddPresentation()
    App->>DI: Build ServiceProvider
    App->>DBInit: InitializeAsync() — enable WAL, run 11 migrations, seed admin
    DBInit-->>App: Database ready
    App->>LoginVM: Resolve LoginViewModel from DI
    App->>LoginWin: Show LoginWindow { DataContext = LoginVM }
    LoginWin-->>User: Login window shown
    User->>LoginWin: Authenticate (BCrypt or Google OAuth)
    LoginVM-->>App: LoginSuccessful event
    App->>MainVM: Resolve MainViewModel from DI
    App->>MainWin: Show MainWindow { DataContext = MainVM }
    MainVM->>MainVM: Navigate to Dashboard
    App->>LoginWin: Close LoginWindow
    MainWin-->>User: Dashboard shown
```

### App.xaml.cs — Final Bootstrap

```csharp
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using ShopERP.Infrastructure.Bootstrap;
using ShopERP.Application.Bootstrap;
using ShopERP.Bootstrap;
using ShopERP.Infrastructure.Database;

namespace ShopERP;

public partial class App : Application
{
    private IServiceProvider _services = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        const string connectionString = "Data Source=ShopERP.db;Cache=Shared";

        // 1. Configure Serilog
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File("Logs/showerp-.log",
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30)
            .WriteTo.Debug()
            .CreateLogger();

        // 2. Build DI container
        var services = new ServiceCollection();
        services.AddLogging(b => b.AddSerilog());
        services.AddInfrastructure(connectionString);
        services.AddApplication();
        services.AddPresentation();

        _services = services.BuildServiceProvider();

        // 3. Initialize database
        var dbInit = _services.GetRequiredService<DatabaseInitializer>();
        await dbInit.InitializeAsync();

        // 4. Show login window
        var loginVM = _services.GetRequiredService<LoginViewModel>();
        var loginWindow = new LoginWindow { DataContext = loginVM };
        loginVM.LoginSuccessful += (_, _) =>
        {
            var mainWindow = new MainWindow
            {
                DataContext = _services.GetRequiredService<MainViewModel>()
            };
            mainWindow.Show();
            loginWindow.Close();
        };
        loginWindow.Show();

        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
```

---

## 11. Example Implementations

### Domain Entity

```csharp
// ShopERP.Domain/Entities/User.cs
namespace ShopERP.Domain.Entities;

public sealed class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = UserRole.Staff;
    public bool IsActive { get; set; } = true;
    public string? GoogleUserId { get; set; }
    public string? ProfilePictureUrl { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
```

### IUserRepository

```csharp
// ShopERP.Domain/Interfaces/Repositories/IUserRepository.cs
namespace ShopERP.Domain.Interfaces.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default);
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<User>> GetActiveUsersAsync(CancellationToken ct = default);
    Task<int> CreateAsync(User user, CancellationToken ct = default);
    Task<bool> UpdateAsync(User user, CancellationToken ct = default);
    Task<bool> DeactivateAsync(int id, CancellationToken ct = default);
    Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default);
}
```

### UserRepository

```csharp
// ShopERP.Infrastructure/Repositories/UserRepository.cs
using Microsoft.Data.Sqlite;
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
        const string sql = "SELECT * FROM Users WHERE Id = @id LIMIT 1;";

        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@id", id);

        using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? MapUser(reader) : null;
    }

    public async Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default)
    {
        const string sql = """
            SELECT * FROM Users
            WHERE Username = @username AND IsActive = 1
            LIMIT 1;
            """;

        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@username", username);

        using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? MapUser(reader) : null;
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default)
    {
        const string sql = "SELECT * FROM Users ORDER BY FullName;";
        return await QueryUsersAsync(sql, ct);
    }

    public async Task<IReadOnlyList<User>> GetActiveUsersAsync(CancellationToken ct = default)
    {
        const string sql = "SELECT * FROM Users WHERE IsActive = 1 ORDER BY FullName;";
        return await QueryUsersAsync(sql, ct);
    }

    public async Task<int> CreateAsync(User user, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO Users (Username, FullName, Email, Phone, PasswordHash, Role, IsActive, CreatedAt)
            VALUES (@username, @fullName, @email, @phone, @passwordHash, @role, @isActive, @createdAt);
            SELECT last_insert_rowid();
            """;

        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@username", user.Username);
        cmd.Parameters.AddWithValue("@fullName", user.FullName);
        cmd.Parameters.AddWithValue("@email", (object?)user.Email ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@phone", (object?)user.Phone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@passwordHash", user.PasswordHash);
        cmd.Parameters.AddWithValue("@role", user.Role);
        cmd.Parameters.AddWithValue("@isActive", user.IsActive ? 1 : 0);
        cmd.Parameters.AddWithValue("@createdAt", DateTime.UtcNow.ToString("O"));

        var result = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result);
    }

    public async Task<bool> UpdateAsync(User user, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE Users
            SET FullName = @fullName, Email = @email, Phone = @phone,
                Role = @role, IsActive = @isActive, UpdatedAt = @updatedAt
            WHERE Id = @id;
            """;

        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@id", user.Id);
        cmd.Parameters.AddWithValue("@fullName", user.FullName);
        cmd.Parameters.AddWithValue("@email", (object?)user.Email ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@phone", (object?)user.Phone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@role", user.Role);
        cmd.Parameters.AddWithValue("@isActive", user.IsActive ? 1 : 0);
        cmd.Parameters.AddWithValue("@updatedAt", DateTime.UtcNow.ToString("O"));

        var rows = await cmd.ExecuteNonQueryAsync(ct);
        return rows > 0;
    }

    public async Task<bool> DeactivateAsync(int id, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE Users SET IsActive = 0, UpdatedAt = @updatedAt WHERE Id = @id;
            """;

        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@updatedAt", DateTime.UtcNow.ToString("O"));

        var rows = await cmd.ExecuteNonQueryAsync(ct);
        return rows > 0;
    }

    public async Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default)
    {
        const string sql = "SELECT COUNT(1) FROM Users WHERE Username = @username;";

        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@username", username);

        var result = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt64(result) > 0;
    }

    // ─── Private helpers ─────────────────────────────────────────────────────

    private async Task<IReadOnlyList<User>> QueryUsersAsync(string sql, CancellationToken ct)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync(ct);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;

        var users = new List<User>();
        using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            users.Add(MapUser(reader));

        return users.AsReadOnly();
    }

    private static User MapUser(SqliteDataReader r) => new()
    {
        Id           = r.GetInt32(r.GetOrdinal("Id")),
        Username     = r.GetString(r.GetOrdinal("Username")),
        FullName     = r.GetString(r.GetOrdinal("FullName")),
        Email        = r.IsDBNull(r.GetOrdinal("Email")) ? null : r.GetString(r.GetOrdinal("Email")),
        Phone        = r.IsDBNull(r.GetOrdinal("Phone")) ? null : r.GetString(r.GetOrdinal("Phone")),
        PasswordHash = r.GetString(r.GetOrdinal("PasswordHash")),
        Role         = r.GetString(r.GetOrdinal("Role")),
        IsActive     = r.GetInt32(r.GetOrdinal("IsActive")) == 1,
        LastLoginAt  = r.IsDBNull(r.GetOrdinal("LastLoginAt")) ? null : DateTime.Parse(r.GetString(r.GetOrdinal("LastLoginAt"))),
        CreatedAt    = DateTime.Parse(r.GetString(r.GetOrdinal("CreatedAt"))),
        UpdatedAt    = r.IsDBNull(r.GetOrdinal("UpdatedAt")) ? null : DateTime.Parse(r.GetString(r.GetOrdinal("UpdatedAt")))
    };
}
```

### IUserService

```csharp
// ShopERP.Application/Interfaces/IUserService.cs
using ShopERP.Application.DTOs.Users;
using ShopERP.Shared.Patterns;

namespace ShopERP.Application.Interfaces;

public interface IUserService
{
    Task<Result<IReadOnlyList<UserDto>>> GetAllUsersAsync(CancellationToken ct = default);
    Task<Result<UserDto>> GetUserByIdAsync(int id, CancellationToken ct = default);
    Task<Result<UserDto>> AuthenticateAsync(string username, string password, CancellationToken ct = default);
    Task<Result<int>> CreateUserAsync(CreateUserDto dto, CancellationToken ct = default);
    Task<Result> UpdateUserAsync(UserDto dto, CancellationToken ct = default);
    Task<Result> DeactivateUserAsync(int id, CancellationToken ct = default);
}
```

### UserService

```csharp
// ShopERP.Application/Services/UserService.cs
using ShopERP.Application.DTOs.Users;
using ShopERP.Application.Interfaces;
using ShopERP.Domain.Entities;
using ShopERP.Domain.Interfaces.Repositories;
using ShopERP.Shared.Patterns;

namespace ShopERP.Application.Services;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepo;
    private readonly ILogger<UserService> _logger;

    public UserService(IUserRepository userRepo, ILogger<UserService> logger)
    {
        _userRepo = userRepo;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<UserDto>>> GetAllUsersAsync(CancellationToken ct = default)
    {
        try
        {
            var users = await _userRepo.GetAllAsync(ct);
            var dtos = users.Select(MapToDto).ToList().AsReadOnly();
            return Result<IReadOnlyList<UserDto>>.Success(dtos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve all users.");
            return Result<IReadOnlyList<UserDto>>.Failure("Failed to load users. Please try again.");
        }
    }

    public async Task<Result<UserDto>> GetUserByIdAsync(int id, CancellationToken ct = default)
    {
        try
        {
            var user = await _userRepo.GetByIdAsync(id, ct);
            if (user is null)
                return Result<UserDto>.Failure($"User with ID {id} was not found.");

            return Result<UserDto>.Success(MapToDto(user));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get user {UserId}.", id);
            return Result<UserDto>.Failure("Failed to retrieve user.");
        }
    }

    public async Task<Result<UserDto>> AuthenticateAsync(
        string username, string password, CancellationToken ct = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                return Result<UserDto>.Failure("Username and password are required.");

            var user = await _userRepo.GetByUsernameAsync(username.Trim(), ct);

            if (user is null)
                return Result<UserDto>.Failure("Invalid username or password.");

            // TODO: Replace with BCrypt.Verify(password, user.PasswordHash)
            if (!VerifyPassword(password, user.PasswordHash))
                return Result<UserDto>.Failure("Invalid username or password.");

            return Result<UserDto>.Success(MapToDto(user));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Authentication failed for user '{Username}'.", username);
            return Result<UserDto>.Failure("Authentication failed.");
        }
    }

    public async Task<Result<int>> CreateUserAsync(CreateUserDto dto, CancellationToken ct = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.Username))
                return Result<int>.Failure("Username is required.");

            if (await _userRepo.UsernameExistsAsync(dto.Username, ct))
                return Result<int>.Failure($"Username '{dto.Username}' is already taken.");

            var user = new User
            {
                Username     = dto.Username.Trim(),
                FullName     = dto.FullName.Trim(),
                Email        = dto.Email?.Trim(),
                Phone        = dto.Phone?.Trim(),
                PasswordHash = HashPassword(dto.Password),
                Role         = dto.Role,
                IsActive     = true
            };

            var id = await _userRepo.CreateAsync(user, ct);
            _logger.LogInformation("Created user '{Username}' (ID={Id}).", user.Username, id);
            return Result<int>.Success(id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create user '{Username}'.", dto.Username);
            return Result<int>.Failure("Failed to create user.");
        }
    }

    public async Task<Result> UpdateUserAsync(UserDto dto, CancellationToken ct = default)
    {
        try
        {
            var user = new User
            {
                Id       = dto.Id,
                FullName = dto.FullName,
                Email    = dto.Email,
                Phone    = dto.Phone,
                Role     = dto.Role,
                IsActive = dto.IsActive
            };

            var updated = await _userRepo.UpdateAsync(user, ct);
            return updated ? Result.Success() : Result.Failure("User update failed — record not found.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update user {UserId}.", dto.Id);
            return Result.Failure("Failed to update user.");
        }
    }

    public async Task<Result> DeactivateUserAsync(int id, CancellationToken ct = default)
    {
        try
        {
            var deactivated = await _userRepo.DeactivateAsync(id, ct);
            return deactivated ? Result.Success() : Result.Failure("User not found.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to deactivate user {UserId}.", id);
            return Result.Failure("Failed to deactivate user.");
        }
    }

    private static UserDto MapToDto(User u) => new()
    {
        Id       = u.Id,
        Username = u.Username,
        FullName = u.FullName,
        Email    = u.Email,
        Phone    = u.Phone,
        Role     = u.Role,
        IsActive = u.IsActive
    };

    // TODO: Replace with BCrypt.Net-Next or Konscious.Security.Cryptography (Argon2)
    private static string HashPassword(string password) =>
        Convert.ToBase64String(
            System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(password)));

    private static bool VerifyPassword(string input, string hash) =>
        HashPassword(input) == hash;
}
```

### DTOs

```csharp
// ShopERP.Application/DTOs/Users/UserDto.cs
namespace ShopERP.Application.DTOs.Users;

public sealed class UserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

// ShopERP.Application/DTOs/Users/CreateUserDto.cs
public sealed class CreateUserDto
{
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = "Staff";
}
```

---

## 12. Naming Conventions

| Category        | Convention                       | Example                                    |
| :-------------- | :------------------------------- | :----------------------------------------- |
| Interfaces      | `I` prefix + PascalCase noun     | `IUserRepository`, `IBillingService`       |
| Repositories    | Domain noun + `Repository`       | `UserRepository`, `InvoiceRepository`      |
| Services        | Domain noun + `Service`          | `UserService`, `BillingService`            |
| DTOs            | Domain noun + `Dto` suffix       | `UserDto`, `InvoiceDto`                    |
| Create DTOs     | `Create` prefix + noun + `Dto`   | `CreateUserDto`, `CreateInvoiceDto`        |
| ViewModels      | Screen name + `ViewModel`        | `DashboardViewModel`, `BillingViewModel`   |
| SQL parameters  | `@camelCase`                     | `@username`, `@createdAt`                  |
| Private fields  | `_camelCase`                     | `_userRepo`, `_logger`                     |
| Async methods   | `Async` suffix                   | `GetByIdAsync`, `CreateAsync`              |
| Migration files | Zero-padded number + description | `001_CreateUsersTable.sql`                 |

---

## 13. SQLite Optimization Practices

### WAL Mode (Critical)
```sql
PRAGMA journal_mode=WAL;
```
WAL (Write-Ahead Logging) allows **concurrent reads during writes** — essential for dashboard loading while saving data.

### Connection String Settings
```
Data Source=ShopERP.db;Cache=Shared;Mode=ReadWriteCreate
```

### Recommended PRAGMAs on Init
```sql
PRAGMA journal_mode=WAL;       -- Concurrent reads during writes
PRAGMA foreign_keys=ON;        -- Enforce FK constraints
PRAGMA synchronous=NORMAL;     -- Faster, still crash-safe with WAL
PRAGMA cache_size=-65536;      -- 64MB in-memory page cache
PRAGMA temp_store=MEMORY;      -- Temp tables in RAM
PRAGMA mmap_size=268435456;    -- 256MB memory-mapped I/O
```

### Indexing Strategy
```sql
-- Always index foreign key columns
CREATE INDEX IF NOT EXISTS IX_Invoices_CustomerId ON Invoices(CustomerId);

-- Index frequently queried filter columns
CREATE INDEX IF NOT EXISTS IX_Users_Username ON Users(Username);
CREATE INDEX IF NOT EXISTS IX_Products_Sku ON Products(Sku);
CREATE INDEX IF NOT EXISTS IX_Invoices_Status ON Invoices(Status);
```

### Batch Operations
Use transactions for bulk inserts — up to 50x faster:
```csharp
using var conn = _factory.CreateConnection();
await conn.OpenAsync(ct);
using var tran = conn.BeginTransaction();
try
{
    foreach (var item in items)
    {
        // insert commands here
    }
    tran.Commit();
}
catch
{
    tran.Rollback();
    throw;
}
```

---

## 14. Logging with Serilog

### NuGet Packages Required
```xml
<PackageReference Include="Serilog" Version="4.x.x" />
<PackageReference Include="Serilog.Sinks.File" Version="6.x.x" />
<PackageReference Include="Serilog.Sinks.Debug" Version="3.x.x" />
<PackageReference Include="Serilog.Extensions.Logging" Version="8.x.x" />
<PackageReference Include="Microsoft.Extensions.Logging" Version="8.x.x" />
```

### Log Categories
| Category                        | Usage                                                   |
| :------------------------------ | :------------------------------------------------------ |
| `ILogger<UserRepository>`       | Log every DB query result (DEBUG level)                 |
| `ILogger<UserService>`          | Log business rules + errors (INFO/ERROR)                |
| `ILogger<DatabaseInitializer>`  | Log startup migration success/failure                   |
| `ILogger<BillingService>`       | Log invoice save, GST calculation events                |

### Structured Log Examples
```csharp
// Repository — DEBUG
_logger.LogDebug("Executing GetByUsernameAsync for '{Username}'.", username);

// Service — INFO
_logger.LogInformation("Invoice {InvoiceNo} saved for customer {CustomerId}.",
    invoice.InvoiceNo, invoice.CustomerId);

// Error — ERROR
_logger.LogError(ex, "Failed to create user '{Username}'.", dto.Username);
```

---

## 15. Async & Transaction Best Practices

### Always Pass CancellationToken
```csharp
// In ViewModels — use a CancellationTokenSource tied to navigation
private CancellationTokenSource _cts = new();

public async Task LoadAsync()
{
    _cts.Cancel();
    _cts = new CancellationTokenSource();

    var result = await _userService.GetAllUsersAsync(_cts.Token);
    // ...
}
```

### IsBusy Pattern in ViewModels
```csharp
// ShopERP.Shared/Mvvm/PageViewModel.cs
public abstract class PageViewModel : BaseViewModel
{
    private bool _isBusy;
    private string _errorMessage = string.Empty;

    public bool IsBusy
    {
        get => _isBusy;
        protected set => SetProperty(ref _isBusy, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        protected set => SetProperty(ref _errorMessage, value);
    }

    // Called by navigation service when page activates
    public virtual Task LoadAsync(CancellationToken ct = default) => Task.CompletedTask;
}
```

### Transaction Example in Repository
```csharp
public async Task<bool> SaveInvoiceWithLinesAsync(
    Invoice invoice, IEnumerable<InvoiceLine> lines, CancellationToken ct)
{
    using var conn = _factory.CreateConnection();
    await conn.OpenAsync(ct);
    using var tran = conn.BeginTransaction();

    try
    {
        // Insert invoice
        var invoiceId = await InsertInvoiceAsync(conn, invoice, ct);

        // Insert all lines
        foreach (var line in lines)
            await InsertLineAsync(conn, invoiceId, line, ct);

        tran.Commit();
        return true;
    }
    catch (Exception ex)
    {
        tran.Rollback();
        _logger.LogError(ex, "Failed to save invoice {InvoiceNo}.", invoice.InvoiceNo);
        return false;
    }
}
```

---

## 16. Future Scaling Roadmap

### Phase 1 — Foundation (Now)
- [x] Create `ShopERP.Domain`, `ShopERP.Application`, `ShopERP.Infrastructure`, `ShopERP.Shared`
- [x] Fix namespaces (remove all `SkillBuddy` references)
- [x] Wire up DI using `Microsoft.Extensions.DependencyInjection`
- [x] Implement `DatabaseInitializer` with WAL + migrations
- [x] Implement `UserRepository` + `UserService`
- [x] Connect `DashboardViewModel` to real data via `IReportRepository`

### Phase 2 — Core ERP Modules
- [/] `ProductRepository` (completed) + `IInventoryService` (pending) → real inventory grid
- [ ] `InvoiceRepository` + `IBillingService` → save/print real invoices
- [x] `CustomerRepository` + `ICustomerService` → CRM list
- [ ] GST calculation engine in `Application` layer

### Phase 3 — Reports & Analytics
- [ ] `IReportService` with SQLite aggregation queries
- [ ] Export to PDF/Excel using QuestPDF or EPPlus
- [x] Dashboard KPIs from real DB aggregates (via `IReportRepository`)

### Phase 4 — Backup & License
- [ ] Automated SQLite `.db` file backup utility (copy to `Documents/ShopERP/Backups`)
- [ ] License Manager with hardware fingerprint + expiry enforcement
- [ ] Multi-user session tracking via `Users.LastLoginAt`

### Future UnitOfWork Support
```csharp
// ShopERP.Domain/Interfaces/IUnitOfWork.cs
public interface IUnitOfWork : IDisposable
{
    IUserRepository Users { get; }
    IInvoiceRepository Invoices { get; }
    IProductRepository Products { get; }
    Task<int> CommitAsync(CancellationToken ct = default);
    Task RollbackAsync();
}
```

---

> **Summary**: The current ShopERP codebase has a solid WPF MVVM shell but its data layer is orphaned and namespaces are misaligned. The recommended architecture follows Clean Architecture principles — keeping domain entities pure, SQL confined to the Infrastructure project, business logic in Application services, and ViewModels consuming only interface contracts injected via DI. This makes every module independently testable, every data operation mockable, and the application ready for future module expansion without architectural rewrites.
