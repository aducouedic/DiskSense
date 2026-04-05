using System.Globalization;
using System.Windows.Data;

namespace DiskSensePro.Converters;

[ValueConversion(typeof(object), typeof(IEnumerable<object>))]
public sealed class SingleItemConverter : IValueConverter
{
    public static readonly SingleItemConverter Instance = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is null ? Array.Empty<object>() : new[] { value };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
