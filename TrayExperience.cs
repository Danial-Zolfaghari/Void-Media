using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using VoidAudio.Services;
namespace VoidAudio;
public partial class MainWindow
{
    private TrayIcon? trayIcon;
    private Window? trayMenu;
    private bool allowTrayExit;
    private WindowState trayRestoreState=WindowState.Normal;
    private Button? trayPlaybackButton;
    private TaskbarThumbnailToolbar? taskbarToolbar;
    private void InitializeTray(){
        SourceInitialized+=(_,_)=>{
            try{
                trayIcon=new TrayIcon(this);
                trayIcon.OpenRequested+=RestoreFromTray;trayIcon.MenuRequested+=ShowTrayMenu;
            }catch(Exception ex)when(ex is System.IO.IOException or UnauthorizedAccessException or InvalidOperationException){System.Diagnostics.Trace.WriteLine(ex);}
        };
        Application.Current.SessionEnding+=TraySessionEnding;
        Closed+=(_,_)=>{trayMenu?.Close();trayIcon?.Dispose();taskbarToolbar?.Dispose();taskbarToolbar=null;Application.Current.SessionEnding-=TraySessionEnding;};
        Loaded+=(_,_)=>Dispatcher.BeginInvoke(new Action(InitializeTaskbarToolbar),System.Windows.Threading.DispatcherPriority.ApplicationIdle);
    }
    private void InitializeTaskbarToolbar(){
        if(taskbarToolbar!=null||!IsVisible)return;
        try{
            taskbarToolbar=new TaskbarThumbnailToolbar(this,id=>{
                switch(id){
                    case 1:Previous_Click(this,new RoutedEventArgs());break;
                    case 2:ToggleTrayPlayback();break;
                    case 3:Next_Click(this,new RoutedEventArgs());break;
                }
            });
            UpdateTaskbarToolbar();
        }catch(Exception ex)when(ex is COMException or InvalidOperationException or System.ComponentModel.Win32Exception){
            System.Diagnostics.Trace.WriteLine("Could not add taskbar media controls: "+ex.Message);
            taskbarToolbar?.Dispose();taskbarToolbar=null;
        }
    }
    private void TraySessionEnding(object sender,SessionEndingCancelEventArgs e)=>allowTrayExit=true;
    protected override void OnClosing(CancelEventArgs e){
        if(!allowTrayExit&&trayIcon?.Available==true){
            e.Cancel=true;Save();
            if(WindowState!=WindowState.Minimized)trayRestoreState=WindowState;
            ExitVideoFullscreen();miniPlayerWindow?.Close();trayMenu?.Close();Hide();
            return; // Closing handlers dispose decoders only on actual exit.
        }
        base.OnClosing(e);
    }
    private void RestoreFromTray(){
        trayMenu?.Close();bool restore=!IsVisible||WindowState==WindowState.Minimized;Show();if(restore)WindowState=trayRestoreState;Activate();Focus();
    }
    public void RestoreFromExternalActivation()=>RestoreFromTray();
    private bool quitPending;
    private async void QuitFromTray(){
        if(quitPending)return;quitPending=true;windowClosing=true;trayMenu?.Close();trayIcon?.Dispose();Hide();
        timer.Stop();spectrumTimer.Stop();dashboardArtworkTimer.Stop();Save();
        await Task.WhenAll(player.DisposeAsync(),soundSpectrum.DisposeAsync(),VideoSurface.DisposeAsync());
        allowTrayExit=true;Close();Application.Current.Shutdown();
    }
    private void ToggleTrayPlayback(){PlayPause_Click(this,new RoutedEventArgs());UpdateTrayPlaybackButton();}
    private void UpdateTrayPlaybackButton(){
        UpdateTaskbarToolbar();
        if(trayPlaybackButton==null)return;
        trayPlaybackButton.Content=TrayActionContent(playing?"Stop":"Resume",playing?"\uE71A":"\uE768");
        trayPlaybackButton.IsEnabled=current!=null||queue.Count>0||presentedTrack!=null;
    }
    private void UpdateTaskbarToolbar()=>taskbarToolbar?.Update(playing,current!=null||queue.Count>0||presentedTrack!=null,current!=null||playbackHistory.Count>0,queue.Count>0);
    private StackPanel TrayActionContent(string title,string glyph){
        var content=new StackPanel{Orientation=Orientation.Horizontal};
        content.Children.Add(new TextBlock{Text=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=15,Foreground=Ink("#6ADCE7"),Width=29,VerticalAlignment=VerticalAlignment.Center});
        content.Children.Add(new TextBlock{Text=title,FontSize=13,Foreground=Ink("#E0EDF6"),VerticalAlignment=VerticalAlignment.Center});return content;
    }
    private void ShowTrayMenu(){
        trayMenu?.Close();
        var rows=new StackPanel();
        var heading=new TextBlock{Text="VOID MEDIA",Foreground=Ink("#7CA8BE"),FontSize=10,Margin=new Thickness(13,10,12,10)};rows.Children.Add(heading);
        var window=new Window{Width=218,SizeToContent=SizeToContent.Height,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=Brushes.Transparent,ShowInTaskbar=false,Topmost=true,WindowStartupLocation=WindowStartupLocation.Manual};
        trayMenu=window;
        Button Action(string title,string glyph,Action action){
            var button=new Button{Content=TrayActionContent(title,glyph),HorizontalContentAlignment=HorizontalAlignment.Left,Padding=new Thickness(12,10,12,10),Margin=new Thickness(3,1,3,1),Background=Brushes.Transparent,Cursor=Cursors.Hand};
            var border=new FrameworkElementFactory(typeof(Border));border.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));border.SetBinding(Border.BackgroundProperty,new System.Windows.Data.Binding("Background"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});
            var presenter=new FrameworkElementFactory(typeof(ContentPresenter));presenter.SetValue(FrameworkElement.MarginProperty,new Thickness(12,10,12,10));border.AppendChild(presenter);
            button.Template=new ControlTemplate(typeof(Button)){VisualTree=border};
            button.MouseEnter+=(_,_)=>button.Background=Ink("#203D4C");button.MouseLeave+=(_,_)=>button.Background=Brushes.Transparent;
            button.GotKeyboardFocus+=(_,_)=>button.Background=Ink("#203D4C");button.LostKeyboardFocus+=(_,_)=>button.Background=Brushes.Transparent;
            button.Click+=(_,_)=>{window.Close();action();};rows.Children.Add(button);return button;
        }
        trayPlaybackButton=Action(playing?"Stop":"Resume",playing?"\uE71A":"\uE768",ToggleTrayPlayback);UpdateTrayPlaybackButton();
        Action("Next music","\uE893",()=>Next_Click(this,new RoutedEventArgs())).IsEnabled=queue.Count>0;
        Action("Previous music","\uE892",()=>PlayNext(backwards:true)).IsEnabled=queue.Count>0||playbackHistory.Count>0;
        rows.Children.Add(new Border{Height=1,Background=Ink("#284151"),Margin=new Thickness(12,6,12,6)});
        Action("Quit","\uE8BB",QuitFromTray);
        window.Content=new Border{Child=rows,Background=Ink("#101F2B"),BorderBrush=Ink("#33566B"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Padding=new Thickness(4,2,4,6)};
        bool menuClosing=false;
        window.Closing+=(_,_)=>menuClosing=true;
        window.Deactivated+=(_,_)=>window.Dispatcher.BeginInvoke(new Action(()=>{if(!menuClosing&&window.IsVisible)window.Close();}),System.Windows.Threading.DispatcherPriority.Background);
        window.PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Escape){window.Close();e.Handled=true;}
            else if(e.Key==Key.Down||e.Key==Key.Up){((UIElement?)Keyboard.FocusedElement)?.MoveFocus(new TraversalRequest(e.Key==Key.Down?FocusNavigationDirection.Next:FocusNavigationDirection.Previous));e.Handled=true;}
        };
        KeyboardNavigation.SetTabNavigation(rows,KeyboardNavigationMode.Cycle);
        window.Closed+=(_,_)=>{if(ReferenceEquals(trayMenu,window)){trayMenu=null;trayPlaybackButton=null;}};
        GetCursorPos(out var point);window.Left=point.X;window.Top=point.Y;
        window.SourceInitialized+=(_,_)=>{
            // Position in physical pixels on the cursor's monitor, including non-100% DPI.
            var hwnd=new WindowInteropHelper(window).Handle;var monitor=new TrayMonitorInfo{Size=Marshal.SizeOf<TrayMonitorInfo>()};
            GetMonitorInfo(MonitorFromPoint(point,2),ref monitor);
            window.Measure(new Size(window.Width,double.PositiveInfinity));
            var transform=PresentationSource.FromVisual(window)?.CompositionTarget?.TransformToDevice??Matrix.Identity;
            int width=(int)Math.Ceiling(window.Width*transform.M11),height=(int)Math.Ceiling(window.DesiredSize.Height*transform.M22);
            int x=Math.Clamp(point.X-width,monitor.Work.Left,Math.Max(monitor.Work.Left,monitor.Work.Right-width));
            int y=Math.Clamp(point.Y-height,monitor.Work.Top,Math.Max(monitor.Work.Top,monitor.Work.Bottom-height));
            SetWindowPos(hwnd,IntPtr.Zero,x,y,0,0,0x0001|0x0004);
        };
        window.Show();window.Activate();trayPlaybackButton?.Focus();
    }
    [StructLayout(LayoutKind.Sequential)]private struct TrayPoint{public int X,Y;}
    [StructLayout(LayoutKind.Sequential)]private struct TrayRect{public int Left,Top,Right,Bottom;}
    [StructLayout(LayoutKind.Sequential)]private struct TrayMonitorInfo{public int Size;public TrayRect Monitor,Work;public uint Flags;}
    [DllImport("user32.dll")]private static extern bool GetCursorPos(out TrayPoint point);
    [DllImport("user32.dll")]private static extern IntPtr MonitorFromPoint(TrayPoint point,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]private static extern bool GetMonitorInfo(IntPtr monitor,ref TrayMonitorInfo info);
    [DllImport("user32.dll")]private static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
}
