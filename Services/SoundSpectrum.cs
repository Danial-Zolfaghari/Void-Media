using System.Numerics;
using System.Runtime.InteropServices;
using LibVLCSharp.Shared;
namespace VoidAudio.Services;

// A silent decoder reads the active file's PCM. It never replaces the audible output.
public sealed class SoundSpectrum : IDisposable
{
    private const int Size=2048, Rate=44100, BandCount=32;
    private MediaPlayer? decoder;
    private readonly SerialMediaQueue commands=new();
    private Task? disposeTask;
    private float[] published=new float[BandCount];
    private readonly object gate=new();
    private readonly double[] window=Enumerable.Range(0,Size).Select(i=>.5-.5*Math.Cos(2*Math.PI*i/(Size-1))).ToArray();
    private readonly Complex[] fft=new Complex[Size];
    private readonly float[] bands=new float[BandCount];
    private short[] samples=[];
    private Media? media;
    private bool paused, disposed;
    private float playbackRate=1f;
    private long lastSample;
    private void EnsureDecoder()
    {
        if(decoder!=null)return;decoder=new(MediaEngine.SharedContext);
        decoder.SetAudioCallbacks(ReadSamples,null,null,(_,_)=>Clear(),null);
        // VLC 3.x amem supplies native signed 16-bit PCM.
        decoder.SetAudioFormat("S16N",Rate,2);
    }
    public void Open(string path)
    {
        if(disposed)return;_=commands.Enqueue(()=>{
            if(disposed)return;EnsureDecoder();decoder!.Stop();decoder.Media=null;media?.Dispose();Clear();
            media=new Media(MediaEngine.SharedContext,new Uri(path));media.AddOption(":no-video");media.AddOption(":no-spu");
            decoder.Media=media;decoder.SetRate(playbackRate);paused=false;decoder.Play();
        });
    }
    public void SetPlaybackRate(float rate)
    {
        if(disposed||!float.IsFinite(rate)||rate<.5f||rate>2.5f)return;
        _=commands.Enqueue(()=>{if(disposed)return;playbackRate=rate;if(decoder!=null&&media!=null)decoder.SetRate(rate);});
    }
    public void Synchronize(double seconds,bool playing)
    {
        if(disposed)return;_=commands.Enqueue(()=>{
            if(disposed||media==null||decoder==null)return;
            if(paused==playing){decoder.SetPause(!playing);paused=!playing;if(paused)Clear();}
            if(playing&&decoder.IsSeekable&&Math.Abs(decoder.Time/1000d-seconds)>0.65){decoder.Time=(long)(seconds*1000);Clear();}
        });
    }
    public float[] Snapshot()=>Volatile.Read(ref published);
    private void Clear(){Volatile.Write(ref published,new float[BandCount]);}
    private void ReadSamples(IntPtr opaque,IntPtr data,uint count,long pts)
    {
        if(disposed||count==0||count>262144)return;
        int length=checked((int)count*2);
        lock(gate){
            if(samples.Length<length)samples=new short[length];
            Marshal.Copy(data,samples,0,length);
            int frames=Math.Min(Size,(int)count),start=(int)count-frames;
            for(int i=0;i<Size;i++){
                float mono=i<frames?(samples[(start+i)*2]+samples[(start+i)*2+1])/65536f:0;
                fft[i]=new Complex(float.IsFinite(mono)?mono*window[i]:0,0);
            }
            Transform(fft);
            for(int band=0;band<BandCount;band++){
                double low=55*Math.Pow(16000d/55,band/(double)BandCount),high=55*Math.Pow(16000d/55,(band+1d)/BandCount);
                int from=Math.Clamp((int)(low*Size/Rate),1,Size/2-1),to=Math.Clamp((int)(high*Size/Rate),from+1,Size/2);
                double peak=0;for(int bin=from;bin<to;bin++)peak=Math.Max(peak,fft[bin].Magnitude*4/Size);
                bands[band]=(float)Math.Clamp((20*Math.Log10(Math.Max(1e-8,peak))+72)/72,0,1);
            }
            lastSample=Environment.TickCount64;Volatile.Write(ref published,(float[])bands.Clone());
        }
    }
    internal static void Transform(Complex[] values)
    {
        int n=values.Length;
        for(int i=1,j=0;i<n;i++){int bit=n>>1;for(; (j&bit)!=0;bit>>=1)j^=bit;j^=bit;if(i<j)(values[i],values[j])=(values[j],values[i]);}
        for(int length=2;length<=n;length<<=1){
            var root=Complex.FromPolarCoordinates(1,-2*Math.PI/length);
            for(int start=0;start<n;start+=length){var factor=Complex.One;for(int j=0;j<length/2;j++){var even=values[start+j];var odd=values[start+j+length/2]*factor;values[start+j]=even+odd;values[start+j+length/2]=even-odd;factor*=root;}}
        }
    }
    public Task DisposeAsync(){if(disposeTask!=null)return disposeTask;disposed=true;disposeTask=commands.Enqueue(()=>{if(decoder==null)return;decoder.Stop();decoder.Media=null;media?.Dispose();decoder.Dispose();});MediaEngine.RegisterCleanup(disposeTask);return disposeTask;}
    public void Dispose()=>_=DisposeAsync();
}



