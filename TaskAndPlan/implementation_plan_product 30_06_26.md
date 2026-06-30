# Complete Product Management Module

Build a fully operational Product Management module for ShopERP, following the exact same architectural patterns as the completed Customer Management module. The Products sidebar item currently routes to a `PlaceholderPageViewModel` — this will be replaced with a real, fully wired module.

## Proposed Changes

### What Already Exists ✅

| Layer | Asset | Status |
|:------|:------|:-------|
| Domain Entity | [Product.cs](file:///d:/myProject/Shop/ShopERP.Domain/Entities/Product.cs) | ✅ Complete (Id, Sku, Name, Category, UnitPrice, GstPercent, CurrentStock, ReorderLevel, IsActive) |
| Repository Interface | [IProductRepository.cs](file:///d:/myProject/Shop/ShopERP.Domain/Interfaces/Repositories/IProductRepository.cs) | ✅ Complete (GetById, GetBySku, GetAll, GetLowStock, Search, Create, Update, UpdateStock, Deactivate) |
| Repository Implementation | [ProductRepository.cs](file:///d:/myProject/Shop/ShopERP.Infrastructure/Repositories/ProductRepository.cs) | ✅ Complete with all CRUD, search, low-stock queries |
| DI Registration | [InfrastructureServiceExtensions.cs](file:///d:/myProject/Shop/ShopERP.Infrastructure/Bootstrap/ServiceCollectionExtensions.cs) | ✅ `IProductRepository` already registered |
| Database Table | Products table via Migration 002 | ✅ Schema exists |

### What Needs to Be Built 🔨

---

### 1. Domain Layer — Extend `IProductRepository`

#### [MODIFY] [IProductRepository.cs](file:///d:/myProject/Shop/ShopERP.Domain/Interfaces/Repositories/IProductRepository.cs)

Add pagination and stats support (mirroring `ICustomerRepository`):
- `GetPagedAsync(searchQuery, page, pageSize, ct)` → paginated search with total count
- `GetStatsAsync(ct)` → aggregate statistics (total products, active, low stock, new this month)
- `SkuExistsAsync(sku, excludeId, ct)` → duplicate SKU check

Add `ProductStats` record to the file (like `CustomerStats` in `ICustomerRepository`).

---

### 2. Infrastructure Layer — Extend `ProductRepository`

#### [MODIFY] [ProductRepository.cs](file:///d:/myProject/Shop/ShopERP.Infrastructure/Repositories/ProductRepository.cs)

Implement the 3 new interface methods:
- `GetPagedAsync` — LIKE search on Name/Sku/Category with LIMIT/OFFSET + COUNT
- `GetStatsAsync` — 4 scalar queries (total, active, low stock count, new this month)
- `SkuExistsAsync` — duplicate check excluding current ID

---

### 3. Application Layer — Product DTOs

#### [NEW] `ShopERP.Application/DTOs/ProductDto.cs`

Read-only projection with computed properties:
- All Product fields mapped
- `IsLowStock` computed property
- `StockStatus` string (e.g., "Low", "OK", "Out of Stock")

#### [NEW] `ShopERP.Application/DTOs/ProductMutationDtos.cs`

- `CreateProductDto` — Sku, Name, Category, UnitPrice, GstPercent, CurrentStock, ReorderLevel
- `UpdateProductDto` — same + Id

---

### 4. Application Layer — Product Service

#### [NEW] `ShopERP.Application/Interfaces/IProductService.cs`

Interface following the `ICustomerService` pattern:
- Reads: `GetByIdAsync`, `GetAllAsync`, `GetPagedAsync`, `GetStatsAsync`
- Writes: `CreateAsync`, `UpdateAsync`, `DeactivateAsync`
- Export: `ExportToCsvAsync`

#### [NEW] `ShopERP.Application/Services/ProductService.cs`

Implementation with:
- Validation (required fields: Sku, Name; UnitPrice ≥ 0; GstPercent 0–100)
- Duplicate SKU check via `SkuExistsAsync`
- Entity ↔ DTO mapping
- Logging on mutations

#### [MODIFY] `ShopERP.Application/Bootstrap/ServiceCollectionExtensions.cs`

Register `IProductService` → `ProductService` as Transient.

---

### 5. ViewModel Layer — ProductsViewModel + ProductDialogViewModel

#### [NEW] `ShopERP.ViewModels/ProductsViewModel.cs`

Full MVVM ViewModel (modeled on `CustomersViewModel`):
- Stats cards: Total Products, Active Products, Low Stock, New This Month
- Search with 300ms debounce
- Pagination (15 items/page)
- Commands: Add, Edit, Deactivate, Refresh, NextPage, PrevPage, ExportCsv
- Dialog factory pattern (`ShowDialogAsync` delegate)
- Toast notification system

#### [NEW] `ShopERP.ViewModels/ProductDialogViewModel.cs`

Add/Edit dialog ViewModel (modeled on `CustomerDialogViewModel`):
- Form fields: Sku, Name, Category, UnitPrice, GstPercent, CurrentStock, ReorderLevel
- Client-side validation
- `RequestClose` event + `Confirmed` flag
- Save/Cancel commands

---

### 6. Presentation Layer — XAML Views

#### [NEW] `ShopERP/Views/Pages/ProductsPage.xaml` + `.xaml.cs`

Full page matching Customers pattern:
- Page header with title + Export CSV / Add Product buttons
- 4 stats cards (Total Products, Active, Low Stock, New This Month)
- Search toolbar with debounced input + Refresh button
- DataGrid with columns: Product (SKU + Name avatar), Category, Unit Price, GST %, Stock, Reorder Level, Status badge, Created date, Actions (Edit/Deactivate)
- Empty state display
- Loading overlay
- Pagination footer
- Toast notification overlay

Code-behind wires the dialog factory (same pattern as `CustomersPage.xaml.cs`).

#### [NEW] `ShopERP/Views/Dialogs/AddEditProductDialog.xaml` + `.xaml.cs`

Modal dialog for product add/edit:
- Row 1: SKU + Name
- Row 2: Category + Unit Price
- Row 3: GST % + Current Stock
- Row 4: Reorder Level
- Validation error display
- Save/Cancel buttons with theme-aware styling

---

### 7. Wiring — Navigation, DI, DataTemplates

#### [MODIFY] [NavigationService.cs](file:///d:/myProject/Shop/ShopERP.ViewModels/Navigation/NavigationService.cs)

Change `"Products"` case from `PlaceholderPageViewModel` to resolve `ProductsViewModel` from DI.

#### [MODIFY] [App.xaml.cs](file:///d:/myProject/Shop/ShopERP/App.xaml.cs)

Register `ProductsViewModel` as Transient in DI container.

#### [MODIFY] [App.xaml](file:///d:/myProject/Shop/ShopERP/App.xaml)

Add `DataTemplate` mapping `ProductsViewModel` → `ProductsPage`.

---

### 8. Documentation Update

#### [MODIFY] [Project-Documentation.md](file:///d:/myProject/Shop/Technical%20Docs/Project-Documentation.md)

Update line 1097 (`Product Management` row) from `⚠️ Partial` to `✅ Complete`, update notes, and update related sections:
- Section 9 (API docs) — add `IProductService` table
- Section 15.4 — move Products from Partial to Complete
- Section 15.5 — remove Products from Missing
- Section 16 — update status
- Section 17 (EPIC-003) — mark SHOP-031 through SHOP-034 as ✅

---

## Verification Plan

### Automated Tests
```powershell
dotnet build d:\myProject\Shop\ShopERP.slnx
dotnet test  d:\myProject\Shop\ShopERP.Tests
```

### Manual Verification
- Build compiles with zero errors
- All existing 9 tests still pass
- Navigation to "Products" sidebar item shows the new ProductsPage (not placeholder)
