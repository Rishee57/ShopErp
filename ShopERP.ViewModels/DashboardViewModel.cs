using System.Collections.ObjectModel;
using System.Threading.Tasks;
using ShopERP.Application.Interfaces;
using ShopERP.Domain.Entities;
using ShopERP.Shared.Mvvm;

namespace ShopERP.ViewModels;

public sealed class DashboardViewModel : BaseViewModel
{
    private readonly IReportRepository _reportRepo;

    public DashboardViewModel(IReportRepository reportRepo)
    {
        _reportRepo = reportRepo;
        RecentInvoices = new ObservableCollection<Invoice>();
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        var kpis = await _reportRepo.GetDashboardKpisAsync();
        TodaySales      = kpis.TodaySales;
        MonthlySales    = kpis.MonthlySales;
        PendingPayments = kpis.PendingPayments;
        LowStock        = kpis.LowStock;

        var invoices = await _reportRepo.GetRecentInvoicesAsync();
        RecentInvoices.Clear();
        foreach (var inv in invoices)
        {
            RecentInvoices.Add(inv);
        }
    }

    // Refresh command bound to UI
    public System.Windows.Input.ICommand RefreshCommand => new RelayCommand(async _ => await LoadAsync());

    private string _todaySales = "Loading…";
    public string TodaySales
    {
        get => _todaySales;
        set => SetProperty(ref _todaySales, value);
    }

    private string _monthlySales = "Loading…";
    public string MonthlySales
    {
        get => _monthlySales;
        set => SetProperty(ref _monthlySales, value);
    }

    private string _pendingPayments = "Loading…";
    public string PendingPayments
    {
        get => _pendingPayments;
        set => SetProperty(ref _pendingPayments, value);
    }

    private string _lowStock = "Loading…";
    public string LowStock
    {
        get => _lowStock;
        set => SetProperty(ref _lowStock, value);
    }

    public ObservableCollection<Invoice> RecentInvoices { get; }
}
