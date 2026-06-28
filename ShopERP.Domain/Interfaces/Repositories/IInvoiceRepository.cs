using ShopERP.Domain.Entities;

namespace ShopERP.Domain.Interfaces.Repositories;

public interface IInvoiceRepository
{
    Task<Invoice?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Invoice>> GetRecentAsync(int count = 20, CancellationToken ct = default);
    Task<IReadOnlyList<Invoice>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default);
    Task<decimal> GetTodayTotalAsync(CancellationToken ct = default);
    Task<decimal> GetMonthTotalAsync(int year, int month, CancellationToken ct = default);
    Task<int> CreateAsync(Invoice invoice, CancellationToken ct = default);
    Task<bool> UpdateStatusAsync(int id, string status, CancellationToken ct = default);
    Task<string> GenerateNextInvoiceNoAsync(CancellationToken ct = default);
}
