using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using VoidAudio.Services;

namespace VoidAudio;

// A composited WPF surface keeps overlays, rounded clipping and video-only fullscreen intact.
public sealed class VlcSurface : Image, IDisposable
{
    private readonly MediaEngine engine=new(true);
    private readonly object frameLock=new();
    private IntPtr allocation, pixels;
    private int width,height,stride,bufferSize,queued;
    private volatile bool disposed;
    public int MaxDecodeWidth {get;set;}
    internal bool AudioEnabled {get;set;} = true;
    private WriteableBitmap? bitmap;
    private Uri? source;
    public new Uri? Source {get=>source;set{source=value;engine.Close();base.Source=null;bitmap=null;NaturalVideoWidth=NaturalVideoHeight=0;if(value!=null)engine.Open(value, AudioEnabled);}}
    public Duration NaturalDuration=>engine.NaturalDuration;
    public int NaturalVideoWidth {get;private set;}
    public int NaturalVideoHeight {get;private set;}
    public TimeSpan Position {get=>engine.Position;set=>engine.Position=value;}
    public TimeSpan DecodedPosition=>TimeSpan.FromMilliseconds(Math.Max(0,engine.Native.Time));
    public double Volume {get=>engine.Volume;set=>engine.Volume=value;}
    public float PlaybackRate=>engine.PlaybackRate;
    public Task<bool> SetPlaybackRateAsync(float rate)=>engine.SetPlaybackRateAsync(rate);
    public event RoutedEventHandler? MediaOpened;
    public event RoutedEventHandler? MediaEnded;
    public event EventHandler<PlaybackErrorEventArgs>? MediaFailed;
    public VlcSurface()
    {
        Stretch=Stretch.Uniform;
        engine.MediaOpened+=(_,_)=>MediaOpened?.Invoke(this,new());
        engine.MediaEnded+=(_,_)=>MediaEnded?.Invoke(this,new());
        engine.MediaFailed+=(_,e)=>MediaFailed?.Invoke(this,e);
        engine.Native.SetVideoFormatCallbacks(Configure,null);
        engine.Native.SetVideoCallbacks(Lock,Unlock,Display);
    }
    private uint Configure(ref IntPtr opaque,IntPtr chroma,ref uint w,ref uint h,ref uint pitches,ref uint lines)
    {
        if(disposed||w==0||h==0||w>16384||h>16384)return 0;
        lock(frameLock) {
            ReleaseBuffer();NaturalVideoWidth=(int)w;NaturalVideoHeight=(int)h;
            if(MaxDecodeWidth>0&&w>MaxDecodeWidth){h=(uint)Math.Max(1,h*(double)MaxDecodeWidth/w);w=(uint)MaxDecodeWidth;}
            width=(int)w;height=(int)h;stride=(width*4+31)&~31;bufferSize=checked(stride*((height+31)&~31));
            allocation=Marshal.AllocHGlobal(bufferSize+31);pixels=new IntPtr((allocation.ToInt64()+31)&~31L);
            Marshal.Copy(new byte[]{(byte)'R',(byte)'V',(byte)'3',(byte)'2'},0,chroma,4);
            pitches=(uint)stride;lines=(uint)((height+31)&~31);
        }
        Dispatcher.BeginInvoke(new Action(()=>{if(!disposed&&source!=null)MediaOpened?.Invoke(this,new());}));
        return 1;
    }
    private IntPtr Lock(IntPtr opaque,IntPtr planes){Monitor.Enter(frameLock);Marshal.WriteIntPtr(planes,pixels);return IntPtr.Zero;}
    private void Unlock(IntPtr opaque,IntPtr picture,IntPtr planes)=>Monitor.Exit(frameLock);
    private void Display(IntPtr opaque,IntPtr picture)
    {
        if(Interlocked.Exchange(ref queued,1)!=0||Dispatcher.HasShutdownStarted)return;
        Dispatcher.BeginInvoke(DispatcherPriority.Render,new Action(()=>{
            try {
                if(disposed||source==null)return;
                lock(frameLock) {
                    if(pixels==IntPtr.Zero)return;
                    if(bitmap==null||bitmap.PixelWidth!=width||bitmap.PixelHeight!=height){bitmap=new WriteableBitmap(width,height,96,96,PixelFormats.Bgr32,null);base.Source=bitmap;}
                    bitmap.WritePixels(new Int32Rect(0,0,width,height),pixels,bufferSize,stride);
                }
            } finally {Interlocked.Exchange(ref queued,0);}
        }));
    }
    private void ReleaseBuffer(){if(allocation!=IntPtr.Zero)Marshal.FreeHGlobal(allocation);allocation=pixels=IntPtr.Zero;}
    public void Play()=>engine.Play();
    public void Pause()=>engine.Pause();
    public void Stop()=>engine.Stop();
    public void Close(){engine.Close();}
    private Task? disposeTask;
    public Task DisposeAsync(){if(disposeTask!=null)return disposeTask;disposed=true;return disposeTask=ReleaseAsync();}
    private async Task ReleaseAsync(){await engine.DisposeAsync().ConfigureAwait(false);lock(frameLock)ReleaseBuffer();}
    public void Dispose()=>_=DisposeAsync();
}
