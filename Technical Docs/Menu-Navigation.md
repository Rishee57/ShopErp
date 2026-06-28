# ShopERP — Menu & Navigation Documentation

> **Scope**: Complete reference for the ShopERP sidebar navigation system, header bar, status bar, page routing, and localization integration.

---

## Table of Contents

1. [Application Shell Layout](#1-application-shell-layout)
2. [Sidebar Menu Items](#2-sidebar-menu-items)
3. [Header Bar](#3-header-bar)
4. [Status Bar](#4-status-bar)
5. [Navigation Architecture](#5-navigation-architecture)
6. [View-to-ViewModel Mapping](#6-view-to-viewmodel-mapping)
7. [Localization Integration](#7-localization-integration)
8. [Page Implementation Status](#8-page-implementation-status)
9. [Adding a New Menu Item](#9-adding-a-new-menu-item)

---

## 1. Application Shell Layout

ShopERP uses a classic **sidebar + content area** shell powered by `MainWindow.xaml` and `MainViewModel`. The layout is composed of three docked regions:

```
┌──────────────────────────────────────────────────────────────────┐
│                         Header Bar                               │
│  [☰]  ShopERP Solutions Pvt Ltd    [🔍 Search]   [🔔] User  [AU]│
├──────────┬───────────────────────────────────────────────────────┤
│          │                                                       │
│ Sidebar  │              Content Area                             │
│          │                                                       │
│ Dashboard│   ┌─────────────────────────────────────────────┐    │
│ Billing  │   │                                             │    │
│ Products │   │     Active Page (ContentControl)             │    │
│ Inventory│   │     Bound to: CurrentViewModel               │    │
│ Customers│   │                                             │    │
│ Suppliers│   └─────────────────────────────────────────────┘    │
│ Reports  │                                                       │
│ GST      │                                                       │
│ Settings │                                                       │
│ License  │                                                       │
├──────────┴───────────────────────────────────────────────────────┤
│                         Status Bar                               │
│  System Ready                                    Build: v1.0.0   │
└──────────────────────────────────────────────────────────────────┘
```

### Shell Composition

| Region           | Docked Position | WPF Control                         | Source File                                     |
| :--------------- | :-------------- | :---------------------------------- | :---------------------------------------------- |
| **Header Bar**   | `Top`           | `HeaderControl` (UserControl)       | `ShopERP/Controls/HeaderControl.xaml`           |
| **Status Bar**   | `Bottom`        | `StatusBarControl` (UserControl)    | `ShopERP/Controls/StatusBarControl.xaml`        |
| **Sidebar**      | Left column     | `StackPanel` of `SidebarMenuItemControl` | `ShopERP/MainWindow.xaml` lines 36–97      |
| **Content Area** | Right column    | `ContentControl` with `DataTemplates` | `ShopERP/MainWindow.xaml` line 108           |

### Sidebar Collapse/Expand

The sidebar supports toggle between **expanded** (230px, icon + label) and **collapsed** (72px, icon only) modes:

| Property              | Type     | Default | Description                                          |
| :-------------------- | :------- | :------ | :--------------------------------------------------- |
| `IsSidebarExpanded`   | `bool`   | `true`  | Controls the sidebar expansion state                 |
| `SidebarWidth`        | `double` | `230`   | Returns 230 when expanded, 72 when collapsed         |
| `ToggleSidebarCommand`| `ICommand` | —     | Toggles `IsSidebarExpanded`                          |

The hamburger menu button (`☰`) in the Header Bar fires `ToggleSidebarCommand`. When collapsed, menu labels are hidden via `BoolToVisibilityConverter`, leaving only the Material Design icon visible.

---

## 2. Sidebar Menu Items

The sidebar contains **10 navigation items**, each rendered by the reusable `SidebarMenuItemControl` UserControl. Items are ordered top-to-bottom as they appear in the UI:

| # | Menu Item      | Navigation Key | Material Design Icon  | Description                                                |
|:-:|:-------------- |:-------------- |:-------------------- |:---------------------------------------------------------- |
| 1 | **Dashboard**  | `Dashboard`    | `ViewDashboard`      | KPI cards, sales trend chart, recent invoices grid          |
| 2 | **Billing**    | `Billing`      | `ReceiptText`        | Invoice creation with line items, GST calculation          |
| 3 | **Products**   | `Products`     | `PackageVariant`     | *Placeholder* — Catalog and SKU master management          |
| 4 | **Inventory**  | `Inventory`    | `Warehouse`          | Stock levels, reorder alerts, add/purchase entry            |
| 5 | **Customers**  | `Customers`    | `AccountGroup`       | Full CRUD, search, pagination, CSV export                  |
| 6 | **Suppliers**  | `Suppliers`    | `TruckDelivery`      | *Placeholder* — Vendor profiles and payable workflows      |
| 7 | **Reports**    | `Reports`      | `ChartLine`          | Sales, profit, stock, and GST summary cards                |
| 8 | **GST**        | `GST`          | `FilePercent`        | *Placeholder* — GST rates, filings, and reconciliation     |
| 9 | **Settings**   | `Settings`     | `CogOutline`         | Language, dark mode, backup path, company/GST info         |
| 10| **License**    | `License`      | `License`            | License key input, activation, device ID, expiry           |

> **Placeholder** items (Products, Suppliers, GST) render a `PlaceholderPage` with a title and description. They are routed to `PlaceholderPageViewModel` and do not yet connect to any backend service.

### SidebarMenuItemControl — Dependency Properties

Each sidebar item is an instance of `SidebarMenuItemControl` (`ShopERP/Controls/SidebarMenuItemControl.xaml.cs`) exposing six dependency properties:

| Property              | Type          | Purpose                                             |
| :-------------------- | :------------ | :-------------------------------------------------- |
| `Label`               | `string`      | Localized display text (hidden when sidebar collapsed) |
| `IconKind`            | `PackIconKind`| Material Design icon enum value                     |
| `IsSidebarExpanded`   | `bool`        | Controls label visibility via converter             |
| `Command`             | `ICommand`    | Bound to `MainViewModel.NavigateCommand`            |
| `CommandParameter`    | `object`      | The navigation key string (e.g., `"Dashboard"`)     |
| `IsSelected`          | `bool`        | Triggers active state styling (accent background/foreground) |

### Selection Highlighting

When `IsSelected = true`, the `LocalSidebarButtonStyle` DataTrigger applies:
- **Background** → `Brush.AccentSoft` (soft accent fill)
- **Foreground** → `Brush.AccentStrong` (accent text/icon color)

Selection state is computed as individual boolean properties on `MainViewModel` (e.g., `IsDashboardSelected => SelectedMenu == "Dashboard"`). All 10 `Is*Selected` properties are re-evaluated on every navigation via `OnPropertyChanged` calls in `ExecuteNavigate`.

---

## 3. Header Bar

The `HeaderControl` (`ShopERP/Controls/HeaderControl.xaml`) is docked at the top and contains six columns:

| Column | Content                 | Binding / Source                          | Description                          |
| :----: | :---------------------- | :---------------------------------------- | :----------------------------------- |
| 0      | Hamburger menu button   | `ToggleSidebarCommand`                    | Toggles sidebar expand/collapse      |
| 1      | Company name            | `CompanyName` → `"ShopERP Solutions Pvt Ltd"` | Static brand text                |
| 2      | Search box              | Hint: `LocalizationService[SearchHint]`   | Global search (UI only, not wired)   |
| 3      | Notification bell       | —                                          | Bell icon (UI only, not wired)       |
| 4      | User info               | `CurrentUser` + `CurrentDateTime`         | Admin user name + live clock         |
| 5      | Avatar circle           | —                                          | Initials badge ("AU")                |

### Live Clock

`CurrentDateTime` is refreshed every second by a `DispatcherTimer` in `MainViewModel`:
```csharp
_clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
_clockTimer.Tick += (_, _) => OnPropertyChanged(nameof(CurrentDateTime));
```
Format: `ddd, dd MMM yyyy HH:mm:ss` (e.g., "Sat, 21 Jun 2026 05:30:00").

---

## 4. Status Bar

The `StatusBarControl` (`ShopERP/Controls/StatusBarControl.xaml`) is docked at the bottom, split into two columns:

| Column | Content               | Binding / Source                                      |
| :----: | :-------------------- | :---------------------------------------------------- |
| Left   | Status message        | `MainViewModel.StatusMessage` → `LocalizationService["SystemReady"]` |
| Right  | Build version         | `LocalizationService["Build"]` with `StringFormat="{}{0}: v1.0.0-starter"` |

---

## 5. Navigation Architecture

### Flow Diagram

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant Sidebar as SidebarMenuItemControl
    participant MainVM as MainViewModel
    participant NavSvc as NavigationService
    participant DI as ServiceProvider
    participant ContentCtrl as ContentControl

    User->>Sidebar: Click menu item (e.g., "Customers")
    Sidebar->>MainVM: NavigateCommand.Execute("Customers")
    MainVM->>NavSvc: Navigate("Customers")
    NavSvc->>DI: GetService(typeof(CustomersViewModel))
    DI-->>NavSvc: New CustomersViewModel instance
    NavSvc-->>MainVM: Returns BaseViewModel
    MainVM->>MainVM: CurrentViewModel = result
    MainVM->>MainVM: SelectedMenu = "Customers"
    MainVM->>MainVM: Raise PropertyChanged for all Is*Selected
    MainVM-->>ContentCtrl: Binding update triggers DataTemplate
    ContentCtrl-->>User: Renders CustomersPage
```

### Navigation Key Resolution

`NavigationService.Navigate(string destination)` uses a `switch` expression to map destination keys to ViewModel instances:

```csharp
public BaseViewModel Navigate(string destination) => destination switch
{
    "Dashboard" => Resolve<DashboardViewModel>(),
    "Billing"   => Resolve<BillingViewModel>(),
    "Inventory" => Resolve<InventoryViewModel>(),
    "Reports"   => Resolve<ReportsViewModel>(),
    "Settings"  => Resolve<SettingsViewModel>(),
    "License"   => Resolve<LicenseViewModel>(),
    "Customers" => Resolve<CustomersViewModel>(),
    "BackupSettings" => Resolve<BackupSettingsViewModel>(),
    "Products"  => new PlaceholderPageViewModel("Products",  "Catalog and SKU master management."),
    "Suppliers" => new PlaceholderPageViewModel("Suppliers", "Vendor profiles and payable workflows."),
    "GST"       => new PlaceholderPageViewModel("GST",       "GST rates, filings, and reconciliation."),
    _           => Resolve<DashboardViewModel>()   // fallback
};
```

- **DI-resolved items** (8): Dashboard, Billing, Inventory, Reports, Settings, License, Customers, BackupSettings — these are registered as `Transient` in the DI container, so each navigation creates a fresh instance.
- **Placeholder items** (3): Products, Suppliers, GST — these are instantiated directly with a title/description string, bypassing DI.
- **Fallback**: Any unrecognized key falls through to `DashboardViewModel`.

### Default Page

On startup, `App.xaml.cs` shows the `LoginWindow` first. After successful authentication, the `LoginSuccessful` event triggers `App` to close the `LoginWindow` and show `MainWindow`. The `MainViewModel` constructor then navigates to `"Dashboard"`:
```csharp
CurrentViewModel = _navigationService.Navigate("Dashboard");
SelectedMenu     = "Dashboard";
```

---

## 6. View-to-ViewModel Mapping

Page rendering uses **implicit DataTemplates** declared in `App.xaml`. When `CurrentViewModel` changes, the WPF `ContentControl` automatically selects the matching `DataTemplate` for the ViewModel type:

| ViewModel Type               | XAML Page                                      | Status          |
| :--------------------------- | :--------------------------------------------- | :-------------- |
| `DashboardViewModel`         | `Views/Pages/DashboardPage.xaml`               | ✅ Live data    |
| `BillingViewModel`           | `Views/Pages/BillingPage.xaml`                 | ⚠️ Mock data   |
| `InventoryViewModel`         | `Views/Pages/InventoryPage.xaml`               | ⚠️ Mock data   |
| `CustomersViewModel`         | `Views/Pages/CustomersPage.xaml`               | ✅ Live data    |
| `ReportsViewModel`           | `Views/Pages/ReportsPage.xaml`                 | ⚠️ Mock data   |
| `SettingsViewModel`          | `Views/Pages/SettingsPage.xaml`                | ✅ Functional   |
| `LicenseViewModel`           | `Views/Pages/LicensePage.xaml`                 | ⚠️ Stub logic  |
| `BackupSettingsViewModel`    | `Views/Pages/BackupSettingsPage.xaml`           | ✅ Functional   |
| `LoginViewModel`             | `Views/LoginWindow.xaml`                        | ✅ Live data    |
| `PlaceholderPageViewModel`   | `Views/Pages/PlaceholderPage.xaml`             | 🔲 Placeholder  |

### DI Registration (App.xaml.cs)

All navigable ViewModels are registered in `App.OnStartup`:

```csharp
services.AddTransient<MainViewModel>();
services.AddTransient<DashboardViewModel>();
services.AddTransient<BillingViewModel>();
services.AddTransient<InventoryViewModel>();
services.AddTransient<SettingsViewModel>();
services.AddTransient<ReportsViewModel>();
services.AddTransient<LicenseViewModel>();
services.AddTransient<PlaceholderPageViewModel>();
services.AddTransient<CustomersViewModel>();
services.AddTransient<LoginViewModel>();
services.AddTransient<BackupSettingsViewModel>();
```

> `PlaceholderPageViewModel` is also registered, though the NavigationService constructs it directly.

### Dialogs

The application supports modal dialogs separate from page navigation:

| Dialog                        | File                                             | Trigger                    |
| :---------------------------- | :----------------------------------------------- | :------------------------- |
| **Add/Edit Customer**         | `Views/Dialogs/AddEditCustomerDialog.xaml`       | CustomersViewModel Add/Edit commands |

Dialog interaction uses the `Func<CustomerDialogViewModel, Task>? ShowDialogAsync` delegate on `CustomersViewModel`, which is injected by the `CustomersPage` code-behind to keep ViewModels decoupled from WPF Window types.

---

## 7. Localization Integration

All menu labels, page titles, button texts, and status messages are localized through `LocalizationService`, which reads from .NET `ResourceManager` string resources.

### How Menu Labels Are Bound

Each `SidebarMenuItemControl.Label` is bound to a localization key:

```xml
Label="{Binding Source={x:Static services:LocalizationService.Instance}, Path=[Dashboard]}"
```

This resolves `LocalizationService["Dashboard"]` → looks up key `"Dashboard"` in the resource file for the current culture.

### Supported Languages

| Code | Display Name | Resource File                  |
| :--- | :----------- | :----------------------------- |
| `en` | English      | `Strings.resx` (default)       |
| `bn` | বাংলা        | `Strings.bn.resx`             |

### Language Switching

Language is changed from **Settings → Language dropdown**:
1. `SettingsViewModel.SelectedLanguage` setter calls `_localization.SetCulture(code)`
2. `LocalizationService` updates `CurrentCulture`, thread culture, and fires `OnPropertyChanged("Item[]")`
3. All `Path=[Key]` bindings across the app re-evaluate immediately
4. The selected language is persisted to `%LOCALAPPDATA%/ShopERP/user-preferences.json`

### Localized Menu Keys Reference

| Navigation Key | English Label   | Resource Key        |
| :------------- | :-------------- | :------------------ |
| `Dashboard`    | Dashboard       | `Dashboard`         |
| `Billing`      | Billing         | `Billing`           |
| `Products`     | Products        | `Products`          |
| `Inventory`    | Inventory       | `Inventory`         |
| `Customers`    | Customers       | `Customers`         |
| `Suppliers`    | Suppliers       | `Suppliers`         |
| `Reports`      | Reports         | `Reports`           |
| `GST`          | GST             | `GST`               |
| `Settings`     | Settings        | `Settings`          |
| `License`      | License         | `License`           |

---

## 8. Page Implementation Status

| Page           | ViewModel              | Data Source                | Backend Connection  | Features                                          |
| :------------- | :--------------------- | :------------------------ | :------------------ | :------------------------------------------------ |
| **Login**      | `LoginViewModel`       | `IUserService` + `IGoogleAuthService` | ✅ SQLite  | Username/password, Google OAuth, Remember Me       |
| **Dashboard**  | `DashboardViewModel`   | `IReportRepository`       | ✅ SQLite            | KPI cards, recent invoices grid, refresh command   |
| **Billing**    | `BillingViewModel`     | In-memory catalog         | ❌ Mock data         | Invoice lines, GST calc, customer dropdown         |
| **Products**   | `PlaceholderPageVM`    | —                         | ❌ Placeholder       | Title + description only                           |
| **Inventory**  | `InventoryViewModel`   | In-memory list            | ❌ Mock data         | Product list, add stock / purchase entry stubs     |
| **Customers**  | `CustomersViewModel`   | `ICustomerService`        | ✅ SQLite            | Full CRUD, search, pagination, stats, CSV export   |
| **Suppliers**  | `PlaceholderPageVM`    | —                         | ❌ Placeholder       | Title + description only                           |
| **Reports**    | `ReportsViewModel`     | Hardcoded strings         | ❌ Mock data         | Static sales/profit/stock/GST cards                |
| **GST**        | `PlaceholderPageVM`    | —                         | ❌ Placeholder       | Title + description only                           |
| **Settings**   | `SettingsViewModel`    | `ILocalizationService`    | ✅ Functional        | Language switch, dark mode toggle, backup link     |
| **BackupSettings** | `BackupSettingsViewModel` | `IBackupService` + `IRestoreService` + `IGoogleAuthService` | ✅ Google Drive | Backup/restore, auto-backup settings, history |
| **License**    | `LicenseViewModel`     | In-memory                 | ⚠️ Stub             | License key input, device ID, stub activation      |

---

## 9. Adding a New Menu Item

To add a new navigation destination (e.g., **"Employees"**), the following changes are required:

### Step 1 — Create the ViewModel

```csharp
// ShopERP.ViewModels/EmployeesViewModel.cs
namespace ShopERP.ViewModels;

public sealed class EmployeesViewModel : BaseViewModel
{
    // ... properties, commands, constructor with DI
}
```

### Step 2 — Create the XAML Page

```xml
<!-- ShopERP/Views/Pages/EmployeesPage.xaml -->
<UserControl x:Class="ShopERP.Views.Pages.EmployeesPage" ...>
    <!-- page content -->
</UserControl>
```

### Step 3 — Register the DataTemplate

In `App.xaml`, add the implicit DataTemplate:

```xml
<DataTemplate DataType="{x:Type vm:EmployeesViewModel}">
    <pages:EmployeesPage />
</DataTemplate>
```

### Step 4 — Register in DI Container

In `App.xaml.cs` → `OnStartup`:

```csharp
services.AddTransient<EmployeesViewModel>();
```

### Step 5 — Add Navigation Route

In `NavigationService.cs`, add the case:

```csharp
"Employees" => (BaseViewModel)_serviceProvider.GetService(typeof(EmployeesViewModel))!,
```

### Step 6 — Add Selection Property to MainViewModel

```csharp
public bool IsEmployeesSelected => SelectedMenu == "Employees";
```

And add to `ExecuteNavigate`:

```csharp
OnPropertyChanged(nameof(IsEmployeesSelected));
```

### Step 7 — Add Sidebar Item in MainWindow.xaml

```xml
<controls:SidebarMenuItemControl
    Label="{Binding Source={x:Static services:LocalizationService.Instance}, Path=[Employees]}"
    IconKind="AccountHardHat"
    IsSidebarExpanded="{Binding IsSidebarExpanded}"
    Command="{Binding NavigateCommand}"
    CommandParameter="Employees"
    IsSelected="{Binding IsEmployeesSelected}" />
```

### Step 8 — Add Localization Key

Add the `"Employees"` key to both resource files:
- `Resources/Strings.resx` → `"Employees"`
- `Resources/Strings.bn.resx` → `"কর্মচারী"`

---

> **Summary**: ShopERP uses a sidebar-driven navigation shell with 10 menu items, managed by `MainViewModel` and `NavigationService`. The app starts with a `LoginWindow` (BCrypt + Google OAuth); upon successful authentication, `MainWindow` is shown. Navigation is string-key-based, ViewModel resolution is handled through the DI container, and page rendering is accomplished via implicit WPF DataTemplates. All UI text is localized through a `ResourceManager`-backed `LocalizationService` supporting English and Bengali.
