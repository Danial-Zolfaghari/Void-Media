using System.Globalization;
using System.Windows.Data;
namespace VoidAudio;
public sealed class RowNumberConverter : IValueConverter {
    public object Convert(object value,Type targetType,object parameter,CultureInfo culture) => value is int number?(number+1).ToString(culture):"";
    public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture) => Binding.DoNothing;
}
