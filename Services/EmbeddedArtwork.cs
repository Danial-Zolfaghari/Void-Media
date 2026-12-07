using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace VoidAudio.Services;
public static class EmbeddedArtwork
{
    public static ImageSource? Read(string path)
    {
        try {
            using var file=TagLib.File.Create(path);
            var art=file.Tag.Pictures.FirstOrDefault(p=>p.Type==TagLib.PictureType.FrontCover)??file.Tag.Pictures.FirstOrDefault();
            if(art==null||art.Data.Count>16*1024*1024)return null;
            using var stream=new MemoryStream(art.Data.Data,false);
            var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.DecodePixelWidth=500;image.StreamSource=stream;image.EndInit();image.Freeze();return image;
        } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or TagLib.CorruptFileException or TagLib.UnsupportedFormatException or NotSupportedException or ArgumentException or FileFormatException) {return null;}
    }
}
