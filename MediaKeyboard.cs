using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
namespace VoidAudio;
public partial class MainWindow
{
    [DllImport("user32.dll",SetLastError=true)] private static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    private HwndSource? mediaKeySource;
    private readonly List<int> registeredMediaKeys=[];
    private void InitializeMediaKeys()
    {
        SourceInitialized+=(_,_)=>{
            mediaKeySource=HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
            mediaKeySource?.AddHook(MediaKeyMessage);
            foreach(var (id,key) in new[]{(0x5601,0xB3u),(0x5602,0xB0u),(0x5603,0xB1u),(0x5604,0xB2u)})
                if(RegisterHotKey(mediaKeySource!.Handle,id,0x4000,key))registeredMediaKeys.Add(id);
        };
        Closed+=(_,_)=>{if(mediaKeySource==null)return;foreach(int id in registeredMediaKeys)UnregisterHotKey(mediaKeySource.Handle,id);mediaKeySource.RemoveHook(MediaKeyMessage);};
    }
    private IntPtr MediaKeyMessage(IntPtr hwnd,int message,IntPtr wParam,IntPtr lParam,ref bool handled)
    {
        int command=message switch {
            0x0312=>wParam.ToInt32() switch {0x5601=>14,0x5602=>11,0x5603=>12,0x5604=>13,_=>0},
            0x0319=>(int)((lParam.ToInt64()>>16)&0x7FF),_=>0};
        if(HandleMediaCommand(command)){handled=true;return new IntPtr(1);}return IntPtr.Zero;
    }
    private bool HandleMediaCommand(int command)
    {
        switch(command){
            case 14:PlayPause_Click(this,new RoutedEventArgs());break;
            case 11:Next_Click(this,new RoutedEventArgs());break;
            case 12:Previous_Click(this,new RoutedEventArgs());break;
            case 13:if(playing)PlayPause_Click(this,new RoutedEventArgs());break;
            case 46:if(!playing)PlayPause_Click(this,new RoutedEventArgs());break;
            case 47:if(playing)PlayPause_Click(this,new RoutedEventArgs());break;
            default:return false;
        }
        return true;
    }
}
