using ShopERP.Domain.Interfaces.Repositories;

namespace ShopERP.Application.DTOs;

/// <summary>Dashboard statistics for the Customers page header cards.</summary>
public sealed class CustomerStatsDto
{
    public int     TotalCustomers  { get; init; }
    public int     ActiveCustomers { get; init; }
    public decimal PendingBalance  { get; init; }
    public int     NewThisMonth    { get; init; }

    public static CustomerStatsDto FromDomain(CustomerStats s) => new()
    {
        TotalCustomers  = s.TotalCustomers,
        ActiveCustomers = s.ActiveCustomers,
        PendingBalance  = s.PendingBalance,
        NewThisMonth    = s.NewThisMonth
    };
}
