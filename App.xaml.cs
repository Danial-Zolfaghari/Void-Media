using System.Windows;
using System.Diagnostics;
using System.Runtime.InteropServices;
using VoidAudio.Services;
namespace VoidAudio;
public partial class App : Application
{
    private Mutex? singleInstanceMutex;

    private static void TraceStartup(string stage){
        string? path=Environment.GetEnvironmentVariable("VOID_STARTUP_TRACE");if(string.IsNullOrEmpty(path))return;
        try{System.IO.File.AppendAllText(path,$"{stage}: {(DateTime.UtcNow-System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime()).TotalMilliseconds:0.0} ms\n");}catch(System.IO.IOException){}
    }
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        singleInstanceMutex = new Mutex(true, "Local\\VOID.Audio.SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            ActivateExistingInstance();
            Shutdown();
            return;
        }

        TraceStartup("managed startup");
        try {
            await Task.Run(()=>MediaEngine.SharedContext);TraceStartup("VLC initialized");
            if(Dispatcher.HasShutdownStarted)return;
            var window=new MainWindow();TraceStartup("window constructed");MainWindow=window;window.ContentRendered+=(_,_)=>TraceStartup("content rendered");window.Show();window.OpenMediaArguments(e.Args);
        } catch(Exception error) {
            MessageBox.Show("The media player could not start.\n\n"+error.GetBaseException().Message,"VOID Media",MessageBoxButton.OK,MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        MediaEngine.ShutdownContext();
        try { singleInstanceMutex?.ReleaseMutex(); } catch (ApplicationException) { }
        singleInstanceMutex?.Dispose();
        singleInstanceMutex = null;
        base.OnExit(e);
    }

    private static void ActivateExistingInstance()
    {
        try
        {
            var process = Process.GetProcessesByName("VOID.Audio")
                .Where(p => p.Id != Environment.ProcessId)
                .OrderByDescending(p => p.StartTime)
                .FirstOrDefault();
            if (process is null) return;

            var targetProcessId = process.Id;
            EnumWindows((handle, _) =>
            {
                GetWindowThreadProcessId(handle, out var ownerProcessId);
                if (ownerProcessId != targetProcessId) return true;
                ShowWindow(handle, IsIconic(handle) ? Restore : ShowNormal);
                SetForegroundWindow(handle);
                return false;
            }, IntPtr.Zero);
        }
        catch
        {
            // The second process still exits if Windows denies foreground activation.
        }
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    private const int ShowNormal = 1;
    private const int Restore = 9;
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
}
