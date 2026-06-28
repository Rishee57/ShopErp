using ShopERP.Domain.Entities;

namespace ShopERP.Domain.Interfaces.Repositories;

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Customer?> GetByCodeAsync(string code, CancellationToken ct = default);
    Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Customer>> SearchAsync(string query, CancellationToken ct = default);
    Task<(IReadOnlyList<Customer> Items, int TotalCount)> GetPagedAsync(
        string searchQuery, int page, int pageSize, CancellationToken ct = default);
    Task<CustomerStats> GetStatsAsync(CancellationToken ct = default);
    Task<int>  CreateAsync(Customer customer, CancellationToken ct = default);
    Task<bool> UpdateAsync(Customer customer, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
    Task<bool> ExistsAsync(string code, int excludeId = 0, CancellationToken ct = default);
}

/// <summary>Aggregated stats used by the Customers dashboard cards.</summary>
public record CustomerStats(
    int TotalCustomers,
    int ActiveCustomers,
    decimal PendingBalance,
    int NewThisMonth);
