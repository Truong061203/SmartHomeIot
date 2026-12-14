using System.Globalization;
using System.Windows.Data;

namespace SmartHome.Converters;

public sealed class DaoBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is not true;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => value is not true;
}
