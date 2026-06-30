# ShopERP — Complete Project Documentation

> **Version**: 1.2 &nbsp;|&nbsp; **Date**: 30 June 2026 &nbsp;|&nbsp; **Author**: Solution Architecture Team  
> **Status**: Living Document — updated with each sprint cycle

---

## Table of Contents

1. [Project Charter](#1-project-charter)
2. [Scope Document](#2-scope-document)
3. [Business Requirements Document (BRD)](#3-business-requirements-document-brd)
4. [Software Requirements Specification (SRS)](#4-software-requirements-specification-srs)
5. [Work Breakdown Structure (WBS)](#5-work-breakdown-structure-wbs)
6. [High-Level Design (HLD)](#6-high-level-design-hld)
7. [Low-Level Design (LLD)](#7-low-level-design-lld)
8. [Database Design](#8-database-design)
9. [API / Service Layer Documentation](#9-api--service-layer-documentation)
10. [Test Cases](#10-test-cases)
11. [Deployment Guide](#11-deployment-guide)
12. [Release Plan](#12-release-plan)
13. [Risk Register](#13-risk-register)
14. [User Manual](#14-user-manual)
15. [Project Status Analysis](#15-project-status-analysis)
16. [Pending Module Tracker](#16-pending-module-tracker)
17. [Jira-Style Project Backlog](#17-jira-style-project-backlog)

---

## 1. Project Charter

### 1.1 Project Identity

| Field               | Value                                                      |
|:---------------------|:-----------------------------------------------------------|
| **Project Name**    | ShopERP — Desktop Enterprise Resource Planning              |
| **Project Sponsor** | ShopERP Solutions Pvt Ltd                                   |
| **Product Owner**   | Internal Development Team                                   |
| **Start Date**      | May 2026                                                    |
| **Target GA**       | Q4 2026 (Phase 1 MVP), Q1 2027 (Phase 2 Enterprise)        |
| **Budget**          | Internal development effort                                 |

### 1.2 Project Objectives

1. Build a **fully offline-capable** desktop ERP application for Indian small-to-medium retail shops
2. Support **GST-compliant billing**, inventory management, customer CRM, and financial reporting
3. Deliver **multi-language** support (English + Bengali) with extensible localization
4. Ensure **zero external dependency** — no internet connection or cloud service required for core operations
5. Provide **enterprise-grade architecture** using Clean Architecture, MVVM, DI, and Repository patterns

### 1.3 Success Criteria

| Criteria                           | Target                              |
|:-----------------------------------|:------------------------------------|
| Build compiles with zero errors    | ✅ Achieved                         |
| Unit test pass rate                | ✅ 100% (9/9 tests passing)         |
| Dashboard loads real data          | ✅ Achieved (SQLite KPIs)           |
| Customer CRUD operational          | ✅ Achieved with pagination & export |
| Login system with auth guard       | ✅ Achieved (BCrypt + Google OAuth) |
| Billing creates invoices           | ⬜ Pending (mock data only)         |
| Full offline operation             | ✅ SQLite, no network required      |
| Google Drive backup system         | ✅ Achieved (backup/restore UI)     |

### 1.4 Stakeholders

| Role              | Responsibility                               |
|:------------------|:---------------------------------------------|
| Product Owner     | Requirements prioritization, acceptance       |
| Solution Architect| Architecture decisions, technical leadership  |
| Developer(s)      | Implementation, testing, CI/CD                |
| End Users         | Shop cashiers, managers, and owners           |

---

## 2. Scope Document

### 2.1 In-Scope

| Category           | Items                                                              |
|:-------------------|:-------------------------------------------------------------------|
| **Core ERP**       | Billing, Inventory, Products, Customers, Suppliers                |
| **Finance**        | GST computation, payment tracking, expense management              |
| **Reporting**      | Daily sales, monthly P&L, stock reports, GST summaries             |
| **Security**       | Login system ✅, Google OAuth ✅, RBAC (Admin/Manager/Cashier/Staff), audit logs |
| **Operations**     | Google Drive backup ✅, restore ✅, license management, barcode scanning |
| **Output**         | PDF invoice export, thermal printer integration                    |
| **Localization**   | English, Bengali — extensible to additional Indian languages       |
| **Platform**       | Windows 10/11 desktop (WPF .NET 8.0)                              |

### 2.2 Out of Scope (v1.x)

| Item                          | Rationale                                            |
|:------------------------------|:-----------------------------------------------------|
| Cloud sync / multi-device     | Offline-first architecture; planned for v2.0+        |
| E-commerce integration        | Desktop-only retail focus                            |
| Manufacturing / BOM module    | Trading/retail vertical only                         |
| Mobile application             | Desktop ERP — mobile planned for Phase 3             |
| Multi-branch / multi-tenancy  | Single-store deployment in v1.x                      |

### 2.3 Constraints

- **Platform**: Windows desktop only (WPF requires Windows)
- **Database**: SQLite — single-file, no server installation required
- **Distribution**: Single-machine deployment; no client-server architecture
- **Connectivity**: Must operate 100% offline; no mandatory internet dependency

### 2.4 Assumptions

1. End users operate Windows 10/11 with .NET 8.0 Desktop Runtime installed
2. Thermal printers support standard ESC/POS commands
3. GST rules follow the current Indian tax framework (CGST/SGST/IGST model)
4. Single-user or low-concurrency usage on a single machine

---

## 3. Business Requirements Document (BRD)

### 3.1 Business Context

Indian small-to-medium retail shops need affordable, reliable ERP software that:
- Works without internet connectivity (common in semi-urban/rural areas)
- Handles GST-compliant invoicing (mandatory since 2017)
- Manages inventory, customers, and suppliers in a single application
- Supports Bengali (বাংলা) and English UI for West Bengal market penetration
- Requires zero IT infrastructure (no database server, no cloud subscription)

### 3.2 Functional Requirements

| BR-ID   | Requirement                                          | Priority  | Module          |
|:--------|:-----------------------------------------------------|:----------|:----------------|
| BR-001  | User authentication with username/password            | Critical  | Auth            |
| BR-002  | Role-based access control (Admin/Manager/Cashier/Staff)| Critical | Auth            |
| BR-003  | Product catalog with SKU, price, GST, and stock       | Critical  | Products        |
| BR-004  | Category management for product grouping              | High      | Products        |
| BR-005  | Customer master with contact, GST, and credit info    | Critical  | Customers       |
| BR-006  | Supplier/vendor profile management                    | High      | Suppliers       |
| BR-007  | Invoice creation with line items and GST calculation  | Critical  | Billing         |
| BR-008  | Invoice printing on thermal and A4 printers           | Critical  | Billing         |
| BR-009  | Payment tracking (Paid/Pending/Partial)               | High      | Payments        |
| BR-010  | Inventory stock-in/stock-out tracking                 | Critical  | Inventory       |
| BR-011  | Low stock alerts based on reorder levels              | High      | Inventory       |
| BR-012  | Daily/monthly sales reports                           | High      | Reports         |
| BR-013  | GST summary and filing-ready export                   | High      | GST             |
| BR-014  | Automated database backup                             | High      | Backup          |
| BR-015  | Expense tracking and categorization                   | Medium    | Expenses        |
| BR-016  | Audit log of all data modifications                   | Medium    | Audit           |
| BR-017  | Barcode scanning for product lookup                   | Medium    | Billing         |
| BR-018  | PDF export for invoices and reports                   | High      | Output          |
| BR-019  | License management with hardware fingerprint          | Low       | License         |
| BR-020  | Multi-language UI (English + Bengali)                 | High      | Localization    |
| BR-021  | Dashboard with KPI cards and recent activity          | High      | Dashboard       |

### 3.3 Non-Functional Requirements

| NFR-ID  | Requirement                      | Target                                |
|:--------|:---------------------------------|:--------------------------------------|
| NFR-001 | Application startup time         | < 3 seconds including DB init         |
| NFR-002 | Invoice save latency             | < 500ms for single invoice            |
| NFR-003 | Search response time             | < 300ms for text searches             |
| NFR-004 | Database size capacity           | 50,000+ invoices without degradation  |
| NFR-005 | Memory footprint                 | < 200 MB RAM at idle                  |
| NFR-006 | Data durability                  | WAL mode — crash-safe writes          |
| NFR-007 | Backup file size                 | Single .db file, < 500 MB typical     |

---

## 4. Software Requirements Specification (SRS)

### 4.1 System Overview

ShopERP is a WPF (.NET 8.0) desktop ERP application using SQLite as its embedded database. It follows Clean Architecture with MVVM pattern, DI, and Repository abstractions.

### 4.2 Technology Stack

| Component             | Technology                              | Version    |
|:----------------------|:----------------------------------------|:-----------|
| **Framework**         | .NET 8.0                                | 8.0.x      |
| **UI Platform**       | WPF (Windows Presentation Foundation)    | —          |
| **UI Components**     | Material Design In XAML Toolkit          | 5.1.0      |
| **Database**          | SQLite (via Microsoft.Data.Sqlite)       | 8.0.13     |
| **DI Container**      | Microsoft.Extensions.DependencyInjection | 8.0.1      |
| **Logging**           | Microsoft.Extensions.Logging + Console   | 8.0.1      |
| **Testing**           | xUnit + Moq                             | 2.9.3 / 4.20.72 |
| **Auth (Password)**   | BCrypt.Net-Next                          | 4.0.3      |
| **Auth (Google)**     | Google.Apis.Auth                         | 1.74.0     |
| **Google Drive**      | Google.Apis.Drive.v3                     | 1.68.0.3587|
| **Google OAuth2**     | Google.Apis.Oauth2.v2                    | 1.74.0.1869|
| **Architecture**      | Clean Architecture + MVVM                | —          |
| **Source Control**     | Git                                     | —          |

### 4.3 Module Specifications

#### 4.3.1 Authentication Module (SRS-AUTH) — ✅ Implemented

| ID         | Requirement                                                    | Status |
|:-----------|:---------------------------------------------------------------|:-------|
| SRS-AUTH-01| Login window with username/password + Google OAuth              | ✅     |
| SRS-AUTH-02| Password stored as BCrypt hash (work factor 11)                 | ✅     |
| SRS-AUTH-03| Session managed via `ISessionService` singleton                 | ✅     |
| SRS-AUTH-04| Roles: Admin, Manager, Cashier, Staff                          | ✅     |
| SRS-AUTH-05| Admin can create/edit/deactivate users                         | ✅     |
| SRS-AUTH-06| Failed login returns generic "Invalid credentials" message      | ✅     |
| SRS-AUTH-07| "Remember Me" persists username across sessions                 | ✅     |
| SRS-AUTH-08| Google Sign-In via OAuth 2.0 Authorization Code Flow           | ✅     |
| SRS-AUTH-09| App shows LoginWindow on startup; MainWindow after auth         | ✅     |

#### 4.3.2 Product Management Module (SRS-PROD)

| ID          | Requirement                                                   |
|:------------|:--------------------------------------------------------------|
| SRS-PROD-01 | CRUD operations on products (SKU, Name, Category, Price, GST) |
| SRS-PROD-02 | SKU must be unique per product                                 |
| SRS-PROD-03 | Product search by name, SKU, or category                       |
| SRS-PROD-04 | Soft-delete (IsActive flag) instead of hard delete             |
| SRS-PROD-05 | Track current stock level and reorder threshold                |
| SRS-PROD-06 | Low stock indicator when CurrentStock ≤ ReorderLevel           |

#### 4.3.3 Customer Management Module (SRS-CUST) — ✅ Implemented

| ID          | Requirement                                                   | Status |
|:------------|:--------------------------------------------------------------|:-------|
| SRS-CUST-01 | CRUD operations on customers                                  | ✅     |
| SRS-CUST-02 | Auto-generated customer code                                  | ✅     |
| SRS-CUST-03 | Server-side paginated listing with search                     | ✅     |
| SRS-CUST-04 | Statistics dashboard (total, active, pending balance, new)     | ✅     |
| SRS-CUST-05 | CSV export of all customer data                               | ✅     |
| SRS-CUST-06 | Soft-deactivation with confirmation dialog                    | ✅     |

#### 4.3.4 Billing Module (SRS-BILL)

| ID          | Requirement                                                   |
|:------------|:--------------------------------------------------------------|
| SRS-BILL-01 | Create invoice with multiple line items                        |
| SRS-BILL-02 | Auto-calculate line totals, subtotal, GST, and grand total     |
| SRS-BILL-03 | Select existing customer or use Walk-in Customer               |
| SRS-BILL-04 | Product lookup by SKU or barcode scan                          |
| SRS-BILL-05 | Invoice status lifecycle: Draft → Confirmed → Paid/Cancelled   |
| SRS-BILL-06 | Save invoice to database with all line items (transactional)   |
| SRS-BILL-07 | Print invoice to thermal (58mm/80mm) or A4 printer             |
| SRS-BILL-08 | Generate PDF export of invoice                                 |

#### 4.3.5 Inventory Module (SRS-INV)

| ID         | Requirement                                                    |
|:-----------|:---------------------------------------------------------------|
| SRS-INV-01 | View all products with current stock levels                     |
| SRS-INV-02 | Stock-in operation (purchase entry)                             |
| SRS-INV-03 | Stock-out triggered automatically on invoice confirmation       |
| SRS-INV-04 | Low stock alerts on dashboard                                   |
| SRS-INV-05 | Stock adjustment with reason tracking                           |

#### 4.3.6 Reports Module (SRS-RPT)

| ID         | Requirement                                                    |
|:-----------|:---------------------------------------------------------------|
| SRS-RPT-01 | Daily sales report with date range filter                       |
| SRS-RPT-02 | Monthly revenue and profit summary                              |
| SRS-RPT-03 | Stock valuation report                                          |
| SRS-RPT-04 | Customer-wise sales report                                      |
| SRS-RPT-05 | GST collection summary (CGST/SGST breakdown)                   |
| SRS-RPT-06 | Export reports to PDF and Excel                                 |

---

## 5. Work Breakdown Structure (WBS)

```mermaid
graph TD
    ERP[ShopERP v1.0] --> P1[Phase 1: MVP]
    ERP --> P2[Phase 2: Core ERP]
    ERP --> P3[Phase 3: Enterprise]
    ERP --> P4[Phase 4: Polish]

    P1 --> P1A[Architecture ✅]
    P1 --> P1B[Auth & Users]
    P1 --> P1C[Product Management]
    P1 --> P1D[Billing Engine]
    P1 --> P1E[Dashboard ✅]

    P2 --> P2A[Inventory Management]
    P2 --> P2B[Supplier Management]
    P2 --> P2C[Payment Tracking]
    P2 --> P2D[Reports Engine]

    P3 --> P3A[GST Module]
    P3 --> P3B[Expense Module]
    P3 --> P3C[Audit Logs]
    P3 --> P3D[Backup System]
    P3 --> P3E[License Manager]

    P4 --> P4A[PDF Export]
    P4 --> P4B[Thermal Printing]
    P4 --> P4C[Barcode Scanner]
    P4 --> P4D[Advanced Analytics]

    style P1A fill:#10B981,color:#fff
    style P1E fill:#10B981,color:#fff
    style P1B fill:#F59E0B,color:#fff
    style P1C fill:#F59E0B,color:#fff
    style P1D fill:#F59E0B,color:#fff
```

---

## 6. High-Level Design (HLD)

### 6.1 Architecture Style

**Clean Architecture** with MVVM (Model-View-ViewModel) UI pattern

### 6.2 Solution Structure

```
ShopERP.slnx
├── ShopERP/                    ← Presentation Layer (WPF)        [net8.0-windows]
├── ShopERP.ViewModels/         ← Application UI Logic (MVVM)     [net8.0-windows]
├── ShopERP.Application/        ← Business Logic / Use Cases      [net8.0-windows7.0]
├── ShopERP.Domain/             ← Core Domain Entities            [net8.0]
├── ShopERP.Infrastructure/     ← Data Access (SQLite)            [net8.0-windows]
├── ShopERP.Shared/             ← Cross-Cutting Utilities         [net8.0-windows]
└── ShopERP.Tests/              ← Unit + Integration Tests        [net8.0-windows]
```

### 6.3 Layer Dependency Rule

```mermaid
graph TD
    P[ShopERP WPF] --> VM[ShopERP.ViewModels]
    P --> APP[ShopERP.Application]
    P --> INFRA[ShopERP.Infrastructure]
    VM --> APP
    VM --> SH[ShopERP.Shared]
    APP --> DOM[ShopERP.Domain]
    APP --> SH
    INFRA --> DOM
    INFRA --> APP
    INFRA --> SH

    style DOM fill:#EC4899,stroke:#BE185D,color:#fff
    style APP fill:#10B981,stroke:#047857,color:#fff
    style INFRA fill:#F59E0B,stroke:#D97706,color:#fff
    style P fill:#4F46E5,stroke:#312E81,color:#fff
    style VM fill:#4F46E5,stroke:#312E81,color:#fff
    style SH fill:#8B5CF6,stroke:#6D28D9,color:#fff
```

> **Dependency Rule**: Inner layers never reference outer layers. Infrastructure implements interfaces defined in Domain.

### 6.4 Key Design Patterns

| Pattern                | Usage                                                  | Location                    |
|:-----------------------|:-------------------------------------------------------|:----------------------------|
| **Repository Pattern** | Abstracts SQLite data access behind interfaces          | Domain (contracts) → Infrastructure (impl) |
| **Result\<T\> Pattern** | Error-safe return values without exceptions             | `ShopERP.Shared/Patterns/Result.cs`         |
| **Dependency Injection**| All services resolved via DI container                 | `App.xaml.cs` + Bootstrap extensions        |
| **MVVM**               | View ↔ ViewModel binding via DataTemplates              | ViewModels project                          |
| **Migration-Based Schema**| Idempotent schema versioning on startup              | `DatabaseInitializer.cs`                    |
| **Singleton Pattern**  | NavigationService, LocalizationService, ThemeService, ConnectionFactory | DI registrations                        |

### 6.5 Application Startup Flow

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant App as App.xaml.cs
    participant DI as ServiceCollection
    participant Loc as LocalizationService
    participant Theme as ThemeService
    participant DBInit as DatabaseInitializer
    participant LoginVM as LoginViewModel
    participant LoginWin as LoginWindow
    participant MainVM as MainViewModel
    participant MainWin as MainWindow

    User->>App: Launch ShopERP.exe
    App->>App: Register global exception handlers
    App->>DI: AddLogging() + AddInfrastructure() + AddApplication()
    App->>DI: Register ViewModels + NavigationService + ThemeService
    App->>DI: BuildServiceProvider()
    App->>Loc: Initialize() — load saved language preference
    App->>Theme: Initialize() — load saved dark/light preference + apply theme
    App->>DBInit: InitializeAsync() — WAL + PRAGMAs + 11 migrations
    DBInit-->>App: Database ready (migrations 001–011 applied)
    App->>LoginVM: Resolve from DI
    App->>LoginWin: new LoginWindow { DataContext = LoginVM }
    LoginWin-->>User: Login window shown
    User->>LoginWin: Enter credentials / Click Google Sign-In
    LoginVM->>LoginVM: AuthenticateAsync() or SignInWithGoogleAsync()
    LoginVM-->>App: LoginSuccessful event fired
    App->>MainVM: Resolve from DI
    App->>MainWin: new MainWindow { DataContext = MainVM }
    MainVM->>MainVM: Navigate("Dashboard")
    App->>LoginWin: Close LoginWindow
    MainWin-->>User: MainWindow shown with Dashboard
```

---

## 7. Low-Level Design (LLD)

### 7.1 Domain Entities

```mermaid
classDiagram
    class User {
        +int Id
        +string Username
        +string FullName
        +string? Email
        +string? Phone
        +string PasswordHash
        +string Role
        +bool IsActive
        +string? GoogleUserId
        +string? ProfilePictureUrl
        +DateTime? LastLoginAt
        +DateTime CreatedAt
        +DateTime? UpdatedAt
    }

    class GoogleAccount {
        +int Id
        +int UserId
        +string GoogleUserId
        +string Email
        +string FullName
        +string? ProfilePictureUrl
        +string? RefreshToken
        +DateTime LinkedAt
        +DateTime? LastUsedAt
    }

    class BackupHistory {
        +int Id
        +int UserId
        +string FileName
        +string? DriveFileId
        +long FileSize
        +string Status
        +DateTime BackupDate
    }

    class BackupSettings {
        +int Id
        +int UserId
        +bool AutoBackupEnabled
        +string BackupFrequency
        +int RetentionCount
        +DateTime? LastBackupAt
        +DateTime? NextScheduledBackup
    }

    class Product {
        +int Id
        +string Sku
        +string Name
        +string? Category
        +decimal UnitPrice
        +decimal GstPercent
        +int CurrentStock
        +int ReorderLevel
        +bool IsActive
        +bool IsLowStock
        +DateTime CreatedAt
        +DateTime? UpdatedAt
    }

    class Customer {
        +int Id
        +string CustomerCode
        +string FullName
        +string? Phone
        +string? Email
        +string? GstNumber
        +string? Address
        +string? City
        +string? State
        +decimal CreditLimit
        +decimal CurrentBalance
        +string Status
        +DateTime CreatedAt
        +DateTime? UpdatedAt
    }

    class Invoice {
        +int Id
        +string InvoiceNo
        +int? CustomerId
        +string CustomerName
        +string Status
        +decimal SubTotal
        +decimal GstTotal
        +decimal GrandTotal
        +string? Notes
        +DateTime IssuedAt
        +List~InvoiceLine~ Lines
    }

    class InvoiceLine {
        +int Id
        +int InvoiceId
        +int? ProductId
        +string Sku
        +string Name
        +int Qty
        +decimal UnitPrice
        +decimal GstPercent
        +decimal LineTotal
    }

    User "1" --> "0..1" GoogleAccount : links
    User "1" --> "*" BackupHistory : owns
    User "1" --> "0..1" BackupSettings : configures
    Invoice "1" --> "*" InvoiceLine : contains
    Invoice --> Customer : references
    InvoiceLine --> Product : references
```

### 7.2 Repository Interfaces

| Repository              | Methods                                                          | Status |
|:------------------------|:-----------------------------------------------------------------|:-------|
| `IUserRepository`       | GetById, GetByUsername, GetByEmail, GetByGoogleUserId, GetAll, GetActive, Create, Update, UpdateLastLogin, Deactivate, UsernameExists | ✅ |
| `IProductRepository`    | GetById, GetBySku, GetAll, GetLowStock, Search, Create, Update, UpdateStock, Deactivate | ✅ |
| `ICustomerRepository`   | GetById, GetPaged, GetAll, GetActive, GetStats, Create, Update, Deactivate, CodeExists | ✅ |
| `IGoogleAccountRepository` | GetByUserId, GetByGoogleUserId, Create, UpdateRefreshToken, UpdateLastUsed, Disconnect | ✅ |
| `IBackupHistoryRepository` | GetByUserId, GetLatest, Create, UpdateStatus                  | ✅ |
| `IBackupSettingsRepository`| GetByUserId, CreateOrUpdate                                   | ✅ |
| `IInvoiceRepository`    | —                                                                | ❌ Missing |
| `IReportRepository`     | GetDashboardKpis, GetRecentInvoices                              | ✅ |

### 7.3 Application Services

| Service                   | Interface              | Status    | Notes                          |
|:--------------------------|:-----------------------|:----------|:-------------------------------|
| `UserService`             | `IUserService`         | ✅ Done   | Full CRUD + BCrypt auth + Google auth |
| `CustomerService`         | `ICustomerService`     | ✅ Done   | Full CRUD + pagination + CSV   |
| `LocalizationService`     | `ILocalizationService` | ✅ Done   | EN + BN, runtime switching     |
| `SessionService`          | `ISessionService`      | ✅ Done   | Singleton — current user session |
| `GoogleAuthService`       | `IGoogleAuthService`   | ✅ Done   | OAuth 2.0 + token management   |
| `GoogleDriveBackupService`| `IGoogleDriveBackupService`| ✅ Done| Upload/download/list/delete backups |
| `BackupService`           | `IBackupService`       | ✅ Done   | DB copy + encrypt + upload + history |
| `RestoreService`          | `IRestoreService`      | ✅ Done   | Download + decrypt + restore   |
| `BillingService`          | `IBillingService`      | ❌ Missing | Invoice save/print logic       |
| `InventoryService`        | `IInventoryService`    | ❌ Missing | Stock management logic         |
| `ReportService`           | `IReportService`       | ❌ Missing | Report generation logic        |
| `ThemeService`            | `IThemeService`        | ✅ Done   | Dark/light mode switching + persistence |

### 7.4 Naming Conventions

| Category        | Convention                       | Example                              |
|:----------------|:---------------------------------|:-------------------------------------|
| Interfaces      | `I` prefix + PascalCase          | `IUserRepository`                    |
| Repositories    | Domain + `Repository`            | `UserRepository`                     |
| Services        | Domain + `Service`               | `CustomerService`                    |
| DTOs            | Domain + `Dto`                   | `UserDto`, `CustomerStatsDto`        |
| ViewModels      | Page + `ViewModel`               | `DashboardViewModel`                 |
| Constants       | Static class + const fields      | `AppConstants.Roles.Admin`           |
| SQL parameters  | `@camelCase`                     | `@username`, `@createdAt`            |
| Private fields  | `_camelCase`                     | `_userRepo`, `_logger`               |
| Async methods   | `Async` suffix                   | `GetByIdAsync`, `CreateAsync`        |

---

## 8. Database Design

### 8.1 DBMS

**SQLite 3** via `Microsoft.Data.Sqlite 8.0.13` — single-file embedded database (`ShopERP.db`)

### 8.2 Connection Configuration

```
Data Source=ShopERP.db;Cache=Shared;Mode=ReadWriteCreate
```

### 8.3 Performance PRAGMAs (Applied on Startup)

```sql
PRAGMA journal_mode=WAL;         -- Concurrent reads during writes
PRAGMA foreign_keys=ON;          -- Enforce FK constraints
PRAGMA synchronous=NORMAL;       -- Faster, still crash-safe with WAL
PRAGMA cache_size=-65536;        -- 64 MB in-memory page cache
PRAGMA temp_store=MEMORY;        -- Temp tables in RAM
PRAGMA mmap_size=268435456;      -- 256 MB memory-mapped I/O
```

### 8.4 Schema — Entity-Relationship Diagram

```mermaid
erDiagram
    Users {
        INTEGER Id PK
        TEXT Username UK
        TEXT FullName
        TEXT Email UK
        TEXT Phone
        TEXT PasswordHash
        TEXT Role
        INTEGER IsActive
        TEXT LastLoginAt
        TEXT CreatedAt
        TEXT UpdatedAt
    }

    Products {
        INTEGER Id PK
        TEXT Sku UK
        TEXT Name
        TEXT Category
        REAL UnitPrice
        REAL GstPercent
        INTEGER CurrentStock
        INTEGER ReorderLevel
        INTEGER IsActive
        TEXT CreatedAt
        TEXT UpdatedAt
    }

    Customers {
        INTEGER Id PK
        TEXT CustomerCode UK
        TEXT FullName
        TEXT Phone
        TEXT Email
        TEXT GstNumber
        TEXT Address
        TEXT City
        TEXT State
        REAL CreditLimit
        REAL CurrentBalance
        TEXT Status
        TEXT CreatedAt
        TEXT UpdatedAt
    }

    Invoices {
        INTEGER Id PK
        TEXT InvoiceNo UK
        INTEGER CustomerId FK
        TEXT CustomerName
        TEXT Status
        REAL SubTotal
        REAL GstTotal
        REAL GrandTotal
        TEXT Notes
        TEXT IssuedAt
        TEXT UpdatedAt
    }

    InvoiceLines {
        INTEGER Id PK
        INTEGER InvoiceId FK
        INTEGER ProductId FK
        TEXT Sku
        TEXT Name
        INTEGER Qty
        REAL UnitPrice
        REAL GstPercent
        REAL LineTotal
    }

    _Migrations {
        INTEGER Id PK
        TEXT Name UK
        TEXT AppliedAt
    }

    Customers ||--o{ Invoices : "has"
    Invoices ||--|{ InvoiceLines : "contains"
    Products ||--o{ InvoiceLines : "referenced by"
```

### 8.5 Migration History

| Migration ID | Name                          | Schema Changes                         |
|:-------------|:------------------------------|:---------------------------------------|
| 001          | CreateUsersTable              | Users table + IX_Users_Username        |
| 002          | CreateProductsTable           | Products table + IX_Products_Sku       |
| 003          | CreateCustomersTable          | Customers (initial slim schema)        |
| 004          | CreateInvoicesTable           | Invoices + InvoiceLines + 3 indexes    |
| 005          | ExpandCustomersTable          | +CustomerCode, FullName, City, State, CurrentBalance, Status + indexes |
| 006          | EnsureCustomerColumnsMissed   | Safety re-run of 005 columns (handled via duplicate-column catch) |
| 007          | AddGoogleFieldsToUsers        | +GoogleUserId, +ProfilePictureUrl on Users table |
| 008          | CreateGoogleAccountsTable     | GoogleAccounts table + FK to Users     |
| 009          | CreateBackupHistoryTable      | BackupHistory table + FK to Users      |
| 010          | CreateBackupSettingsTable     | BackupSettings table + FK to Users     |
| 011          | SeedDefaultAdminUser          | INSERT admin/admin123 (BCrypt hash)    |

### 8.6 Tables Needed But Not Yet Created

| Table             | Purpose                                      | Phase   |
|:------------------|:---------------------------------------------|:--------|
| `Suppliers`       | Vendor master data                           | Phase 2 |
| `Payments`        | Payment records against invoices             | Phase 2 |
| `Expenses`        | Expense tracking with categories             | Phase 3 |
| `Categories`      | Product category master                      | Phase 1 |
| `AuditLogs`       | Record of all data modifications             | Phase 3 |
| `Settings`        | App configuration key-value store            | Phase 2 |
| `Licenses`        | License key storage and validation           | Phase 4 |
| `StockMovements`  | Stock-in/out audit trail                     | Phase 2 |

---

## 9. API / Service Layer Documentation

> ShopERP is a desktop application — there is no HTTP API. This section documents the **internal service interfaces** that ViewModels consume via DI.

### 9.1 IUserService

| Method                   | Signature                                                          | Description              |
|:-------------------------|:-------------------------------------------------------------------|:-------------------------|
| `GetAllUsersAsync`       | `Task<Result<IReadOnlyList<UserDto>>>(...)`                        | List all users           |
| `GetUserByIdAsync`       | `Task<Result<UserDto>>(int id, ...)`                               | Get user by ID           |
| `AuthenticateAsync`      | `Task<Result<UserDto>>(string username, string password, ...)`     | Validate credentials (BCrypt + SHA-256 fallback) |
| `CreateUserAsync`        | `Task<Result<int>>(CreateUserDto dto, ...)`                        | Create new user          |
| `UpdateUserAsync`        | `Task<Result>(UserDto dto, ...)`                                   | Update user profile      |
| `DeactivateUserAsync`    | `Task<Result>(int id, ...)`                                       | Soft-deactivate user     |

### 9.2 IGoogleAuthService

| Method                         | Signature                                                        | Description                           |
|:-------------------------------|:-----------------------------------------------------------------|:--------------------------------------|
| `SignInWithGoogleAsync`        | `Task<Result<UserDto>>(CancellationToken ct)`                    | OAuth sign-in, auto-creates/links user|
| `DisconnectGoogleAccountAsync` | `Task<Result>(int userId, CancellationToken ct)`                 | Disconnect Google account             |
| `GetAccessTokenAsync`          | `Task<Result<string>>(int userId, CancellationToken ct)`         | Get valid access token (refresh if needed) |
| `IsGoogleAccountConnectedAsync`| `Task<bool>(int userId, CancellationToken ct)`                   | Check if user has Google linked        |
| `GetConnectedAccountInfoAsync` | `Task<Result<GoogleUserInfoDto>>(int userId, CancellationToken ct)` | Get Google profile info            |

### 9.3 IBackupService

| Method              | Signature                                                                | Description                   |
|:--------------------|:-------------------------------------------------------------------------|:------------------------------|
| `BackupNowAsync`    | `Task<Result>(int userId, IProgress<double>?, CancellationToken ct)`     | Create and upload backup      |
| `GetSettingsAsync`  | `Task<Result<BackupSettingsDto>>(int userId, CancellationToken ct)`      | Get user's backup settings    |
| `UpdateSettingsAsync`| `Task<Result>(int userId, BackupSettingsDto, CancellationToken ct)`     | Save backup settings          |
| `GetHistoryAsync`   | `Task<Result<IReadOnlyList<BackupFileInfoDto>>>(int userId, CancellationToken ct)` | List backup history |

### 9.4 IRestoreService

| Method                   | Signature                                                                | Description                   |
|:-------------------------|:-------------------------------------------------------------------------|:------------------------------|
| `RestoreFromBackupAsync` | `Task<Result>(string driveFileId, int userId, IProgress<double>?, CancellationToken ct)` | Download and restore backup |
| `GetAvailableBackupsAsync`| `Task<Result<IReadOnlyList<BackupFileInfoDto>>>(int userId, CancellationToken ct)` | List available backups |

### 9.5 ISessionService

| Method/Property   | Signature                                    | Description                              |
|:------------------|:---------------------------------------------|:-----------------------------------------|
| `CurrentUser`     | `UserDto?` (property)                        | The currently logged-in user             |
| `SetCurrentUser`  | `void SetCurrentUser(UserDto user)`          | Set user after successful auth           |
| `ClearSession`    | `void ClearSession()`                        | Logout — clear session                   |
| `IsLoggedIn`      | `bool` (property)                            | Whether a user is authenticated          |
| `CurrentUserId`   | `int` (default interface property)           | Convenience — returns 0 if not logged in |

### 9.6 ICustomerService

| Method              | Signature                                                                | Description                   |
|:--------------------|:-------------------------------------------------------------------------|:------------------------------|
| `GetByIdAsync`      | `Task<CustomerDto?>(int id, ...)`                                        | Get customer by ID            |
| `GetAllAsync`       | `Task<IReadOnlyList<CustomerDto>>(...)`                                  | List all customers            |
| `GetPagedAsync`     | `Task<(IReadOnlyList<CustomerDto>, int)>(string search, int page, ...)`  | Paginated search              |
| `GetStatsAsync`     | `Task<CustomerStatsDto>(...)`                                            | Dashboard statistics          |
| `CreateAsync`       | `Task<(bool, string, int)>(CreateCustomerDto, ...)`                      | Create customer               |
| `UpdateAsync`       | `Task<(bool, string)>(UpdateCustomerDto, ...)`                           | Update customer               |
| `DeactivateAsync`   | `Task<(bool, string)>(int id, ...)`                                      | Soft-deactivate               |
| `ExportToCsvAsync`  | `Task<string>(...)`                                                      | Generate CSV export string    |

### 9.7 IReportRepository

| Method                  | Signature                                         | Description                  |
|:------------------------|:--------------------------------------------------|:-----------------------------|
| `GetDashboardKpisAsync` | `Task<DashboardKpis>()`                           | Today/month sales, pending, low stock |
| `GetRecentInvoicesAsync`| `Task<IReadOnlyCollection<Invoice>>(int take = 10)`| Latest N invoices            |

### 9.8 ILocalizationService

| Method          | Signature                                    | Description                              |
|:----------------|:---------------------------------------------|:-----------------------------------------|
| `this[key]`     | `string` (indexer)                           | Get localized string by resource key     |
| `Initialize`    | `void Initialize()`                          | Load saved language preference           |
| `SetCulture`    | `void SetCulture(string? code, bool persist)`| Switch language at runtime               |
| `CurrentCulture`| `CultureInfo` (property)                     | Currently active culture                 |

### 9.9 IThemeService

| Method/Property   | Signature                                    | Description                              |
|:------------------|:---------------------------------------------|:-----------------------------------------|
| `IsDarkMode`      | `bool` (property)                            | Whether dark mode is currently active    |
| `Initialize`      | `void Initialize()`                          | Load saved theme preference and apply    |
| `SetDarkMode`     | `void SetDarkMode(bool isDark, bool shouldPersist = true)` | Switch theme at runtime + optionally persist |

### 9.10 IProductService

| Method              | Signature                                                                | Description                   |
|:--------------------|:-------------------------------------------------------------------------|:------------------------------|
| `GetByIdAsync`      | `Task<ProductDto?>(int id, ...)`                                         | Get product by ID             |
| `GetAllAsync`       | `Task<IReadOnlyList<ProductDto>>(...)`                                   | List all active products      |
| `GetPagedAsync`     | `Task<(IReadOnlyList<ProductDto>, int)>(string search, int page, ...)`   | Paginated search              |
| `GetStatsAsync`     | `Task<ProductStatsDto>(...)`                                             | Dashboard statistics          |
| `CreateAsync`       | `Task<(bool, string, int)>(CreateProductDto, ...)`                       | Create product                |
| `UpdateAsync`       | `Task<(bool, string)>(UpdateProductDto, ...)`                            | Update product                |
| `DeactivateAsync`   | `Task<(bool, string)>(int id, ...)`                                      | Soft-deactivate               |
| `ExportToCsvAsync`  | `Task<string>(...)`                                                      | Generate CSV export string    |

---

## 10. Test Cases

### 10.1 Existing Automated Tests (9 passing)

| Test Class             | Test Method                                          | Type        | Status |
|:-----------------------|:-----------------------------------------------------|:------------|:-------|
| `UserServiceTests`     | GetAllUsersAsync_ReturnsSuccess_WhenUsersExist        | Unit        | ✅     |
| `UserServiceTests`     | GetAllUsersAsync_ReturnsFailure_WhenRepositoryThrows  | Unit        | ✅     |
| `UserServiceTests`     | CreateUserAsync_ReturnsFailure_WhenUsernameIsEmpty    | Unit        | ✅     |
| `UserServiceTests`     | CreateUserAsync_ReturnsFailure_WhenUsernameAlreadyTaken| Unit       | ✅     |
| `UserServiceTests`     | AuthenticateAsync_ReturnsFailure_WhenUserNotFound     | Unit        | ✅     |
| `UserServiceTests`     | DeactivateUserAsync_ReturnsSuccess_WhenUserExists     | Unit        | ✅     |
| `UserRepositoryTests`  | CreateAsync_ShouldInsertUser_AndReturnId              | Integration | ✅     |
| `UserRepositoryTests`  | GetByUsernameAsync_ShouldReturnNull_WhenNotExist      | Integration | ✅     |
| `UserRepositoryTests`  | UsernameExistsAsync_ShouldReturnFalse_WhenNotInDb     | Integration | ✅     |

### 10.2 Test Cases Needed

| Priority | Module     | Test Case Description                                        | Type        |
|:---------|:-----------|:-------------------------------------------------------------|:------------|
| Critical | Billing    | Invoice save with line items persists all data correctly      | Integration |
| Critical | Billing    | GST calculation matches expected totals                       | Unit        |
| Critical | Billing    | Invoice status transitions follow valid lifecycle             | Unit        |
| Critical | Auth       | Login with correct credentials returns UserDto                | Unit        |
| Critical | Auth       | Login with wrong password returns failure                     | Unit        |
| High     | Products   | CreateProduct with duplicate SKU returns error                | Unit        |
| High     | Products   | UpdateStock correctly adjusts CurrentStock                    | Integration |
| High     | Inventory  | Low stock query returns only products ≤ reorder level         | Integration |
| High     | Customers  | Paged search returns correct page and total count             | Integration |
| Medium   | Reports    | Daily sales KPI matches sum of today's invoices               | Integration |
| Medium   | Reports    | Monthly sales aggregation is accurate                         | Integration |
| Low      | Settings   | Language switch persists to user-preferences.json             | Integration |

---

## 11. Deployment Guide

### 11.1 Prerequisites

| Requirement                    | Version                |
|:-------------------------------|:-----------------------|
| OS                             | Windows 10/11 (x64)   |
| .NET Desktop Runtime           | 8.0.x                 |
| Disk Space                     | ~100 MB (app + DB)    |
| RAM                            | 4 GB minimum          |

### 11.2 Build & Publish

```powershell
# 1. Build release
dotnet publish ShopERP/ShopERP.csproj -c Release -r win-x64 --self-contained true -o ./publish

# 2. Output structure
./publish/
├── ShopERP.UI.exe          ← Main executable
├── ShopERP.db              ← Created on first launch
├── Logs/                   ← Created on first launch
└── [runtime DLLs]
```

### 11.3 Installation Steps

1. Copy the `publish/` folder to the target machine (e.g., `C:\ShopERP\`)
2. Create a desktop shortcut to `ShopERP.UI.exe`
3. Launch the application — database is auto-created on first run
4. Default admin account must be seeded (see Section 8.6)

### 11.4 Configuration

| Setting            | Location                                                  | Description               |
|:-------------------|:----------------------------------------------------------|:--------------------------|
| Database path      | `AppConstants.cs` → `ShopERP.db`                          | Relative to exe directory |
| Connection string  | `Data Source=ShopERP.db;Cache=Shared;Mode=ReadWriteCreate` | In `AppConstants.cs`      |
| Language preference| `%LOCALAPPDATA%/ShopERP/user-preferences.json`             | Persisted per user        |
| Theme preference   | `%LOCALAPPDATA%/ShopERP/user-preferences.json`             | Dark/light mode setting   |
| Log output         | `./Logs/startup.log`                                       | Rolling log files         |

### 11.5 Backup & Restore

```powershell
# Backup — copy the single database file
Copy-Item "ShopERP.db" "D:\ERPBackups\ShopERP_$(Get-Date -Format yyyyMMdd_HHmmss).db"

# Restore — replace the database file (app must be closed)
Copy-Item "D:\ERPBackups\ShopERP_20260621.db" "ShopERP.db" -Force
```

---

## 12. Release Plan

### Release Timeline

| Release       | Version  | Target Date  | Content                                              |
|:--------------|:---------|:-------------|:-----------------------------------------------------|
| **Alpha 1**   | v0.1.0   | ✅ Done       | Architecture, DI, SQLite, Dashboard, Customer CRUD   |
| **Alpha 2**   | v0.2.0   | Jul 2026     | Login, User Mgmt, Product CRUD, Category             |
| **Alpha 3**   | v0.3.0   | Aug 2026     | Billing engine, Invoice save/print, Payment tracking  |
| **Beta 1**    | v0.5.0   | Sep 2026     | Inventory, Supplier, Reports, GST                    |
| **RC 1**      | v0.9.0   | Oct 2026     | Backup, Audit, PDF, Thermal Print, Barcode           |
| **GA**        | v1.0.0   | Nov 2026     | License Mgmt, Polish, Documentation, Installer       |

### Release Criteria

| Gate         | Criteria                                                 |
|:-------------|:---------------------------------------------------------|
| Alpha        | Core feature works end-to-end with real SQLite data       |
| Beta         | All Phase 1+2 features functional, 80%+ test coverage    |
| RC           | No Critical/High bugs, all features code-complete         |
| GA           | Zero known Critical bugs, documentation complete          |

---

## 13. Risk Register

| Risk ID | Risk                                      | Probability | Impact   | Mitigation                                              | Status  |
|:--------|:------------------------------------------|:------------|:---------|:--------------------------------------------------------|:--------|
| R-001   | SQLite concurrency limits under heavy load | Low         | Medium   | WAL mode enabled; single-user desktop usage assumed      | Mitigated |
| R-002   | SHA-256 password hashing is not secure      | —           | —        | ✅ Upgraded to BCrypt (work factor 11) with SHA-256 fallback | **Resolved** |
| R-003   | No login screen — app opens directly        | —           | —        | ✅ LoginWindow shows on startup; MainWindow after auth    | **Resolved** |
| R-004   | BillingViewModel uses hardcoded mock data   | High        | Critical | Blocks revenue-generating feature; priority for Alpha 3  | Open    |
| R-005   | No automated backup mechanism               | —           | —        | ✅ Google Drive backup/restore with BackupSettingsPage    | **Resolved** |
| R-006   | InventoryViewModel uses hardcoded mock data | Medium      | High     | Must wire to ProductRepository before Beta               | Open    |
| R-007   | No audit trail for data changes             | Medium      | Medium   | AuditLog table planned for Phase 3                       | Open    |
| R-008   | SkillBuddy namespace in legacy Data project | Low         | Low      | Legacy project commented out; does not affect build       | Mitigated |
| R-009   | No Windows installer / setup wizard         | Medium      | Medium   | Manual folder copy for now; WiX/MSIX planned for GA      | Open    |
| R-010   | ReportsViewModel returns hardcoded strings  | Medium      | Medium   | Must wire to ReportRepository/Service before Beta        | Open    |

---

## 14. User Manual

### 14.1 Launching the Application

1. Double-click **ShopERP.UI.exe** from the installation folder
2. The application initializes the database automatically on first launch
3. The **Login Window** appears — enter credentials or use Google Sign-In
4. Default admin account: username `admin`, password `admin123`
5. On successful login, the **Dashboard** page loads as the home screen

### 14.2 Navigation

The **sidebar** on the left provides access to all modules:

| Menu Item  | Icon           | Function                                           |
|:-----------|:---------------|:---------------------------------------------------|
| Dashboard  | 📊             | KPI cards, sales trend, recent invoices             |
| Billing    | 🧾             | Create and manage invoices                          |
| Products   | 📦             | Product catalog (coming soon)                       |
| Inventory  | 🏭             | Stock levels and reorder management                 |
| Customers  | 👥             | Customer CRM with full CRUD                         |
| Suppliers  | 🚛             | Vendor management (coming soon)                     |
| Reports    | 📈             | Sales and financial reports                         |
| GST        | 📄             | GST rates and filing (coming soon)                  |
| Settings   | ⚙️             | Language, theme, backup configuration               |
| License    | 🔑             | License activation and device info                  |

**Sidebar collapse**: Click the **☰** hamburger icon in the header to toggle between expanded and icon-only modes.

### 14.3 Dashboard

The Dashboard displays four real-time KPI cards:
- **Today's Sales** — sum of today's invoice grand totals
- **Monthly Sales** — current month's total revenue
- **Pending Payments** — total of unpaid invoices
- **Low Stock** — count of products at or below reorder level

Below the cards: a **Recent Invoices** grid showing the latest 10 invoices.

### 14.4 Customer Management

1. Navigate to **Customers** in the sidebar
2. **Add Customer**: Click the Add button → fill in the dialog form → Save
3. **Edit Customer**: Click the Edit icon on any row → modify fields → Save
4. **Deactivate**: Click Deactivate → confirm in the dialog
5. **Search**: Type in the search box (300ms debounce, auto-searches)
6. **Export**: Click Export CSV → file saved to Desktop
7. **Pagination**: Use Next/Previous buttons at the bottom (15 items per page)

### 14.5 Settings

- **Language**: Switch between English and বাংলা (Bengali) — applies instantly
- **Dark Mode**: Toggle dark/light theme — applies instantly with high-contrast colors
  - Uses MaterialDesign `PaletteHelper` for base theme switching
  - Swaps 14 custom color brushes (backgrounds, text, borders, accents) via `DynamicResource`
  - Persisted to `user-preferences.json` and restored on next app startup
  - Dark mode uses high-contrast light text (`#F1F5F9`) against deep backgrounds (`#0F1117`)
- **Backup Settings**: Navigate to BackupSettings page from sidebar
- **Company Info**: View company name, GST number, and printer name

### 14.6 Backup & Restore (BackupSettings Page)

1. **Connect Google Account**: Click "Connect" to link your Google Drive
2. **Backup Now**: Click "Back Up" to create an encrypted backup and upload to Google Drive
3. **Auto-Backup**: Enable automatic backups with Daily/Weekly/Monthly frequency
4. **Retention**: Configure how many backup copies to keep (1–20)
5. **Restore**: Click "Restore" to download and restore the latest backup from Google Drive
6. **Backup History**: View all past backups with date, size, and status

---

## 15. Project Status Analysis

### 15.1 Overall Progress

```
████████████████░░░░░░░░░░░░░░  ~40%
```

**Overall Project Completion: ~40%**

### 15.2 Progress Breakdown

| Category                    | Completed | Total | Percentage |
|:----------------------------|:----------|:------|:-----------|
| Architecture & Infrastructure | 7/7     | 7     | 100%       |
| Domain Entities              | 8/8      | 8     | 100%       |
| Repository Implementations   | 7/9      | 9     | 78%        |
| Application Services          | 8/11     | 11    | 73%        |
| ViewModels (wired to data)   | 5/12     | 12    | 42%        |
| XAML Pages                    | 10/10    | 10    | 100% (UI)  |
| Modules Fully Operational    | 5/25     | 25    | 20%        |
| Unit/Integration Tests        | 9/50     | 50    | 18%        |

### 15.3 Completed Modules ✅

| Module                | Evidence                                                      |
|:----------------------|:--------------------------------------------------------------|
| **Architecture**      | Clean Architecture, 7 projects, DI, Repository pattern         |
| **Database Setup**    | SQLite + WAL + 11 migrations + DatabaseInitializer             |
| **Dashboard (live)**  | `DashboardViewModel` → `IReportRepository` → real SQLite KPIs |
| **Customer CRUD**     | Full CRUD + pagination + search + stats + CSV export + dialog  |
| **User Service**      | `UserService` + `UserRepository` + BCrypt + 9 passing tests   |
| **Localization**      | EN + BN with runtime switching and persistence                 |
| **Navigation Shell**  | 10-item sidebar with MVVM routing and selection highlighting   |
| **Login System**      | LoginWindow + LoginViewModel + BCrypt + Google OAuth + Remember Me |
| **Session Management**| `SessionService` singleton — user context across all ViewModels |
| **Backup System**     | Google Drive backup/restore + BackupSettingsPage + history     |
| **Dark Mode**         | `ThemeService` + `IThemeService` + 14 dynamic color brushes + JSON persistence |
| **Product Management**| Full CRUD + pagination + search + stats + CSV export + Add/Edit dialog |

### 15.4 Partially Completed Modules ⚠️

| Module                | What's Done                         | What's Missing                           |
|:----------------------|:------------------------------------|:-----------------------------------------|
| ~~**Products**~~      | ~~Entity + Repository + DB table~~  | ~~Moved to Completed ✅~~                |
| **Billing**           | UI page + InvoiceLine entity + table| Invoice save/print + billing service     |
| **Inventory**         | UI page + stock fields on Product   | Wire to ProductRepository, stock-in/out  |
| **Reports**           | UI page + Dashboard KPIs            | Detailed report service and queries      |
| **Settings**          | Language + dark mode + backup link  | Printer config                          |
| **License**           | UI page + device ID display          | Activation logic, key validation         |

### 15.5 Missing Modules ❌

| Module               | Required Deliverables                                         |
|:---------------------|:--------------------------------------------------------------|
| **User Management**  | Admin UI for CRUD on users (service exists, UI missing)        |
| **Category Mgmt**    | Categories table, CRUD, product filtering by category          |
| **Supplier Mgmt**    | Suppliers table, entity, repository, service, CRUD UI          |
| **Payment Module**   | Payments table, payment recording against invoices             |
| **Expense Module**   | Expenses table, categorization, reporting                      |
| **GST Module**       | GST config, CGST/SGST calculation engine, filing export        |
| **Audit Logs**       | AuditLogs table, automatic logging of all mutations            |
| **Role Permissions** | Permission matrix, UI gating based on role                     |
| **Barcode Support**  | USB scanner input capture, product lookup by barcode           |
| **PDF Export**       | Invoice/Report PDF generation (QuestPDF)                       |
| **Thermal Printing** | ESC/POS integration for 58mm/80mm receipt printers             |
| **Dashboard Analytics**| Charts (sales trend), top products, customer insights        |

### 15.6 Technical Debt

| ID   | Issue                                                       | Severity | Effort | Status |
|:-----|:------------------------------------------------------------|:---------|:-------|:-------|
| TD-1 | SHA-256 password hashing — must upgrade to BCrypt/Argon2    | —        | —      | ✅ **Resolved** — BCrypt (work factor 11) with SHA-256 fallback |
| TD-2 | `BillingViewModel` uses hardcoded mock data                 | High     | 8h     | Open   |
| TD-3 | `InventoryViewModel` uses hardcoded mock data               | High     | 4h     | Open   |
| TD-4 | `ReportsViewModel` uses hardcoded strings                   | Medium   | 4h     | Open   |
| TD-5 | `PlaceholderPageViewModel` used for 2 pages (Suppliers/GST) | Medium | 16h each | Open |
| TD-6 | No error toast/notification system in most ViewModels       | Low      | 4h     | Open   |
| TD-7 | `ReportRepository` takes raw connection string (not `IConnectionFactory`) | Low | 1h | Open |
| TD-8 | `PlaceholderPageViewModel` registered in DI but constructed manually | Low | 0.5h | Open |
| TD-9 | No data seeding (no default admin user on first launch)     | —        | —      | ✅ **Resolved** — Migration 011 seeds admin/admin123 |
| TD-10| SkillBuddy namespaces in legacy `ShopERP.Data` (commented out) | Low   | 0h (inert) | Mitigated |
| TD-11| Dark mode toggle was non-functional (UI-only, no backend)   | —        | —      | ✅ **Resolved** — `ThemeService` + `IThemeService` + dynamic brushes |

---

## 16. Pending Module Tracker

### Current Status vs Requirements

| #  | Module                | Status          | Notes                                                |
|:---|:----------------------|:----------------|:-----------------------------------------------------|
| 1  | WPF UI                | ✅ Complete      | Material Design + custom controls + dark/light theme  |
| 2  | MVVM Structure        | ✅ Complete      | Clean Architecture + DI + BaseViewModel               |
| 3  | SQLite Setup          | ✅ Complete      | WAL + 11 migrations + connection factory              |
| 4  | Dashboard UI          | ✅ Complete      | Live KPIs from SQLite via ReportRepository            |
| 5  | Customer Management   | ✅ Complete      | Full CRUD + pagination + CSV export                   |
| 6  | Login System          | ✅ Complete      | LoginWindow + BCrypt + Google OAuth + Remember Me     |
| 7  | Session Management    | ✅ Complete      | `SessionService` singleton across all ViewModels      |
| 8  | Backup System         | ✅ Complete      | Google Drive backup/restore + settings + history      |
| 9  | User Management       | ⚠️ Partial      | Backend service done, no admin UI page                |
| 10 | Product Management    | ✅ Complete      | Full CRUD + pagination + search + stats + CSV export  |
| 11 | Category Management   | ❌ Pending       | No table, entity, or UI                               |
| 12 | Supplier Management   | ❌ Pending       | Placeholder page only                                 |
| 13 | Inventory Management  | ⚠️ Partial      | UI with mock data, repository exists                  |
| 14 | Billing/Invoice       | ⚠️ Partial      | UI with mock data, no save/print                      |
| 15 | Payment Module        | ❌ Pending       | No table or service                                   |
| 16 | Expense Module        | ❌ Pending       | No table or service                                   |
| 17 | GST Module            | ❌ Pending       | Placeholder page only                                 |
| 18 | Reports Module        | ⚠️ Partial      | KPI queries exist, detailed reports missing            |
| 19 | Audit Logs            | ❌ Pending       | No table or service                                   |
| 20 | Role & Permissions    | ❌ Pending       | Roles defined, no enforcement logic                   |
| 21 | Settings Module       | ✅ Complete      | Language + dark mode with `IThemeService`              |
| 22 | License Management    | ⚠️ Partial      | UI exists, activation logic is stub                   |
| 23 | Barcode Support       | ❌ Pending       | No scanner integration                                |
| 24 | Dashboard Analytics   | ⚠️ Partial      | KPI cards live, chart is placeholder                  |
| 25 | PDF Export            | ❌ Pending       | No QuestPDF or equivalent integration                 |
| 26 | Thermal Printing      | ❌ Pending       | No ESC/POS integration                                |

---

## 17. Jira-Style Project Backlog

### Legend

| Status       | Symbol |
|:-------------|:-------|
| Done         | ✅     |
| In Progress  | 🔄     |
| To Do        | ⬜     |
| Blocked      | 🚫     |

---

### EPIC-001: Foundation & Architecture ✅

| Key        | Type     | Summary                                             | Priority | Status | Effort | Dependencies |
|:-----------|:---------|:----------------------------------------------------|:---------|:-------|:-------|:-------------|
| SHOP-001   | Epic     | Foundation & Architecture                           | Critical | ✅     | —      | —            |
| SHOP-002   | Feature  | Clean Architecture project structure                 | Critical | ✅     | 16h    | —            |
| SHOP-003   | Feature  | DI container setup                                   | Critical | ✅     | 4h     | SHOP-002     |
| SHOP-004   | Feature  | SQLite database initialization with WAL              | Critical | ✅     | 8h     | SHOP-003     |
| SHOP-005   | Feature  | Migration-based schema management                    | Critical | ✅     | 8h     | SHOP-004     |
| SHOP-006   | Feature  | Navigation shell with sidebar                        | Critical | ✅     | 12h    | SHOP-003     |
| SHOP-007   | Feature  | Localization service (EN + BN)                       | High     | ✅     | 8h     | SHOP-003     |
| SHOP-008   | Feature  | Result\<T\> wrapper pattern                          | High     | ✅     | 2h     | —            |

---

### EPIC-002: Authentication & User Management ✅ (Core Done)

| Key        | Type     | Summary                                             | Priority | Status | Effort | Dependencies |
|:-----------|:---------|:----------------------------------------------------|:---------|:-------|:-------|:-------------|
| SHOP-010   | Epic     | Authentication & User Management                    | Critical | 🔄     | —      | SHOP-001     |
| SHOP-011   | Feature  | Login page UI                                        | Critical | ✅     | 8h     | SHOP-006     |
| SHOP-012   | Task     | Create LoginWindow.xaml with username/password fields | Critical | ✅     | 4h     | SHOP-011     |
| SHOP-013   | Task     | Create LoginViewModel with auth command               | Critical | ✅     | 4h     | SHOP-011     |
| SHOP-014   | Task     | Navigate to MainWindow on successful login            | Critical | ✅     | 2h     | SHOP-013     |
| SHOP-015   | Task     | Seed default admin user on first startup              | Critical | ✅     | 2h     | SHOP-004     |
| SHOP-016   | Feature  | Upgrade password hashing to BCrypt                   | Critical | ✅     | 2h     | SHOP-011     |
| SHOP-016b  | Feature  | Google OAuth 2.0 sign-in                             | High     | ✅     | 8h     | SHOP-016     |
| SHOP-017   | Feature  | User management admin page                           | High     | ⬜     | 12h    | SHOP-011     |
| SHOP-018   | Task     | Create UserManagementPage.xaml with DataGrid          | High     | ⬜     | 6h     | SHOP-017     |
| SHOP-019   | Task     | Create UserManagementViewModel with CRUD commands     | High     | ⬜     | 6h     | SHOP-017     |
| SHOP-020   | Feature  | Role-based permission enforcement                    | Medium   | ⬜     | 16h    | SHOP-017     |
| SHOP-021   | Task     | Create permission matrix (role → allowed operations)  | Medium   | ⬜     | 4h     | SHOP-020     |
| SHOP-022   | Task     | Guard UI elements based on current user role          | Medium   | ⬜     | 8h     | SHOP-021     |
| SHOP-023   | Task     | Store current user session in DI singleton            | Medium   | ✅     | 4h     | SHOP-014     |

---

### EPIC-003: Product & Category Management

| Key        | Type     | Summary                                             | Priority | Status | Effort | Dependencies |
|:-----------|:---------|:----------------------------------------------------|:---------|:-------|:-------|:-------------|
| SHOP-030   | Epic     | Product & Category Management                       | Critical | 🔄     | —      | SHOP-001     |
| SHOP-031   | Feature  | Product management page (replace placeholder)        | Critical | ✅     | 16h    | SHOP-006     |
| SHOP-032   | Task     | Create ProductsPage.xaml with filterable DataGrid     | Critical | ✅     | 8h     | SHOP-031     |
| SHOP-033   | Task     | Create ProductsViewModel with CRUD + search           | Critical | ✅     | 8h     | SHOP-031     |
| SHOP-034   | Task     | Add/Edit product dialog (AddEditProductDialog.xaml)   | Critical | ✅     | 6h     | SHOP-033     |
| SHOP-035   | Feature  | Category management                                 | High     | ⬜     | 12h    | SHOP-031     |
| SHOP-036   | Task     | Create Categories migration (007_CreateCategoriesTable)| High    | ⬜     | 2h     | SHOP-035     |
| SHOP-037   | Task     | Create Category entity, ICategoryRepository           | High     | ⬜     | 4h     | SHOP-036     |
| SHOP-038   | Task     | Create CategoryRepository implementation              | High     | ⬜     | 4h     | SHOP-037     |
| SHOP-039   | Task     | Category dropdown on product add/edit dialog          | High     | ⬜     | 2h     | SHOP-038     |

---

### EPIC-004: Billing & Invoicing

| Key        | Type     | Summary                                             | Priority | Status | Effort | Dependencies |
|:-----------|:---------|:----------------------------------------------------|:---------|:-------|:-------|:-------------|
| SHOP-040   | Epic     | Billing & Invoicing                                  | Critical | ⬜     | —      | SHOP-030     |
| SHOP-041   | Feature  | Invoice persistence service                          | Critical | ⬜     | 16h    | SHOP-040     |
| SHOP-042   | Task     | Create IInvoiceRepository + InvoiceRepository         | Critical | ⬜     | 8h     | SHOP-041     |
| SHOP-043   | Task     | Create IBillingService + BillingService                | Critical | ⬜     | 8h     | SHOP-042     |
| SHOP-044   | Task     | Wire BillingViewModel to real service (remove mocks)  | Critical | ⬜     | 6h     | SHOP-043     |
| SHOP-045   | Task     | Auto-generate invoice number (INV-YYYYMM-XXXX)       | High     | ⬜     | 2h     | SHOP-043     |
| SHOP-046   | Feature  | Invoice printing                                     | High     | ⬜     | 12h    | SHOP-044     |
| SHOP-047   | Task     | Thermal receipt printing (ESC/POS)                    | High     | ⬜     | 8h     | SHOP-046     |
| SHOP-048   | Task     | A4/PDF invoice printing (QuestPDF)                    | High     | ⬜     | 8h     | SHOP-046     |
| SHOP-049   | Feature  | Barcode scanning for product lookup                  | Medium   | ⬜     | 8h     | SHOP-044     |
| SHOP-050   | Task     | USB barcode scanner keyboard wedge capture             | Medium   | ⬜     | 4h     | SHOP-049     |
| SHOP-051   | Task     | Auto-add scanned product to invoice                   | Medium   | ⬜     | 4h     | SHOP-050     |

---

### EPIC-005: Inventory Management

| Key        | Type     | Summary                                             | Priority | Status | Effort | Dependencies |
|:-----------|:---------|:----------------------------------------------------|:---------|:-------|:-------|:-------------|
| SHOP-060   | Epic     | Inventory Management                                 | High     | ⬜     | —      | SHOP-030     |
| SHOP-061   | Feature  | Wire InventoryViewModel to ProductRepository         | High     | ⬜     | 4h     | SHOP-031     |
| SHOP-062   | Task     | Create IInventoryService with stock operations        | High     | ⬜     | 6h     | SHOP-061     |
| SHOP-063   | Task     | Stock-in dialog (purchase entry with quantity)        | High     | ⬜     | 6h     | SHOP-062     |
| SHOP-064   | Task     | Stock-out on invoice confirmation (transactional)     | High     | ⬜     | 4h     | SHOP-042     |
| SHOP-065   | Feature  | Stock movement audit trail                           | Medium   | ⬜     | 8h     | SHOP-064     |
| SHOP-066   | Task     | Create StockMovements migration                       | Medium   | ⬜     | 2h     | SHOP-065     |
| SHOP-067   | Task     | Log each stock change (in/out/adjust) with reason     | Medium   | ⬜     | 6h     | SHOP-066     |

---

### EPIC-006: Supplier Management

| Key        | Type     | Summary                                             | Priority | Status | Effort | Dependencies |
|:-----------|:---------|:----------------------------------------------------|:---------|:-------|:-------|:-------------|
| SHOP-070   | Epic     | Supplier Management                                  | High     | ⬜     | —      | SHOP-001     |
| SHOP-071   | Task     | Create Suppliers migration (007_CreateSuppliersTable) | High     | ⬜     | 2h     | SHOP-070     |
| SHOP-072   | Task     | Create Supplier entity                                | High     | ⬜     | 1h     | SHOP-071     |
| SHOP-073   | Task     | Create ISupplierRepository + SupplierRepository       | High     | ⬜     | 6h     | SHOP-072     |
| SHOP-074   | Task     | Create ISupplierService + SupplierService             | High     | ⬜     | 4h     | SHOP-073     |
| SHOP-075   | Task     | Create SuppliersPage.xaml + SuppliersViewModel        | High     | ⬜     | 8h     | SHOP-074     |

---

### EPIC-007: Payments & Finance

| Key        | Type     | Summary                                             | Priority | Status | Effort | Dependencies |
|:-----------|:---------|:----------------------------------------------------|:---------|:-------|:-------|:-------------|
| SHOP-080   | Epic     | Payments & Finance                                   | High     | ⬜     | —      | SHOP-040     |
| SHOP-081   | Feature  | Payment recording against invoices                   | High     | ⬜     | 12h    | SHOP-044     |
| SHOP-082   | Task     | Create Payments migration                             | High     | ⬜     | 2h     | SHOP-081     |
| SHOP-083   | Task     | Create IPaymentService + PaymentService               | High     | ⬜     | 8h     | SHOP-082     |
| SHOP-084   | Task     | Update invoice status on full payment                 | High     | ⬜     | 2h     | SHOP-083     |
| SHOP-085   | Feature  | Expense tracking module                              | Medium   | ⬜     | 16h    | SHOP-001     |
| SHOP-086   | Task     | Create Expenses migration + entity + repository       | Medium   | ⬜     | 6h     | SHOP-085     |
| SHOP-087   | Task     | Create ExpensesPage + ExpensesViewModel               | Medium   | ⬜     | 10h    | SHOP-086     |

---

### EPIC-008: GST & Tax Compliance

| Key        | Type     | Summary                                             | Priority | Status | Effort | Dependencies |
|:-----------|:---------|:----------------------------------------------------|:---------|:-------|:-------|:-------------|
| SHOP-090   | Epic     | GST & Tax Compliance                                 | High     | ⬜     | —      | SHOP-040     |
| SHOP-091   | Feature  | GST calculation engine (CGST/SGST/IGST)              | High     | ⬜     | 12h    | SHOP-043     |
| SHOP-092   | Task     | Determine intra-state vs inter-state from customer    | High     | ⬜     | 4h     | SHOP-091     |
| SHOP-093   | Task     | Create GstPage.xaml + GstViewModel (replace placeholder)| High  | ⬜     | 8h     | SHOP-091     |
| SHOP-094   | Feature  | GST filing-ready summary export                      | Medium   | ⬜     | 8h     | SHOP-093     |

---

### EPIC-009: Reports & Analytics

| Key        | Type     | Summary                                             | Priority | Status | Effort | Dependencies |
|:-----------|:---------|:----------------------------------------------------|:---------|:-------|:-------|:-------------|
| SHOP-100   | Epic     | Reports & Analytics                                  | High     | ⬜     | —      | SHOP-040     |
| SHOP-101   | Feature  | Detailed reports service                             | High     | ⬜     | 16h    | SHOP-044     |
| SHOP-102   | Task     | Wire ReportsViewModel to real data (remove mocks)     | High     | ⬜     | 4h     | SHOP-101     |
| SHOP-103   | Task     | Daily/monthly sales report with date range            | High     | ⬜     | 6h     | SHOP-101     |
| SHOP-104   | Task     | Customer-wise sales report                            | Medium   | ⬜     | 4h     | SHOP-103     |
| SHOP-105   | Task     | Stock valuation report                                | Medium   | ⬜     | 4h     | SHOP-061     |
| SHOP-106   | Feature  | Dashboard sales chart (replace placeholder)           | Medium   | ⬜     | 8h     | SHOP-101     |
| SHOP-107   | Feature  | PDF/Excel export for all reports                     | Medium   | ⬜     | 12h    | SHOP-101     |

---

### EPIC-010: Operations & Security

| Key        | Type     | Summary                                             | Priority | Status | Effort | Dependencies |
|:-----------|:---------|:----------------------------------------------------|:---------|:-------|:-------|:-------------|
| SHOP-110   | Epic     | Operations & Security                                | Medium   | 🔄     | —      | SHOP-010     |
| SHOP-111   | Feature  | Google Drive backup system                           | High     | ✅     | 8h     | SHOP-001     |
| SHOP-112   | Task     | Backup/restore with encrypted upload to Google Drive  | High     | ✅     | 4h     | SHOP-111     |
| SHOP-113   | Task     | Backup history + settings in BackupSettingsPage       | Medium   | ✅     | 4h     | SHOP-112     |
| SHOP-114   | Feature  | Audit log system                                     | Medium   | ⬜     | 12h    | SHOP-001     |
| SHOP-115   | Task     | Create AuditLogs migration                            | Medium   | ⬜     | 2h     | SHOP-114     |
| SHOP-116   | Task     | Auto-log Create/Update/Delete via repository wrapper  | Medium   | ⬜     | 8h     | SHOP-115     |
| SHOP-117   | Feature  | License management activation                        | Low      | ⬜     | 12h    | SHOP-001     |
| SHOP-118   | Task     | Hardware fingerprint generation                       | Low      | ⬜     | 4h     | SHOP-117     |
| SHOP-119   | Task     | License key validation + expiry enforcement           | Low      | ⬜     | 8h     | SHOP-118     |
| SHOP-120   | Feature  | Dark/light theme switching with high-contrast support | High     | ✅     | 6h     | SHOP-007     |
| SHOP-120a  | Task     | Create `IThemeService` interface + `ThemeService` impl| High     | ✅     | 2h     | SHOP-120     |
| SHOP-120b  | Task     | Add 14 dynamic color brushes (text, bg, border, accent)| High    | ✅     | 2h     | SHOP-120a    |
| SHOP-120c  | Task     | Migrate hardcoded colors in pages to `DynamicResource` | High    | ✅     | 2h     | SHOP-120b    |

---

### Immediate Next 10 Tasks (Recommended Order)

| # | Key      | Task                                                  | Priority | Effort | Rationale                                |
|:--|:---------|:------------------------------------------------------|:---------|:-------|:-----------------------------------------|
| 1 | SHOP-032 | Create ProductsPage.xaml (replace placeholder)         | Critical | 8h     | Core ERP feature, unblocks billing        |
| 2 | SHOP-033 | Create ProductsViewModel with CRUD + search            | Critical | 8h     | Pairs with Products page                  |
| 3 | SHOP-034 | Add/Edit product dialog                                | Critical | 6h     | Completes product CRUD                    |
| 4 | SHOP-042 | Create IInvoiceRepository + InvoiceRepository          | Critical | 8h     | Foundation for billing persistence        |
| 5 | SHOP-043 | Create IBillingService + BillingService                 | Critical | 8h     | Unlocks real invoice creation             |
| 6 | SHOP-044 | Wire BillingViewModel to real service                  | Critical | 6h     | Replaces mock data with live billing      |
| 7 | SHOP-036 | Create Categories migration                            | High     | 2h     | Product categorization                    |
| 8 | SHOP-037 | Create Category entity + ICategoryRepository           | High     | 4h     | Category domain model                     |
| 9 | SHOP-061 | Wire InventoryViewModel to ProductRepository           | High     | 4h     | Replace inventory mock data               |
| 10| SHOP-017 | User management admin page                             | High     | 12h    | Admin user CRUD UI                        |

---

### Phase 1 — MVP Tasks

> Target: Alpha 2 + Alpha 3 (Jul–Aug 2026)

| Category         | Tasks                                                                   | Total Effort |
|:-----------------|:------------------------------------------------------------------------|:-------------|
| Auth & Users     | ~~SHOP-015, 016, 012, 013, 014, 023~~ ✅                               | ~~16h~~ Done |
| Products         | SHOP-032, 033, 034                                                      | 22h          |
| Categories       | SHOP-036, 037, 038, 039                                                 | 12h          |
| Billing          | SHOP-042, 043, 044, 045                                                 | 24h          |
| **Phase Total**  |                                                                         | **58h remaining** |

### Phase 2 — Core ERP Tasks

> Target: Beta 1 (Sep 2026)

| Category         | Tasks                                                                   | Total Effort |
|:-----------------|:------------------------------------------------------------------------|:-------------|
| Inventory        | SHOP-061, 062, 063, 064                                                 | 20h          |
| Suppliers        | SHOP-071, 072, 073, 074, 075                                           | 21h          |
| Payments         | SHOP-082, 083, 084                                                      | 12h          |
| Reports          | SHOP-101, 102, 103                                                      | 26h          |
| GST              | SHOP-091, 092, 093                                                      | 24h          |
| **Phase Total**  |                                                                         | **103h**     |

### Phase 3 — Enterprise Enhancement Tasks

> Target: RC1 (Oct 2026)

| Category         | Tasks                                                                   | Total Effort |
|:-----------------|:------------------------------------------------------------------------|:-------------|
| Printing/PDF     | SHOP-046, 047, 048                                                      | 28h          |
| Barcode          | SHOP-049, 050, 051                                                      | 12h          |
| Expenses         | SHOP-085, 086, 087                                                      | 22h          |
| Backup           | ~~SHOP-111, 112, 113~~ ✅                                               | ~~12h~~ Done |
| Audit            | SHOP-114, 115, 116                                                      | 22h          |
| Permissions      | SHOP-020, 021, 022                                                      | 16h          |
| User Admin       | SHOP-017, 018, 019                                                      | 18h          |
| **Phase Total**  |                                                                         | **130h**     |

### Phase 4 — GA Polish Tasks

> Target: GA v1.0.0 (Nov 2026)

| Category         | Tasks                                                                   | Total Effort |
|:-----------------|:------------------------------------------------------------------------|:-------------|
| Analytics        | SHOP-106 (chart), SHOP-104, 105                                         | 16h          |
| Export           | SHOP-107 (PDF/Excel for reports), SHOP-094 (GST export)                 | 20h          |
| License          | SHOP-117, 118, 119                                                      | 16h          |
| Stock Audit      | SHOP-065, 066, 067                                                      | 16h          |
| **Phase Total**  |                                                                         | **68h**      |

---

### Grand Summary

| Phase           | Task Count | Estimated Effort | Target       |
|:----------------|:-----------|:-----------------|:-------------|
| Phase 1 (MVP)   | 13         | 74h (~9 days)    | Jul–Aug 2026 |
| Phase 2 (Core)  | 16         | 103h (~13 days)  | Sep 2026     |
| Phase 3 (Ent.)  | 21         | 130h (~16 days)  | Oct 2026     |
| Phase 4 (GA)    | 10         | 68h (~9 days)    | Nov 2026     |
| **Total**       | **60**     | **375h (~47 days)** | —        |

---

> **Recommended Next Action**: Begin with **SHOP-032** (ProductsPage) and **SHOP-033** (ProductsViewModel) — these are the next critical blockers. Login, session management, and backup are now complete. The Products module unblocks the Billing engine, which is the #1 remaining revenue-generating feature.
