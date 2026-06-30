# ShopERP System & Architecture Documentation

This document describes the high-level system architecture, design decisions, database layout, and technical workflows of the **ShopERP** desktop application.

---

## 1. Architectural Overview

ShopERP is designed as a modular, offline-first desktop Enterprise Resource Planning (ERP) application using **WPF (.NET 8.0)** and **SQLite** as its local, high-performance datastore. 

It implements a clean **MVVM (Model-View-ViewModel)** separation of concerns across multiple decoupled projects, ensuring that business logic, data persistence, and the presentation layer remain maintainable and independently testable.

### 🧩 High-Level Layer Diagram

```mermaid
graph TD
    classDef ui fill:#4F46E5,stroke:#312E81,stroke-width:2px,color:#fff;
    classDef app fill:#10B981,stroke:#047857,stroke-width:2px,color:#fff;
    classDef infra fill:#F59E0B,stroke:#D97706,stroke-width:2px,color:#fff;
    classDef domain fill:#EC4899,stroke:#BE185D,stroke-width:2px,color:#fff;
    classDef shared fill:#8B5CF6,stroke:#6D28D9,stroke-width:2px,color:#fff;

    UI[ShopERP Presentation - WPF]:::ui
    VM[ShopERP.ViewModels]:::ui
    App[ShopERP.Application]:::app
    Infra[ShopERP.Infrastructure - Data Access]:::infra
    Dom[ShopERP.Domain]:::domain
    Sh[ShopERP.Shared]:::shared
    DB[(SQLite Local Database - ShopERP.db)]:::infra

    UI --> VM
    VM --> App
    VM --> Sh
    App --> Dom
    App --> Sh
    Infra --> Dom
    Infra --> Sh
    Infra --> DB
```

---

## 2. Project Sub-Systems & Responsibilities

The solution is divided into the following projects (as referenced in `ShopERP.slnx`):

| Project                    | Target Framework        | Primary Responsibility                                                    | Key Elements                                                               |
| :------------------------- | :---------------------  | :-----------------------------------------------------------------------  | :------------------------------------------------------------------------- |
| **ShopERP**                | `net8.0-windows`        | **Presentation Layer**: WPF Windows, Pages, Controls, resources, startup. | `App.xaml.cs`, `MainWindow.xaml`, custom UserControls, `ThemeService`.     |
| **ShopERP.ViewModels**     | `net8.0-windows`        | **Application UI Logic**: ViewModels coordinating user UI interactions.   | Bindable properties, command handling, navigation flow.                    |
| **ShopERP.Application**    | `net8.0-windows7.0`     | **Use Case / Business Logic**: Services, DTOs, interface contracts.       | `IUserService`, `IThemeService`, `CustomerService`, DTO definitions.       |
| **ShopERP.Domain**         | `net8.0`                | **Core Domain Entities**: Contains entities, enums, repository contracts. | `User.cs`, `Product.cs`, `IUserRepository.cs`.                             |
| **ShopERP.Infrastructure** | `net8.0-windows`        | **Data & External Concerns**: DB initialization, SQLite repos.            | `ConnectionFactory.cs`, `UserRepository.cs`.                               |
| **ShopERP.Shared**         | `net8.0-windows`        | **Cross-Cutting Concerns**: Mvvm helpers, result wrapper, preferences.    | `BaseViewModel.cs`, `Result.cs`, `UserPreferencesStore.cs`.                |
| **ShopERP.Tests**          | `net8.0-windows`        | **Testing Suite**: Unit tests validating services and repositories.       | Unit tests for services and domain rules.                                  |

---

## 3. Database Architecture (SQLite)

ShopERP utilizes **SQLite** (`Microsoft.Data.Sqlite` version 8.0.13) as an in-process, offline-first local database. This guarantees ultra-low query latency, immediate responsiveness in low-resource environments, zero external service dependency, and effortless backups (database exists as a single file: `ShopERP.db`).

### 🔑 Local SQLite Best Practices Implemented:
1. **Connection Pooling**: Microsoft.Data.Sqlite automatically handles connection pooling by default, which keeps database file handles active in memory to avoid constant disk open/close penalties.
2. **Streamlined Data Loading**: Rather than relying on heavy memory-consuming adapter components, the data access system utilizes `DataTable.Load(sqliteDataReader)` which consumes records sequentially using forward-only streams.
3. **Robust Disposal Pattern**: Full execution of the `IDisposable` pattern ensures database file locks, command references, and SQLite transaction blocks are immediately released back to the OS.
4. **Parameterization**: All user inputs are bound via `SqliteParameter` using name-value assignments (e.g., `new SqliteParameter(Name, Value ?? DBNull.Value)`), protecting the application against SQL Injection.

