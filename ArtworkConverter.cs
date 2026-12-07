using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using System.Windows.Media;
using VoidAudio.Models;
namespace VoidAudio;
public sealed class ArtworkConverter : IValueConverter
{
    private readonly ConditionalWeakTable<Track,ImageSource> cache = new();
    public object? Convert(object value,Type targetType,object parameter,CultureInfo culture) => value is Track t ? MainWindow.TrackArt(t) : null;
    public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>Binding.DoNothing;
}
