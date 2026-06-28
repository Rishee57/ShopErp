using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace ShopERP.Shared.Converters;

/// <summary>
/// Converts bool to Visibility.
/// Pass ConverterParameter="Inverse" to flip: true→Collapsed, false→Visible.
/// </summary>
public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var isTrue   = value is true;
        var inverse  = parameter is string s && s.Equals("Inverse", StringComparison.OrdinalIgnoreCase);
        return (isTrue ^ inverse) ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value is Visibility.Visible;
}