### 📊 Core Schema: Users Table
The fundamental system schema includes the `Users` table, designed to support local offline credentials and Role-Based Access Control (RBAC):

```sql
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
);
```

*Note: Dates and timestamps are stored in ISO 8601 string format (`TEXT`), which matches standard SQLite date-time handling practices.*

---

## 4. Key Workflows

### 🚀 A. Application Startup & Database Provisioning

On application startup, the application hooks into the WPF launch event to initialize database files, apply necessary table creations, and authenticate the user before displaying the main window:

```mermaid
sequenceDiagram
    autonumber
    actor User as Desktop User
    participant App as ShopERP.App (App.xaml.cs)
    participant Loc as LocalizationService
    participant Theme as ThemeService
    participant DBInit as DatabaseInitializer
    participant LoginWin as LoginWindow
    participant LoginVM as LoginViewModel
    participant MainWin as MainWindow

    User->>App: Launch Desktop Application
    App->>App: Register Global Exception Handlers
    App->>App: Configure DI (Services, Repos, ViewModels, ThemeService)
    App->>Loc: Initialize Language & Culture Localizations
    App->>Theme: Initialize() — load saved dark/light preference
    Theme->>Theme: Apply MaterialDesign BaseTheme + custom brushes
    App->>DBInit: Trigger SQLite Initialization (InitializeAsync)
    DBInit->>DBInit: Execute WAL + PRAGMAs + 11 Migrations
    DBInit->>DBInit: Seed default admin user (BCrypt hash)
    DBInit-->>App: Database successfully initialized
    App->>LoginWin: Show LoginWindow (BCrypt + Google OAuth)
    User->>LoginWin: Enter credentials or Google Sign-In
    LoginVM->>LoginVM: Authenticate via IUserService/IGoogleAuthService
    LoginVM-->>App: LoginSuccessful event fired
    App->>MainWin: Load MainWindow & Navigate to Dashboard
    App->>LoginWin: Close LoginWindow
```

### 💾 B. Data Query & Transaction Life Cycle

A standard sequence for transactional modifications (such as updating staff, billing, or inventory records) guarantees transactional integrity:

```mermaid
sequenceDiagram
    autonumber
    participant VM as ViewModel
    participant Manager as DataManager
    participant Conn as DataConnection
    participant DB as SQLite Engine

    VM->>Conn: Instantiate DataConnection & Open Connection
    Conn->>DB: Open SQLite Database File
    VM->>Conn: Begin Transaction (BeginTran / BeginTranAsync)
    Conn->>DB: Create SQLite Transaction Lock
    VM->>Manager: Instantiate DataManager with SQL command
    Manager->>Conn: Bind to Transaction & Connection
    VM->>Manager: Bind SqliteParameter inputs
    VM->>Manager: Execute Query (RunActionQuery / RunActionQueryAsync)
    Manager->>DB: Execute Query Statement
    alt Execution Successful
        VM->>Conn: Commit Transaction (CommitTran / CommitTranAsync)
        Conn->>DB: Persist Changes & Release Locks
    else Execution Failed (Exception)
        VM->>Conn: Rollback Transaction (RollbackTran / RollbackTranAsync)
        Conn->>DB: Revert Changes & Release Locks
    end
    VM->>Conn: Dispose Connection & Clean Up Resources
```

---

## 5. Security & Operational Recommendations

For optimal reliability as the ERP grows:
* **Password Security**: ✅ **Implemented** — Passwords are stored using **BCrypt** (work factor 11) with SHA-256 fallback for migration. Hashing is handled by `UserService` in `ShopERP.Application` before storage in the `PasswordHash` field of the `Users` table.
* **Automatic Backup Utility**: ✅ **Implemented** — Backup to Google Drive via `BackupService` + `GoogleDriveBackupService`. Users can configure auto-backup frequency (Daily/Weekly/Monthly) and retention count via the `BackupSettingsPage`.
* **Write-Ahead Logging (WAL)**: ✅ **Implemented** — WAL mode is enabled on every database connection via `PRAGMA journal_mode=WAL;` in `DatabaseInitializer.cs`, along with additional performance PRAGMAs (synchronous=NORMAL, cache_size=-65536, temp_store=MEMORY, mmap_size=268435456).
