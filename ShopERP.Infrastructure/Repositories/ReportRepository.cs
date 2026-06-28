using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using ShopERP.Application.Interfaces;
using ShopERP.Domain.Entities;

namespace ShopERP.Infrastructure.Repositories;

/// <summary>
/// SQLite‑backed implementation of <see cref="IReportRepository"/>.
/// </summary>
public sealed class ReportRepository : IReportRepository
{
    private readonly string _connectionString;

    public ReportRepository(string connectionString) => _connectionString = connectionString;

    public async Task<DashboardKpis> GetDashboardKpisAsync()
    {
        var kpis = new DashboardKpis();

        try
        {
            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync();

            // TodaySales
            var todayCmd = conn.CreateCommand();
            todayCmd.CommandText = @"
                SELECT IFNULL(SUM(GrandTotal),0)
                FROM Invoices
                WHERE DATE(IssuedAt) = DATE('now','localtime');";
            var today = await todayCmd.ExecuteScalarAsync();
            kpis.TodaySales = $"INR {Convert.ToDouble(today):N0}";

            // MonthlySales
            var monthCmd = conn.CreateCommand();
            monthCmd.CommandText = @"
                SELECT IFNULL(SUM(GrandTotal),0)
                FROM Invoices
                WHERE strftime('%Y-%m', IssuedAt) = strftime('%Y-%m','now','localtime');";
            var month = await monthCmd.ExecuteScalarAsync();
            kpis.MonthlySales = $"INR {Convert.ToDouble(month):N0}";

            // PendingPayments
            var pendingCmd = conn.CreateCommand();
            pendingCmd.CommandText = @"
                SELECT IFNULL(SUM(GrandTotal),0)
                FROM Invoices
                WHERE Status <> 'Paid';";
            var pending = await pendingCmd.ExecuteScalarAsync();
            kpis.PendingPayments = $"INR {Convert.ToDouble(pending):N0}";

            // LowStock
            try
            {
                var lowCmd = conn.CreateCommand();
                lowCmd.CommandText = @"
                    SELECT COUNT(*)
                    FROM Products
                    WHERE CurrentStock <= ReorderLevel;";
                var low = await lowCmd.ExecuteScalarAsync();
                kpis.LowStock = $"{low} Items";
            }
            catch
            {
                kpis.LowStock = "0 Items";
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ReportRepository] GetDashboardKpisAsync error: {ex}");
        }

        return kpis;
    }

    public async Task<IReadOnlyCollection<Invoice>> GetRecentInvoicesAsync(int take = 10)
    {
        var list = new List<Invoice>();
        try
        {
            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync();

            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT InvoiceNo, CustomerName, IssuedAt, GrandTotal, Status
                FROM Invoices
                ORDER BY IssuedAt DESC
                LIMIT @take;";
            cmd.Parameters.AddWithValue("@take", take);

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                // IssuedAt is stored as TEXT in SQLite, so read as string and parse
                var issuedAtText = reader.GetString(2);
                DateTime.TryParse(issuedAtText, out var issuedAt);

                list.Add(new Invoice
                {
                    InvoiceNo    = reader.GetString(0),
                    CustomerName = reader.GetString(1),
                    IssuedAt     = issuedAt,
                    GrandTotal   = Convert.ToDecimal(reader.GetDouble(3)),
                    Status       = reader.GetString(4)
                });
            }
        }
        catch (Exception ex)
        {
            // Log for debugging — will show in Output window
            System.Diagnostics.Debug.WriteLine($"[ReportRepository] GetRecentInvoicesAsync error: {ex}");
        }
        return list;
    }
}
