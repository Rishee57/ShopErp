using System.Threading.Tasks;
using System.Windows.Controls;
using ShopERP.ViewModels;
using ShopERP.Views.Dialogs;

namespace ShopERP.Views.Pages;

public partial class ProductsPage : UserControl
{
    public ProductsPage()
    {
        InitializeComponent();

        // Wire dialog factory once DataContext is set
        DataContextChanged += (_, _) =>
        {
            if (DataContext is ProductsViewModel vm)
            {
                vm.ShowDialogAsync = async (dialogVm) =>
                {
                    var dialog = new AddEditProductDialog
                    {
                        DataContext = dialogVm,
                        Owner = System.Windows.Application.Current.MainWindow
                    };

                    var tcs = new TaskCompletionSource<bool>();
                    dialogVm.RequestClose += _ => { dialog.Close(); tcs.TrySetResult(true); };
                    dialog.ShowDialog();
                    await tcs.Task;
                };
            }
        };
    }
}
