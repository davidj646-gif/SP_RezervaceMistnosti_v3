using System.Globalization;
using System.Windows.Data;

namespace SP_RezervaceMistnosti.Converters
{
    public sealed class FiltrTerminuConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            Equals(value, parameter);

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            value is true ? parameter : Binding.DoNothing;
    }
}
