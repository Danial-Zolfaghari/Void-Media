using LibVLCSharp.Shared;
using System.Windows;
using System.Windows.Threading;
using VlcPlayer = LibVLCSharp.Shared.MediaPlayer;

namespace VoidAudio.Services;

public sealed class PlaybackErrorEventArgs : EventArgs
{
    public Exception ErrorException { get; } = new InvalidOperationException("This media could not be decoded. The file may be damaged, protected, or use an unsupported codec.");
}

// Events are marshalled asynchronously: stopping VLC inside its callback thread deadlocks.
public sealed class MediaEngine : IDisposable
{
    private static readonly Lazy<LibVLC> Context = new(() => {
        Core.Initialize();
        var context=new LibVLC("--ignore-config", "--no-video-title-show", "--no-snapshot-preview", "--no-metadata-network-access", "--audio-time-stretch");
        return context;
    });
    public static LibVLC SharedContext => Context.Value;
    private static int contextDisposed;
    private static readonly System.Collections.Concurrent.ConcurrentBag<Task> AuxiliaryCleanup=new();
    public static void RegisterCleanup(Task task)=>AuxiliaryCleanup.Add(task);
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<MediaEngine,byte> Engines=new();
    private readonly SerialMediaQueue commands=new();
    private Task? disposeTask;
    private readonly object disposeGate=new();
    private int activeGeneration;
    public Task DrainAsync()=>commands.DrainAsync();
    public static void ShutdownContext(){Task.WhenAll(AuxiliaryCleanup).GetAwaiter().GetResult();Task.WhenAll(Engines.Keys.Select(e=>e.DisposeAsync())).GetAwaiter().GetResult();if(Context.IsValueCreated&&Interlocked.Exchange(ref contextDisposed,1)==0)Context.Value.Dispose();}
    public VlcPlayer Native { get; }
    private readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
    private readonly bool video;
    private Media? media;
    private int generation;
    private bool opened;
    private float playbackRate=1f;
    private volatile bool disposed;
    private double volume = .65;
    private TimeSpan position;
    private long seekRevision;
    private long seekDeadline;
    private bool awaitingSeek;
    public Duration NaturalDuration { get; private set; } = Duration.Automatic;
    public event EventHandler? MediaOpened;
    public event EventHandler? MediaEnded;
    public event EventHandler<PlaybackErrorEventArgs>? MediaFailed;
    public MediaEngine(bool video = false)
    {
        this.video=video; Native=new VlcPlayer(SharedContext);Engines.TryAdd(this,0);
        Native.LengthChanged += (_,e) => Post(() => {
            if(e.Length<=0)return;
            NaturalDuration=new Duration(TimeSpan.FromMilliseconds(e.Length));
            if(!opened){opened=true;QueueVolume();MediaOpened?.Invoke(this,EventArgs.Empty);}
        });
        Native.TimeChanged += (_,e) => {long revision=Interlocked.Read(ref seekRevision);Post(() => {if(revision==Interlocked.Read(ref seekRevision))ApplyNativePosition(e.Time);});};
        Native.Playing += (_,_) => Post(QueueVolume);
        Native.EndReached += (_,_) => Post(() => MediaEnded?.Invoke(this,EventArgs.Empty));
        Native.EncounteredError += (_,_) => Post(() => MediaFailed?.Invoke(this,new()));
    }
    private void Post(Action action)
    {
        int token=Volatile.Read(ref activeGeneration);
        if(dispatcher.HasShutdownStarted)return;
        dispatcher.BeginInvoke(new Action(() => {if(!disposed&&token==generation&&media!=null)action();}));
    }
    private void QueueVolume(){if(!disposed)_=commands.Enqueue(()=>{if(!disposed)Native.Volume=(int)Math.Round(volume*100);});}
    public double Volume { get=>volume; set {volume=Math.Clamp(value,0,1);QueueVolume();} }
    public float PlaybackRate=>Volatile.Read(ref playbackRate);
    public Task<bool> SetPlaybackRateAsync(float rate)
    {
        if(!float.IsFinite(rate)||rate<.5f||rate>2.5f)return Task.FromResult(false);
        return commands.EnqueueResult(()=>{
            if(disposed)return false;
            Volatile.Write(ref playbackRate,rate);
            return media==null||Native.SetRate(rate)==0;
        });
    }
    public TimeSpan Position { get=>position; set {
        Interlocked.Increment(ref seekRevision);position=value;awaitingSeek=true;seekDeadline=Environment.TickCount64+1500;
        long revision=Interlocked.Read(ref seekRevision);if(!disposed)_=commands.Enqueue(()=>{if(!disposed&&revision==Interlocked.Read(ref seekRevision))Native.Time=(long)Math.Max(0,value.TotalMilliseconds);});
    } }
    private void ApplyNativePosition(long milliseconds)
    {
        var reported=TimeSpan.FromMilliseconds(Math.Max(0,milliseconds));
        // Retain the chosen timeline point until VLC acknowledges the asynchronous seek.
        if(awaitingSeek && Environment.TickCount64<seekDeadline && Math.Abs((reported-position).TotalMilliseconds)>500)return;
        awaitingSeek=false;position=reported;
    }
    private void ResetTimeline(){Interlocked.Increment(ref seekRevision);awaitingSeek=false;position=TimeSpan.Zero;NaturalDuration=Duration.Automatic;opened=false;}
    private void CloseCore(){Native.Stop();Native.Media=null;media?.Dispose();media=null;}
    public void Open(Uri source, bool audioEnabled = true)
    {
        if(disposed)return;int token=Interlocked.Increment(ref generation);ResetTimeline();
        _=commands.Enqueue(()=>{
            if(disposed||token!=generation)return;
            CloseCore();Volatile.Write(ref activeGeneration,token);media=new Media(SharedContext,source);
            if(!video)media.AddOption(":no-video");
            if(!audioEnabled)media.AddOption(":no-audio");
            Native.Media=media;
            Native.SetRate(PlaybackRate);
        });
    }
    public void Play(){if(disposed)return;int token=generation;_=commands.Enqueue(()=>{if(!disposed&&token==generation&&media!=null){Native.Play();Native.SetRate(PlaybackRate);}});}
    public void Pause(){if(disposed)return;int token=generation;_=commands.Enqueue(()=>{if(!disposed&&token==generation&&media!=null)Native.SetPause(true);});}
    public void Stop(){if(disposed)return;Interlocked.Increment(ref seekRevision);awaitingSeek=false;position=TimeSpan.Zero;_=commands.Enqueue(()=>{if(!disposed)Native.Stop();});}
    public void Close(){if(disposed)return;Interlocked.Increment(ref generation);ResetTimeline();_=commands.Enqueue(CloseCore);}
    public Task DisposeAsync(){
        lock(disposeGate){
            if(disposeTask!=null)return disposeTask;
            disposed=true;Interlocked.Increment(ref generation);
            return disposeTask=commands.Enqueue(()=>{CloseCore();Native.Dispose();Engines.TryRemove(this,out _);});
        }
    }
    public void Dispose()=>_=DisposeAsync();
}
