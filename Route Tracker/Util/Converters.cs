using System.Globalization;
using System.Windows.Data;

namespace RouteTracker.Util
{
    /// <summary>Turns true into false and the other way round. Used to disable a control while something is busy.</summary>
    public sealed class InverseBooleanConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is bool b ? !b : value;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => value is bool b ? !b : value;
    }
}
