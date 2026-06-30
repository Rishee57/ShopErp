using ShopERP.Domain.Entities;

namespace ShopERP.Domain.Interfaces.Repositories;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Product?> GetBySkuAsync(string sku, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetLowStockAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Product>> SearchAsync(string query, CancellationToken ct = default);
    Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
        string searchQuery, int page, int pageSize, CancellationToken ct = default);
    Task<ProductStats> GetStatsAsync(CancellationToken ct = default);
    Task<int> CreateAsync(Product product, CancellationToken ct = default);
    Task<bool> UpdateAsync(Product product, CancellationToken ct = default);
    Task<bool> UpdateStockAsync(int id, int newStock, CancellationToken ct = default);
    Task<bool> DeactivateAsync(int id, CancellationToken ct = default);
    Task<bool> SkuExistsAsync(string sku, int excludeId = 0, CancellationToken ct = default);
}

/// <summary>Aggregated stats used by the Products dashboard cards.</summary>
public record ProductStats(
    int TotalProducts,
    int ActiveProducts,
    int LowStockCount,
    int NewThisMonth);
