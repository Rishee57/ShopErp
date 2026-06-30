using System.Text;
using Microsoft.Extensions.Logging;
using ShopERP.Application.DTOs;
using ShopERP.Application.Interfaces;
using ShopERP.Domain.Entities;
using ShopERP.Domain.Interfaces.Repositories;

namespace ShopERP.Application.Services;

/// <summary>Orchestrates product CRUD with validation and logging.</summary>
public sealed class ProductService : IProductService
{
    private readonly IProductRepository        _repo;
    private readonly ILogger<ProductService>   _logger;

    public ProductService(IProductRepository repo, ILogger<ProductService> logger)
    {
        _repo   = repo;
        _logger = logger;
    }

    // ── Reads ─────────────────────────────────────────────────────────────────

    public async Task<ProductDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var p = await _repo.GetByIdAsync(id, ct);
        return p is null ? null : Map(p);
    }

    public async Task<IReadOnlyList<ProductDto>> GetAllAsync(CancellationToken ct = default)
    {
        var list = await _repo.GetAllAsync(ct);
        return list.Select(Map).ToList().AsReadOnly();
    }

    public async Task<(IReadOnlyList<ProductDto> Items, int TotalCount)> GetPagedAsync(
        string searchQuery, int page, int pageSize, CancellationToken ct = default)
    {
        var (items, total) = await _repo.GetPagedAsync(searchQuery, page, pageSize, ct);
        return (items.Select(Map).ToList().AsReadOnly(), total);
    }

    public async Task<ProductStatsDto> GetStatsAsync(CancellationToken ct = default)
    {
        var stats = await _repo.GetStatsAsync(ct);
        return new ProductStatsDto
        {
            TotalProducts  = stats.TotalProducts,
            ActiveProducts = stats.ActiveProducts,
            LowStockCount  = stats.LowStockCount,
            NewThisMonth   = stats.NewThisMonth
        };
    }

    // ── Writes ────────────────────────────────────────────────────────────────

    public async Task<(bool Success, string Message, int NewId)> CreateAsync(
        CreateProductDto dto, CancellationToken ct = default)
    {
        // Validation
        var err = Validate(dto.Sku, dto.Name, dto.UnitPrice, dto.GstPercent);
        if (err is not null) return (false, err, 0);

        if (await _repo.SkuExistsAsync(dto.Sku, 0, ct))
            return (false, $"SKU '{dto.Sku}' already exists.", 0);

        var entity = new Product
        {
            Sku          = dto.Sku.Trim().ToUpperInvariant(),
            Name         = dto.Name.Trim(),
            Category     = dto.Category?.Trim(),
            UnitPrice    = dto.UnitPrice,
            GstPercent   = dto.GstPercent,
            CurrentStock = dto.CurrentStock,
            ReorderLevel = dto.ReorderLevel,
            IsActive     = true,
            CreatedAt    = DateTime.UtcNow
        };

        var newId = await _repo.CreateAsync(entity, ct);
        _logger.LogInformation("Product created: {Sku} — {Name} (id={Id})", entity.Sku, entity.Name, newId);
        return (true, "Product created successfully.", newId);
    }

    public async Task<(bool Success, string Message)> UpdateAsync(
        UpdateProductDto dto, CancellationToken ct = default)
    {
        var existing = await _repo.GetByIdAsync(dto.Id, ct);
        if (existing is null) return (false, "Product not found.");

        var err = Validate(dto.Sku, dto.Name, dto.UnitPrice, dto.GstPercent);
        if (err is not null) return (false, err);

        if (await _repo.SkuExistsAsync(dto.Sku, dto.Id, ct))
            return (false, $"SKU '{dto.Sku}' is already used by another product.");

        existing.Sku          = dto.Sku.Trim().ToUpperInvariant();
        existing.Name         = dto.Name.Trim();
        existing.Category     = dto.Category?.Trim();
        existing.UnitPrice    = dto.UnitPrice;
        existing.GstPercent   = dto.GstPercent;
        existing.ReorderLevel = dto.ReorderLevel;
        existing.UpdatedAt    = DateTime.UtcNow;

        await _repo.UpdateAsync(existing, ct);
        _logger.LogInformation("Product updated: id={Id}", dto.Id);
        return (true, "Product updated successfully.");
    }

    public async Task<(bool Success, string Message)> DeactivateAsync(int id, CancellationToken ct = default)
    {
        var existing = await _repo.GetByIdAsync(id, ct);
        if (existing is null) return (false, "Product not found.");

        await _repo.DeactivateAsync(id, ct);
        _logger.LogInformation("Product deactivated: id={Id}", id);
        return (true, "Product deactivated successfully.");
    }

    // ── Export ────────────────────────────────────────────────────────────────

    public async Task<string> ExportToCsvAsync(CancellationToken ct = default)
    {
        var all = await _repo.GetAllAsync(ct);
        var sb  = new StringBuilder();
        sb.AppendLine("SKU,Name,Category,UnitPrice,GstPercent,CurrentStock,ReorderLevel,IsActive,CreatedAt");
        foreach (var p in all)
        {
            sb.AppendLine(
                $"\"{p.Sku}\",\"{p.Name}\",\"{p.Category}\"," +
                $"{p.UnitPrice},{p.GstPercent}," +
                $"{p.CurrentStock},{p.ReorderLevel}," +
                $"\"{(p.IsActive ? "Active" : "Inactive")}\"," +
                $"\"{p.CreatedAt:yyyy-MM-dd}\"");
        }
        return sb.ToString();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string? Validate(string sku, string name, decimal unitPrice, decimal gstPercent)
    {
        if (string.IsNullOrWhiteSpace(sku))  return "SKU is required.";
        if (sku.Length > 50)                  return "SKU must be 50 characters or less.";
        if (string.IsNullOrWhiteSpace(name)) return "Product Name is required.";
        if (name.Length > 200)               return "Product Name must be 200 characters or less.";
        if (unitPrice < 0)                   return "Unit Price cannot be negative.";
        if (gstPercent < 0 || gstPercent > 100) return "GST Percent must be between 0 and 100.";
        return null;
    }

    private static ProductDto Map(Product p) => new()
    {
        Id           = p.Id,
        Sku          = p.Sku,
        Name         = p.Name,
        Category     = p.Category,
        UnitPrice    = p.UnitPrice,
        GstPercent   = p.GstPercent,
        CurrentStock = p.CurrentStock,
        ReorderLevel = p.ReorderLevel,
        IsActive     = p.IsActive,
        CreatedAt    = p.CreatedAt
    };
}
