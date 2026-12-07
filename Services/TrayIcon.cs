using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
namespace VoidAudio.Services;

// Native notification icon only; the menu is rendered by our WPF UI.
internal sealed class TrayIcon : IDisposable
{
    private const int CallbackMessage=0x8000+83;
    private readonly HwndSource source;
    private readonly uint taskbarCreated=RegisterWindowMessage("TaskbarCreated");
    private NotifyIconData data;
    private bool disposed;
    public bool Available {get;private set;}
    public event Action? OpenRequested;
    public event Action? MenuRequested;
    public TrayIcon(Window window)
    {
        source=HwndSource.FromHwnd(new WindowInteropHelper(window).Handle)!;
        string temporary=Path.Combine(Path.GetTempPath(),"void-tray-"+Guid.NewGuid().ToString("N")+".ico");
        IntPtr icon;
        try{
            using(var input=Application.GetResourceStream(new Uri("pack://application:,,,/VOID.Audio;component/Assets/void.ico")).Stream)
            using(var output=File.Create(temporary))input.CopyTo(output);
            icon=LoadImage(IntPtr.Zero,temporary,1,32,32,0x10);
        }finally{if(File.Exists(temporary))File.Delete(temporary);}
        if(icon==IntPtr.Zero)throw new InvalidOperationException("Could not load the notification icon.");
        data=new NotifyIconData{Size=(uint)Marshal.SizeOf<NotifyIconData>(),Window=source.Handle,Id=1,Flags=1|2|4,Callback=CallbackMessage,Icon=icon,Tip="VOID Media · Click to open",Info="",InfoTitle=""};
        source.AddHook(Message);Available=Shell_NotifyIcon(0,ref data);
    }
    private IntPtr Message(IntPtr hwnd,int message,IntPtr wParam,IntPtr lParam,ref bool handled)
    {
        if((uint)message==taskbarCreated){Available=Shell_NotifyIcon(0,ref data);return IntPtr.Zero;}
        if(message!=CallbackMessage)return IntPtr.Zero;
        switch(lParam.ToInt32()){
            case 0x202:case 0x400:case 0x401:OpenRequested?.Invoke();break;
            case 0x205:case 0x7B:MenuRequested?.Invoke();break;
        }
        handled=true;return IntPtr.Zero;
    }
    public void Dispose(){if(disposed)return;disposed=true;Shell_NotifyIcon(2,ref data);source.RemoveHook(Message);if(data.Icon!=IntPtr.Zero)DestroyIcon(data.Icon);Available=false;}
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    private struct NotifyIconData{
        public uint Size;public IntPtr Window;public uint Id,Flags,Callback;public IntPtr Icon;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string Tip;
        public uint State,StateMask;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string Info;
        public uint Version;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)]public string InfoTitle;
        public uint InfoFlags;public Guid Guid;public IntPtr BalloonIcon;
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)]private static extern bool Shell_NotifyIcon(uint action,ref NotifyIconData data);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]private static extern uint RegisterWindowMessage(string message);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]private static extern IntPtr LoadImage(IntPtr instance,string name,uint type,int width,int height,uint flags);
    [DllImport("user32.dll")]private static extern bool DestroyIcon(IntPtr icon);
}
