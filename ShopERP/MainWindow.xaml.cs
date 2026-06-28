using System.Windows;
using ShopERP.ViewModels;

namespace ShopERP;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
            // DataContext is set via DI in App.OnStartup
    }
}
