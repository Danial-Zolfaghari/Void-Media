namespace VoidAudio.Services;
// Native libVLC controls are ordered on a worker; a slow device cannot stall WPF input.
internal sealed class SerialMediaQueue
{
    private readonly object gate=new();
    private Task tail=Task.CompletedTask;
    public Task Enqueue(Action action){lock(gate){return tail=tail.ContinueWith(_=>action(),CancellationToken.None,TaskContinuationOptions.None,TaskScheduler.Default);}}
    public Task<T> EnqueueResult<T>(Func<T> action){lock(gate){var next=tail.ContinueWith(_=>action(),CancellationToken.None,TaskContinuationOptions.None,TaskScheduler.Default);tail=next;return next;}}
    public Task DrainAsync(){lock(gate)return tail;}
}
