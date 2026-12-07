using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
namespace VoidAudio.Services;
public static class VideoThumbnails
{
    private static readonly SemaphoreSlim Gate = new(1);
    public static string CachePath(string path)
    {
        var f = new FileInfo(path);
        string key = path.ToUpperInvariant() + (f.Exists ? $"|{f.Length}|{f.LastWriteTimeUtc.Ticks}" : "");
        return Path.Combine(DataPaths.Root, "Thumbnails", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))) + ".png");
    }
    // A separate STA owns thumbnail decoding. Native cleanup never blocks the player UI.
    private static readonly Lazy<Task<System.Windows.Threading.Dispatcher>> Worker=new(()=>{
        var ready=new TaskCompletionSource<System.Windows.Threading.Dispatcher>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread=new Thread(()=>{ready.SetResult(System.Windows.Threading.Dispatcher.CurrentDispatcher);System.Windows.Threading.Dispatcher.Run();}){IsBackground=true,Name="VOID artwork worker"};thread.SetApartmentState(ApartmentState.STA);thread.Start();return ready.Task;
    });
    public static async Task<bool> EnsureAsync(string path){var dispatcher=await Worker.Value;return await dispatcher.InvokeAsync(()=>ExtractAsync(path)).Task.Unwrap();}
    private static async Task<bool> ExtractAsync(string path)
    {
        await Gate.WaitAsync();
        try
        {
            string target = CachePath(path);
            if(File.Exists(target)) return true;
            using var surface = new VlcSurface { MaxDecodeWidth=480, AudioEnabled=false, Source = new Uri(path) };
            surface.Play();
            for(int i=0;i<100;i++)
            {
                await Task.Delay(100);
                if(((Image)surface).Source is BitmapSource frame && surface.DecodedPosition.TotalSeconds >= .4)
                {
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(frame));
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    string temp = target + ".tmp";
                    using(var stream = File.Create(temp)) encoder.Save(stream);
                    File.Move(temp,target,true);
                    return true;
                }
            }
            return false;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException) { return false; }
        finally { Gate.Release(); }
    }
}
