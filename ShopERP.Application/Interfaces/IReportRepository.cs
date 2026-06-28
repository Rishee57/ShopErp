using System.Collections.Generic;
using System.Threading.Tasks;
using ShopERP.Domain.Entities;

namespace ShopERP.Application.Interfaces;

/// <summary>
/// Simple DTO for dashboard KPI values.
/// </summary>
public sealed class DashboardKpis
{
    public string TodaySales       { get; set; } = "0";
    public string MonthlySales     { get; set; } = "0";
    public string PendingPayments  { get; set; } = "0";
    public string LowStock         { get; set; } = "0";
}

/// <summary>
/// Provides read‑only reporting data required by the UI.
/// </summary>
public interface IReportRepository
{
    /// <summary>
    /// Returns KPI values needed for the dashboard.
    /// </summary>
    Task<DashboardKpis> GetDashboardKpisAsync();

    /// <summary>
    /// Returns the most recent invoices for the dashboard grid.
    /// </summary>
    Task<IReadOnlyCollection<Invoice>> GetRecentInvoicesAsync(int take = 10);
}
