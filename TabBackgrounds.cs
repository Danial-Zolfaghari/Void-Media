using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace VoidAudio;
public partial class MainWindow
{
    private readonly Dictionary<string,ImageBrush> tabBackgrounds=new();
    private void UpdateTabBackground()
    {
        if(ShellFrame==null)return;
        string key=view switch{"all" or "albums" or "collection"=>"music","videos" or "player"=>"videos","playlist" or "playlists"=>"playlists","favorites"=>"favorites","recent"=>"recent","watchlater"=>"watchlater","settings"=>"settings",_=>"dashboard"};
        if(!tabBackgrounds.TryGetValue(key,out var brush)){
            var image=new BitmapImage();image.BeginInit();image.UriSource=AssetUri($"Backgrounds/{key}.png");image.DecodePixelWidth=1600;image.CacheOption=BitmapCacheOption.OnLoad;image.EndInit();image.Freeze();
            brush=new ImageBrush(image){Stretch=Stretch.UniformToFill,Opacity=.75};brush.Freeze();tabBackgrounds[key]=brush;
        }
        ShellFrame.Background=brush;
    }
}
