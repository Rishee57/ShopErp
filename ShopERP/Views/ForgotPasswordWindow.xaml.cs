using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using ShopERP.ViewModels;

namespace ShopERP.Views;

public partial class ForgotPasswordWindow : Window
{
    public ForgotPasswordWindow()
    {
        InitializeComponent();
    }

    // ── Drag the borderless window ───────────────────────────────────────────
    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1)
            DragMove();
    }

    // ── Sync PasswordBox → ViewModel ─────────────────────────────────────────
    private void NewPasswordField_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is ForgotPasswordViewModel vm)
            vm.NewPassword = NewPasswordField.Password;
    }

    private void ConfirmNewPasswordField_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is ForgotPasswordViewModel vm)
            vm.ConfirmNewPassword = ConfirmNewPasswordField.Password;
    }
}

/// <summary>
/// Converter that returns 1.0 opacity if CurrentStep >= the target Step, otherwise 0.3.
/// Used for the step progress line indicators.
/// </summary>
public class StepToOpacityConverter : IValueConverter
{
    public int Step { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int current && current >= Step)
            return 1.0;
        return 0.3;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
