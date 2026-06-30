using System.Windows;
using System.Windows.Input;
using ShopERP.ViewModels;

namespace ShopERP.Views;

public partial class RegisterWindow : Window
{
    public RegisterWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => UsernameBox.Focus();
    }

    // ── Drag the borderless window ───────────────────────────────────────────
    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1)
            DragMove();
    }

    // ── Sync PasswordBox → ViewModel.Password ────────────────────────────────
    private void PasswordField_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is RegisterViewModel vm)
            vm.Password = PasswordField.Password;
    }

    // ── Sync ConfirmPasswordBox → ViewModel.ConfirmPassword ──────────────────
    private void ConfirmPasswordField_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is RegisterViewModel vm)
            vm.ConfirmPassword = ConfirmPasswordField.Password;
    }
}
