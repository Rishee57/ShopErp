# ShopERP - Enterprise ERP Desktop Application

ShopERP is a high-performance, offline-first Enterprise Resource Planning (ERP) desktop application built using **WPF (.NET 8.0)** and **SQLite**. 

The codebase implements **Clean Architecture** combined with the **MVVM (Model-View-ViewModel)** design pattern, keeping core business logic, domain entities, database persistence, and presentation code completely decoupled and testable.

---

## Table of Contents

1. [Architectural Design](#1-architectural-design)
2. [Project Structure](#2-project-structure)
3. [Database Architecture](#3-database-architecture)
4. [Design Patterns & Idioms](#4-design-patterns--idioms)
5. [Coding Conventions](#5-coding-conventions)
6. [Building and Running](#6-building-and-running)

---

## 1. Architectural Design

ShopERP follows the principles of Clean Architecture. Dependencies flow inward: Presentation depends on Application/Shared, Application depends on Domain/Shared, and Infrastructure depends on Domain/Shared. Inner layers define interfaces (contracts) which are implemented by outer layers.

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
    Infra[ShopERP.Infrastructure]:::infra
    Dom[ShopERP.Domain]:::domain
    Sh[ShopERP.Shared]:::shared

    UI --> VM
    VM --> App
    VM --> Sh
    App --> Dom
    App --> Sh
    Infra --> Dom
    Infra --> Sh
```

---

## 2. Project Structure

The codebase is organized into modular projects inside the solution (`ShopERP.slnx`):

| Project                    | Target Framework   | Primary Responsibility                                                   | Key Elements                                                  |
| :------------------------- | :----------------- | :----------------------------------------------------------------------- | :------------------------------------------------------------ |
| **ShopERP**                | `net8.0-windows`    | **Presentation Layer**: WPF Windows, Pages, Controls, resources, startup. | `App.xaml.cs`, `MainWindow.xaml`, custom UserControls.        |
| **ShopERP.ViewModels**     | `net8.0-windows`    | **Application UI Logic**: ViewModels coordinating user UI interactions.  | Bindable properties, command handling, navigation flow.      |
| **ShopERP.Application**    | `net8.0`            | **Use Case / Business Logic**: Services, DTOs, interface contracts.      | `IUserService`, `CustomerService`, DTO definitions.           |
| **ShopERP.Domain**         | `net8.0`            | **Core Domain Entities**: Contains entities, enums, repository contracts. | `User.cs`, `Product.cs`, `IUserRepository.cs`.                |
| **ShopERP.Infrastructure** | `net8.0`            | **Data & External Concerns**: DB initialization, SQLite repos.            | `ConnectionFactory.cs`, `UserRepository.cs`.                  |
| **ShopERP.Shared**         | `net8.0`            | **Cross-Cutting Concerns**: Mvvm helpers, result wrapper, utilities.     | `BaseViewModel.cs`, `Result.cs`, `RelayCommand.cs`.           |
| **ShopERP.Tests**          | `net8.0`            | **Testing Suite**: Unit tests validating services and repositories.      | Unit tests for services and domain rules.                     |

---

## 3. Database Architecture

SQLite is utilized via `Microsoft.Data.Sqlite` as an offline-first, embedded database. The database is initialized and migrated automatically on application startup.

### SQLite Optimization Settings (PRAGMAs)

On database initialization, the following optimizations are executed on the connection to ensure fast, safe, and concurrent operations:

| PRAGMA Command        | Recommended Value | Rationale / Benefit                                                     |
| :-------------------- | :---------------- | :---------------------------------------------------------------------- |
| `PRAGMA journal_mode` | `WAL`             | Enables Write-Ahead Logging for high concurrency (non-blocking reads).  |
| `PRAGMA foreign_keys` | `ON`              | Enforces relational constraints (foreign keys) on all tables.           |
| `PRAGMA synchronous`  | `NORMAL`          | Improves database write speeds significantly while remaining WAL safe.  |
| `PRAGMA cache_size`   | `-65536`          | Allocates a 64MB cache in RAM for database page storage.                |
| `PRAGMA temp_store`   | `MEMORY`          | Stores temporary tables in memory instead of disk.                      |

### Database Schema (Users Table Example)

Standard relational schema representation for credentials and authorization:

```sql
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
```

---

## 4. Design Patterns & Idioms

### MVVM (Model-View-ViewModel)
WPF controls bind to ViewModels which inherit from `BaseViewModel` (implementing `INotifyPropertyChanged`). Actions are handled via `RelayCommand`.

### Dependency Injection
Dependencies are registered in `ServiceCollection` on startup (`App.xaml.cs`) and injected via constructors. This makes all layers mockable and testable.

### Repository Pattern
Hides SQL querying details behind repository interfaces. Services call repository contracts without knowing about `Microsoft.Data.Sqlite` or database connections.

### Result Pattern (`Result<T>`)
Services return `Result` or `Result<T>` rather than throwing domain exceptions. This enables safe error reporting directly to UI components.

---

## 5. Coding Conventions

The codebase adheres to the following naming conventions and design styles:

| Category        | Convention                       | Example                                    |
| :-------------- | :------------------------------- | :----------------------------------------- |
| Interfaces      | `I` prefix + PascalCase noun     | `IUserRepository`, `IBillingService`       |
| Repositories    | Domain noun + `Repository`       | `UserRepository`, `InvoiceRepository`      |
| Services        | Domain noun + `Service`          | `UserService`, `BillingService`            |
| DTOs            | Domain noun + `Dto` suffix       | `UserDto`, `InvoiceDto`                    |
| Create DTOs     | `Create` prefix + noun + `Dto`    | `CreateUserDto`, `CreateInvoiceDto`        |
| ViewModels      | Screen name + `ViewModel`        | `DashboardViewModel`, `BillingViewModel`   |
| SQL parameters  | `@camelCase`                     | `@username`, `@createdAt`                  |
| Private fields  | `_camelCase`                     | `_userRepo`, `_logger`                     |
| Async methods   | `Async` suffix                   | `GetByIdAsync`, `CreateAsync`              |
| Migration files | Zero-padded number + description | `001_CreateUsersTable.sql`                 |

---

## 6. Building and Running

### Prerequisites
* .NET 8.0 SDK or higher
* Visual Studio 2022 (with .NET desktop development workload) or JetBrains Rider

### Build & Run Steps
1. Clone the repository.
2. Open the solution file `ShopERP.slnx`.
3. Restore NuGet dependencies:
   ```bash
   dotnet restore ShopERP.slnx
   ```
4. Build the solution:
   ```bash
   dotnet build ShopERP.slnx
   ```
5. Run the presentation project:
   ```bash
   dotnet run --project ShopERP/ShopERP.csproj
   ```
