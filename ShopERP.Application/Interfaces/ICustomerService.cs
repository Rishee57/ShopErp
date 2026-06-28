using ShopERP.Application.DTOs;

namespace ShopERP.Application.Interfaces;

public interface ICustomerService
{
    // Reads
    Task<CustomerDto?>                          GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<CustomerDto>>            GetAllAsync(CancellationToken ct = default);
    Task<(IReadOnlyList<CustomerDto> Items, int TotalCount)> GetPagedAsync(
        string searchQuery, int page, int pageSize, CancellationToken ct = default);
    Task<CustomerStatsDto>                      GetStatsAsync(CancellationToken ct = default);

    // Writes
    Task<(bool Success, string Message, int NewId)> CreateAsync(CreateCustomerDto dto, CancellationToken ct = default);
    Task<(bool Success, string Message)>            UpdateAsync(UpdateCustomerDto dto, CancellationToken ct = default);
    Task<(bool Success, string Message)>            DeactivateAsync(int id, CancellationToken ct = default);

    // Export
    Task<string> ExportToCsvAsync(CancellationToken ct = default);
}
