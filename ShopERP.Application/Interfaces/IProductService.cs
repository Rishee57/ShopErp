using ShopERP.Application.DTOs;

namespace ShopERP.Application.Interfaces;

public interface IProductService
{
    // Reads
    Task<ProductDto?>                                     GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<ProductDto>>                       GetAllAsync(CancellationToken ct = default);
    Task<(IReadOnlyList<ProductDto> Items, int TotalCount)> GetPagedAsync(
        string searchQuery, int page, int pageSize, CancellationToken ct = default);
    Task<ProductStatsDto>                                 GetStatsAsync(CancellationToken ct = default);

    // Writes
    Task<(bool Success, string Message, int NewId)> CreateAsync(CreateProductDto dto, CancellationToken ct = default);
    Task<(bool Success, string Message)>            UpdateAsync(UpdateProductDto dto, CancellationToken ct = default);
    Task<(bool Success, string Message)>            DeactivateAsync(int id, CancellationToken ct = default);

    // Export
    Task<string> ExportToCsvAsync(CancellationToken ct = default);
}

/// <summary>Stats DTO consumed by the Products page stat cards.</summary>
public sealed class ProductStatsDto
{
    public int TotalProducts  { get; init; }
    public int ActiveProducts { get; init; }
    public int LowStockCount  { get; init; }
    public int NewThisMonth   { get; init; }
}
