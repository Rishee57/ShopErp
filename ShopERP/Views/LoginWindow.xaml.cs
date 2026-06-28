using System.Windows;
using System.Windows.Input;
using ShopERP.ViewModels;

namespace ShopERP.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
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
        if (DataContext is LoginViewModel vm)
            vm.Password = PasswordField.Password;
    }

    // ── Enter key → Login ────────────────────────────────────────────────────
    private void InputField_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        if (DataContext is LoginViewModel { LoginCommand: { } cmd } && cmd.CanExecute(null))
            cmd.Execute(null);
    }
}
