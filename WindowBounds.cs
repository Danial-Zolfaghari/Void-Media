using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
namespace VoidAudio;
public partial class MainWindow
{
    [StructLayout(LayoutKind.Sequential)] private struct BoundsPoint { public int X,Y; }
    [StructLayout(LayoutKind.Sequential)] private struct BoundsRect { public int Left,Top,Right,Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct MonitorBounds { public int Size; public BoundsRect Monitor,Work; public uint Flags; }
    [StructLayout(LayoutKind.Sequential)] private struct MinMaxBounds { public BoundsPoint Reserved,MaxSize,MaxPosition,MinTrack,MaxTrack; }
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr window,uint flags);
    [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr monitor,ref MonitorBounds info);
    private void InitializeWindowBounds()
    {
        SourceInitialized+=(_,_)=>HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(WindowBoundsMessage);
        StateChanged+=(_,_)=>{
            // WindowChrome retains the invisible resize frame when maximized.
            var frame=SystemParameters.WindowResizeBorderThickness;
            ShellFrame.Margin=WindowState==WindowState.Maximized?frame:new Thickness(0);
            ShellFrame.CornerRadius=WindowState==WindowState.Maximized?new CornerRadius(0):new CornerRadius(20);
        };
    }
    private IntPtr WindowBoundsMessage(IntPtr hwnd,int message,IntPtr wParam,IntPtr lParam,ref bool handled)
    {
        if(message!=0x0024)return IntPtr.Zero;
        var monitor=new MonitorBounds{Size=Marshal.SizeOf<MonitorBounds>()};
        if(!GetMonitorInfo(MonitorFromWindow(hwnd,2),ref monitor))return IntPtr.Zero;
        var limits=Marshal.PtrToStructure<MinMaxBounds>(lParam);
        limits.MaxPosition=new BoundsPoint{X=monitor.Work.Left-monitor.Monitor.Left,Y=monitor.Work.Top-monitor.Monitor.Top};
        limits.MaxSize=new BoundsPoint{X=monitor.Work.Right-monitor.Work.Left,Y=monitor.Work.Bottom-monitor.Work.Top};
        Marshal.StructureToPtr(limits,lParam,false);handled=true;return IntPtr.Zero;
    }
}
