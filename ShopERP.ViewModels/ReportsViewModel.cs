using ShopERP.Shared.Mvvm;

namespace ShopERP.ViewModels;

public sealed class ReportsViewModel : BaseViewModel
{
    public string DailySales    => "INR 42,530";
    public string MonthlyProfit => "INR 2,14,200";
    public string StockReport   => "1,248 SKUs";
    public string GstSummary    => "INR 86,430";
}
