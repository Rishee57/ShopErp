using System;
using System.Globalization;
using System.Windows.Data;

namespace ShopERP.Shared.Converters;

/// <summary>
/// Converts a bool to one of two strings.
/// ConverterParameter format: "TrueString|FalseString"
/// </summary>
public sealed class BoolToStringConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var parts = (parameter?.ToString() ?? "|").Split('|');
        var trueVal  = parts.Length > 0 ? parts[0] : string.Empty;
        var falseVal = parts.Length > 1 ? parts[1] : string.Empty;
        return value is true ? trueVal : falseVal;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
