using System.Globalization;
using System.Windows.Data;

namespace DiskSensePro.Converters;

[ValueConversion(typeof(double), typeof(string))]
public sealed class PercentageConverter : IValueConverter
{
    public static readonly PercentageConverter Instance = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is double d ? $"{d:F1}%" : "—";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
