using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using System.Windows.Threading;
namespace VoidAudio;
public partial class MainWindow
{
    private Window? miniPlayerWindow;
    private Grid? miniPlayerHost;
    private UIElement? fullscreenMedia, miniMedia;
    private Canvas? fullscreenSpectrum, miniSpectrum;
    private void ToggleMiniPlayer()
    {
        if(miniPlayerWindow!=null){miniPlayerWindow.Close();return;}
        if(current!=null)OpenDetachedPlayer(false);
    }
    private void ReleaseVideoParent()
    {
        if(VideoSurface.Parent is Panel parent)parent.Children.Remove(VideoSurface);
    }
    private void RestoreEmbeddedSurface()
    {
        ReleaseVideoParent();VideoHost.Children.Insert(1,VideoSurface);
        if(!windowClosing){Activate();VideoSurface.Focus();}
    }
    private UIElement AudioPresentation(bool fullscreen)
    {
        var grid=new Grid{Background=Ink("#070F18"),Margin=new Thickness(20,30,20,90)};
        grid.RowDefinitions.Add(new RowDefinition());grid.RowDefinitions.Add(new RowDefinition{Height=new GridLength(34)});grid.RowDefinitions.Add(new RowDefinition{Height=new GridLength(50)});
        var art=new Image{Stretch=Stretch.Uniform,Margin=new Thickness(0,0,0,12)};art.SetBinding(Image.SourceProperty,new Binding("Source"){Source=NowCoverImage});grid.Children.Add(art);
        var title=new TextBlock{FontSize=fullscreen?26:15,FontWeight=FontWeights.SemiBold,Foreground=Ink("#DCEAF9"),TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.NoWrap,TextTrimming=TextTrimming.CharacterEllipsis};title.SetBinding(TextBlock.TextProperty,new Binding("Text"){Source=FooterTitle});Grid.SetRow(title,1);grid.Children.Add(title);
        var spectrum=SpectrumCanvas();var viewbox=new Viewbox{Stretch=Stretch.Fill,Child=spectrum,Margin=new Thickness(0,8,0,0)};Grid.SetRow(viewbox,2);grid.Children.Add(viewbox);detachedSpectra.Add(spectrum);
        if(fullscreen)fullscreenSpectrum=spectrum;else miniSpectrum=spectrum;return grid;
    }
    private void RefreshDetachedContent()
    {
        void Refresh(Grid? host,bool full){
            if(host==null)return;
            var old=full?fullscreenMedia:miniMedia;if(old!=null)host.Children.Remove(old);
            var previous=full?fullscreenSpectrum:miniSpectrum;if(previous!=null)detachedSpectra.Remove(previous);
            if(full)fullscreenSpectrum=null;else miniSpectrum=null;
            UIElement content;
            if(IsVideo){ReleaseVideoParent();content=VideoSurface;}else{if(VideoSurface.Parent!=VideoHost){ReleaseVideoParent();VideoHost.Children.Insert(1,VideoSurface);}content=AudioPresentation(full);}
            host.Children.Insert(0,content);if(full)fullscreenMedia=content;else miniMedia=content;
        }
        Refresh(fullscreenVideoHost,true);Refresh(miniPlayerHost,false);
    }
    private Border DetachedControls(bool full)
    {
        var layout=new StackPanel();
        var seek=new Slider{Minimum=0,Style=(Style)FindResource(typeof(Slider))};
        seek.SetBinding(Slider.MaximumProperty,new Binding("Maximum"){Source=SeekSlider});
        seek.SetBinding(Slider.ValueProperty,new Binding("Value"){Source=SeekSlider,Mode=BindingMode.TwoWay});
        AttachSliderFeedback(seek,false);seek.PreviewMouseLeftButtonDown+=SeekSlider_MouseDown;seek.PreviewMouseLeftButtonUp+=SeekSlider_MouseUp;layout.Children.Add(seek);
        var row=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Center};
        Button Icon(string glyph,string hint,RoutedEventHandler action){var b=new Button{Content=glyph,Style=(Style)FindResource("IconAction"),ToolTip=hint,Width=28,Height=30};b.Click+=action;return b;}
        row.Children.Add(Icon("\uE892","Previous",Previous_Click));
        var play=Icon("\uE768","Play or pause",PlayPause_Click);play.SetBinding(ContentControl.ContentProperty,new Binding("Content"){Source=HeroPlayButton});row.Children.Add(play);
        row.Children.Add(Icon("\uE893","Next",Next_Click));
        var mute=Icon("\uE767","Mute or unmute",Mute_Click);mute.SetBinding(ContentControl.ContentProperty,new Binding("Content"){Source=HeroMuteButton});row.Children.Add(mute);
        var volume=new Slider{Width=65,Minimum=0,Maximum=1,Margin=new Thickness(4,0,4,0),Style=(Style)FindResource(typeof(Slider))};volume.SetBinding(Slider.ValueProperty,new Binding("Value"){Source=VolumeSlider,Mode=BindingMode.TwoWay});AttachSliderFeedback(volume,true);row.Children.Add(volume);
        row.Children.Add(Icon("\uE713","Playback settings",CurrentTrackMenu_Click));
        row.Children.Add(Icon(full?"\uE8A7":"\uE740",full?"Floating player":"Fullscreen",(_,_)=>OpenDetachedPlayer(!full)));
        var time=Label("",10,"#95BDD9");time.SetBinding(TextBlock.TextProperty,new Binding("Text"){Source=PositionText});time.Margin=new Thickness(6,0,6,0);row.Children.Add(time);
        layout.Children.Add(row);return new Border{Name=full?"FullscreenPlaybackControls":"FloatingPlaybackControls",Child=layout,Background=Ink("#ED07111B"),Padding=new Thickness(full?20:8,4,full?20:8,8),VerticalAlignment=VerticalAlignment.Bottom};
    }
    private void OpenDetachedPlayer(bool full)
    {
        if(current==null)return;
        if(full&&fullscreenVideoWindow!=null)return;
        if(!full&&miniPlayerWindow!=null)return;
        if(full)miniPlayerWindow?.Close();else ExitVideoFullscreen();
        var host=new Grid{Background=Brushes.Black,ClipToBounds=true};
        var controls=DetachedControls(full);host.Children.Add(controls);
        var header=new DockPanel{Name=full?"FullscreenPlaybackHeader":"FloatingPlaybackHeader",Background=Ink("#B007111B"),Height=28,VerticalAlignment=VerticalAlignment.Top};
        var back=new Button{Content="\uE8BB",Style=(Style)FindResource("IconAction"),Width=28,Height=24,ToolTip="Return to app"};DockPanel.SetDock(back,Dock.Right);header.Children.Add(back);
        var caption=Label(full?"VOID · Fullscreen":"VOID · Floating player",10,"#AACCE1");caption.Margin=new Thickness(10,0,0,0);header.Children.Add(caption);host.Children.Add(header);
        var window=new Window{Title=full?(IsVideo?"VOID · Video":"VOID · Audio"):"VOID · Floating player",Background=Brushes.Black,WindowStyle=WindowStyle.None,ResizeMode=full?ResizeMode.NoResize:ResizeMode.CanResize,Topmost=!full,ShowInTaskbar=!full,WindowStartupLocation=WindowStartupLocation.Manual,Left=full?Left:Left+100,Top=full?Top:Top+100,Width=full?ActualWidth:480,Height=full?ActualHeight:340,MinWidth=full?0:320,MinHeight=full?0:220,Content=host};
        window.AllowDrop=true;
        window.PreviewDragOver+=(_,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop)){e.Effects=DragDropEffects.Copy;e.Handled=true;}};
        window.PreviewDrop+=(_,e)=>{if(e.Data.GetData(DataFormats.FileDrop) is string[] files){ImportDroppedFiles(files,QueuePanelCard);e.Handled=true;}};
        if(full){window.Owner=this;fullscreenVideoWindow=window;fullscreenVideoHost=host;}
        else{miniPlayerWindow=window;miniPlayerHost=host;WindowChrome.SetWindowChrome(window,new WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(6),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0)});}
        header.MouseLeftButtonDown+=(_,e)=>{if(e.ClickCount==2&&!full)window.WindowState=window.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;else if(e.LeftButton==MouseButtonState.Pressed)window.DragMove();};
        back.Click+=(_,_)=>window.Close();window.PreviewKeyDown+=Window_KeyDown;
        window.Closed+=(_,_)=>{
            var media=full?fullscreenMedia:miniMedia;if(media!=null)host.Children.Remove(media);
            var spectrum=full?fullscreenSpectrum:miniSpectrum;if(spectrum!=null)detachedSpectra.Remove(spectrum);
            if(full){fullscreenVideoWindow=null;fullscreenVideoHost=null;fullscreenMedia=null;fullscreenSpectrum=null;}else{miniPlayerWindow=null;miniPlayerHost=null;miniMedia=null;miniSpectrum=null;}
            RestoreEmbeddedSurface();
        };
        RefreshDetachedContent();window.Show();if(full)window.WindowState=WindowState.Maximized;window.Activate();window.Focus();
        var footerMotion=new TranslateTransform();var headerMotion=new TranslateTransform();
        controls.RenderTransform=footerMotion;header.RenderTransform=headerMotion;
        bool overlaysVisible=true;int animationVersion=0;
        void Reveal(bool visible){
            if(overlaysVisible==visible)return;
            overlaysVisible=visible;int version=++animationVersion;
            void Slide(FrameworkElement element,TranslateTransform motion,double hiddenOffset){
                element.Visibility=Visibility.Visible;element.IsHitTestVisible=visible;
                var duration=TimeSpan.FromMilliseconds(240);
                var slide=new DoubleAnimation(visible?0:hiddenOffset,duration){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
                var fade=new DoubleAnimation(visible?1:0,duration){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
                fade.Completed+=(_,_)=>{if(version==animationVersion&&!visible)element.Visibility=Visibility.Hidden;};
                motion.BeginAnimation(TranslateTransform.YProperty,slide,HandoffBehavior.SnapshotAndReplace);
                element.BeginAnimation(OpacityProperty,fade,HandoffBehavior.SnapshotAndReplace);
            }
            Slide(controls,footerMotion,Math.Max(controls.ActualHeight,72));Slide(header,headerMotion,-Math.Max(header.ActualHeight,28));
            window.Cursor=visible?Cursors.Arrow:full?Cursors.None:Cursors.Arrow;
        }
        var hide=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(1600)};
        hide.Tick+=(_,_)=>{if(!controls.IsMouseOver&&!header.IsMouseOver&&Mouse.Captured==null){Reveal(false);hide.Stop();}};
        window.MouseLeave+=(_,_)=>{hide.Stop();Reveal(false);};
        window.MouseEnter+=(_,_)=>{Reveal(true);if(full){hide.Stop();hide.Start();}};
        window.MouseMove+=(_,_)=>{Reveal(true);if(full){hide.Stop();hide.Start();}};
        window.Closed+=(_,_)=>hide.Stop();
        if(full)hide.Start();else if(!window.IsMouseOver)Reveal(false);
    }
}
