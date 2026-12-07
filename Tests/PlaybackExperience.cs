using System.Reflection;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.IO;
using Path=System.IO.Path;
using VoidAudio;
using VoidAudio.Models;
using VoidAudio.Services;
using Track=VoidAudio.Models.Track;
using LibVLCSharp.Shared;
using VlcMediaPlayer=LibVLCSharp.Shared.MediaPlayer;
static class PlaybackExperience
{
    public static void Verify(MainWindow win,Track audio,Track video)
    {
        object? Call(string name,params object[] args)=>typeof(MainWindow).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(win,args);
        T Field<T>(string name)=>(T)typeof(MainWindow).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!;
        T Get<T>(string name)=>(T)win.FindName(name);
        void Check(bool value,string name){if(!value)throw new Exception(name);Console.WriteLine("PASS: "+name);}
        void Wait(Func<bool> predicate){var limit=DateTime.UtcNow.AddSeconds(10);while(!predicate()&&DateTime.UtcNow<limit){var frame=new DispatcherFrame();var tick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};tick.Tick+=(_,_)=>{tick.Stop();frame.Continue=false;};tick.Start();Dispatcher.PushFrame(frame);}Check(predicate(),"Playback experience condition");}
        Get<Slider>("VolumeSlider").Value=.1;string low=Get<Button>("HeroMuteButton").Content.ToString()!;
        Get<Slider>("VolumeSlider").Value=.9;string high=Get<Button>("HeroMuteButton").Content.ToString()!;
        Call("Mute_Click",win,new RoutedEventArgs());string muted=Get<Button>("HeroMuteButton").Content.ToString()!;
        Check(low!=high&&muted!=low&&muted!=high&&Get<Slider>("VolumeSlider").Value==0,"Volume glyph differentiates low, high and mute");
        Call("Mute_Click",win,new RoutedEventArgs());Check(Math.Abs(Get<Slider>("VolumeSlider").Value-.9)<.001,"Unmute restores the previous level");
        if(!Field<bool>("visualizerEnabled"))Call("Visualizer_Click",win,new RoutedEventArgs());
        Call("PlaySingle",audio);var engine=Field<MediaEngine>("player");Wait(()=>engine.Native.IsPlaying&&engine.Native.Time>150);
        var spectrum=Field<SoundSpectrum>("soundSpectrum");Wait(()=>spectrum.Snapshot().Max()>.1);
        Check(Get<Canvas>("WaveCanvas").Children.OfType<Rectangle>().Any(b=>b.Height>2),"PCM drives visible audio spectrum");
        Call("PlayPause_Click",win,new RoutedEventArgs());Wait(()=>Get<Canvas>("WaveCanvas").Children.OfType<Rectangle>().All(b=>b.Height<=2.01));
        var position=engine.Position;var source=engine.Native.Media?.Mrl;
        Call("PlayerFocus_Click",win,new RoutedEventArgs());var mini=Field<Window>("miniPlayerWindow");mini.UpdateLayout();
        Check(mini.Topmost&&mini.ResizeMode==ResizeMode.CanResize&&mini.Owner==null,"Floating player resizes and stays independent of main-window minimization");
        Check(engine.Native.Media?.Mrl==source&&Math.Abs((engine.Position-position).TotalSeconds)<.2,"Opening audio mini player preserves the decoder and position");
        mini.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0){RoutedEvent=System.Windows.Input.Mouse.MouseLeaveEvent});
        var controls=All<Border>(mini).Single(b=>b.Name=="FloatingPlaybackControls");Wait(()=>controls.Visibility==Visibility.Hidden);Check(((TranslateTransform)controls.RenderTransform).Y>0,"Floating footer slides down on pointer exit");
        Check(All<DockPanel>(mini).Single(b=>b.Name=="FloatingPlaybackHeader").Visibility==Visibility.Hidden,"Floating header also hides");
        mini.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0){RoutedEvent=System.Windows.Input.Mouse.MouseEnterEvent});Wait(()=>controls.Visibility==Visibility.Visible&&controls.Opacity>.99&&Math.Abs(((TranslateTransform)controls.RenderTransform).Y)<.1);Check(Math.Abs(((TranslateTransform)controls.RenderTransform).Y)<.1,"Floating footer slides back up on pointer entry");
        Save(mini,"floating-audio.png");mini.Width=640;mini.Height=420;mini.UpdateLayout();Check(mini.ActualWidth>=640,"Floating player can be resized");
        Call("OpenDetachedPlayer",true);var full=Field<Window>("fullscreenVideoWindow");full.UpdateLayout();
        Check(full.Title=="VOID · Audio"&&engine.Native.Media?.Mrl==source,"Audio fullscreen uses the same playing media");
        var fullControls=All<Border>(full).Single(b=>b.Name=="FullscreenPlaybackControls");var fullHeader=All<DockPanel>(full).Single(b=>b.Name=="FullscreenPlaybackHeader");
        full.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0){RoutedEvent=System.Windows.Input.Mouse.MouseLeaveEvent});
        Wait(()=>fullControls.Visibility==Visibility.Hidden&&fullHeader.Visibility==Visibility.Hidden);Check(((TranslateTransform)fullHeader.RenderTransform).Y<0,"Fullscreen header slides up and hides with footer");
        full.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0){RoutedEvent=System.Windows.Input.Mouse.MouseEnterEvent});Wait(()=>fullControls.Opacity>.99&&fullHeader.Opacity>.99);
        Save(full,"fullscreen-audio.png");
        if(!fullControls.IsMouseOver&&!fullHeader.IsMouseOver){Wait(()=>fullControls.Visibility==Visibility.Hidden&&fullHeader.Visibility==Visibility.Hidden);Check(true,"Fullscreen hides overlays while pointer rests over the media");}
        full.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0){RoutedEvent=System.Windows.Input.Mouse.MouseEnterEvent});Wait(()=>fullControls.Opacity>.99);
        full.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0){RoutedEvent=System.Windows.Input.Mouse.MouseLeaveEvent});Wait(()=>fullControls.Opacity>.05&&fullControls.Opacity<.95);
        full.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0){RoutedEvent=System.Windows.Input.Mouse.MouseEnterEvent});Wait(()=>fullControls.Opacity>.99);Check(fullControls.Visibility==Visibility.Visible&&fullHeader.Visibility==Visibility.Visible,"Rapid pointer reversal finishes visible without stale animation callbacks");
        var escape=new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,PresentationSource.FromVisual(full),0,System.Windows.Input.Key.Escape){RoutedEvent=System.Windows.Input.Keyboard.PreviewKeyDownEvent};full.RaiseEvent(escape);Check(escape.Handled&&Field<Window?>("fullscreenVideoWindow")==null,"Escape exits fullscreen through window keyboard routing");
        Call("CurrentTrackMenu_Click",Get<Button>("NowSaveButton"),new RoutedEventArgs());var playerMenu=Get<Button>("NowSaveButton").ContextMenu!;Check(playerMenu.Items.OfType<MenuItem>().All(item=>item.Icon is TextBlock),"Every playback menu action has an icon");var speedMenu=playerMenu.Items.OfType<MenuItem>().First();Check(speedMenu.Header.ToString()!.StartsWith("Playback speed")&&speedMenu.Items.Count==9&&speedMenu.Items.OfType<MenuItem>().Select(item=>item.Header.ToString()).SequenceEqual(new[]{"0.5×","0.75×","1×","1.25×","1.5×","1.75×","2×","2.25×","2.5×"}),"Playback menu replaces Play in app with all nine speed choices");playerMenu.UpdateLayout();Save(playerMenu,"playback-menu-icons.png");playerMenu.IsOpen=false;
        Call("SelectView","dashboard");win.UpdateLayout();var timeBadge=Get<Border>("DashboardTimeBadge");var dashboardSpeed=Get<Button>("DashboardSpeedButton");var dashboardSpeedLabel=Get<TextBlock>("DashboardSpeedLabel");Check(timeBadge.ActualWidth>70&&timeBadge.ActualHeight>=25&&Get<TextBlock>("PositionText").Text!="","Dashboard playback time is shown inside a visible badge");Check(dashboardSpeedLabel.Text=="1×"&&dashboardSpeed.MinWidth>=80&&dashboardSpeed.IsVisible,"Dashboard header has a full, clearly labeled speed control");var card=Get<Border>("VideoCard");var timeBounds=timeBadge.TransformToAncestor(card).TransformBounds(new Rect(0,0,timeBadge.ActualWidth,timeBadge.ActualHeight));var speedBounds=dashboardSpeed.TransformToAncestor(card).TransformBounds(new Rect(0,0,dashboardSpeed.ActualWidth,dashboardSpeed.ActualHeight));Check(timeBounds.Left>=0&&timeBounds.Right<speedBounds.Left&&speedBounds.Right<=card.ActualWidth,"Dashboard time and speed badges fit beside each other without clipping");var speedBoundsForHeader=speedBounds;Check(speedBoundsForHeader.Left>=0,"Dashboard speed control stays inside the video header");Call("DashboardPlaybackRate_Click",dashboardSpeed,new RoutedEventArgs());var dashboardMenu=dashboardSpeed.ContextMenu!;Check(dashboardMenu.Items.OfType<MenuItem>().Count()==10&&dashboardMenu.Items.OfType<MenuItem>().Skip(1).Select(item=>item.Header.ToString()).SequenceEqual(new[]{"0.5×","0.75×","1×","1.25×","1.5×","1.75×","2×","2.25×","2.5×"}),"Dashboard header speed button exposes all nine rates");dashboardMenu.IsOpen=false;
        var speedChoice=speedMenu.Items.OfType<MenuItem>().Single(item=>item.Header.ToString()=="1.25×");speedChoice.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent,speedChoice));var speedEngine=Field<MediaEngine>("player");Wait(()=>Math.Abs(speedEngine.Native.Rate-1.25f)<.01f);Check(dashboardSpeedLabel.Text=="1.25×","Dashboard speed button tracks speed changes from the player menu");

        Call("PlaySingle",video);var surface=Get<VlcSurface>("VideoSurface");Wait(()=>surface.NaturalVideoWidth>0&&surface.NaturalDuration.HasTimeSpan);
        Call("PlayPause_Click",win,new RoutedEventArgs());Call("SetPosition",TimeSpan.FromSeconds(1));var videoSource=surface.Source;
        Call("PlayerFocus_Click",win,new RoutedEventArgs());mini=Field<Window>("miniPlayerWindow");mini.UpdateLayout();
        Check(ReferenceEquals(Window.GetWindow(surface),mini)&&surface.Source==videoSource,"Video floating player reuses the original video surface");
        Save(mini,"floating-video.png");
        Call("OpenDetachedPlayer",true);full=Field<Window>("fullscreenVideoWindow");full.UpdateLayout();
        Check(ReferenceEquals(Window.GetWindow(surface),full)&&surface.Source==videoSource,"Floating-to-fullscreen transition preserves the same video decoder");
        Call("ExitVideoFullscreen");Check(ReferenceEquals(surface.Parent,Get<Grid>("VideoHost"))&&surface.Source==videoSource,"Returning to embedded playback preserves video");
        Call("SelectView","all");win.UpdateLayout();var panel=Get<StackPanel>("InfoPanel");
        Check(All<Button>(panel).Any(b=>Equals(b.Tag,"FavoriteToggle")),"Album cards expose real favorite buttons");
        var heart=All<Button>(panel).First(b=>Equals(b.Tag,"FavoriteToggle"));heart.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();
        Check(LibraryStore.Load().TrackStats.Any(t=>t.IsFavorite),"Card favorite changes persist");
        Get<TextBox>("SearchBox").Text=audio.Title;win.UpdateLayout();Check(All<Button>(Get<ListBox>("TrackList")).Any(b=>Equals(b.Tag,"FavoriteToggle")),"Search rows expose bound favorite controls");Get<TextBox>("SearchBox").Clear();
        Call("SelectView","videos");win.UpdateLayout();Check(All<Button>(panel).Any(b=>Equals(b.Tag,"FavoriteToggle")),"Video cards expose favorite controls");
        Check(!All<Button>(Get<Grid>("VideoHost")).Any(),"Duplicate buttons removed from the video overlay");
        Call("PrepareQueue",false);Call("PlaySingle",audio);Check(Field<List<Track>>("queue").Count==1,"Single playback clears automatic library queue");
        Call("Enqueue",video);Call("PlaySingle",audio);Check(Field<List<Track>>("queue").Count==2,"Single playback preserves explicitly queued media");
        Call("PlaySingle",video);Call("PlaySingle",audio);Check(Field<List<Track>>("queue").Count==1,"Previously played media is not retained as pending queue");
        Check(win.FindName("NowWaveCanvas")==null&&win.FindName("ChapterCards")==null,"Now Playing excludes spectrum and chapters");
        Call("SelectView","all");win.UpdateLayout();Save(Get<Border>("NowPanelCard"),"now-playing-clean.png");
        Call("SaveCurrentMenu_Click",Get<Button>("NowSaveButton"),new RoutedEventArgs());
        Check(Get<Button>("NowSaveButton").IsVisible,"Now Playing exposes a save action");
        var bars=Get<Canvas>("WaveCanvas").Children.OfType<Rectangle>().ToArray();var colorsBefore=bars.Select(bar=>((SolidColorBrush)bar.Fill).Color).ToArray();var paint=typeof(MainWindow).GetMethod("PaintSpectrum",BindingFlags.Static|BindingFlags.NonPublic)!;paint.Invoke(null,new object[]{Get<Canvas>("WaveCanvas"),Enumerable.Repeat(.9f,32).ToArray(),true,1d});var colorsAfter=bars.Select(bar=>((SolidColorBrush)bar.Fill).Color).ToArray();Check(colorsBefore.Distinct().Count()>2&&colorsAfter.Zip(colorsBefore).Any(pair=>pair.First!=pair.Second),"Spectrum has a multicolor palette and shifts color with live band intensity");
        VerifySpectrum();
        VerifyPlaybackRates(win);
    }
    private static void VerifySpectrum()
    {
        string dir=Environment.GetEnvironmentVariable("VOID_DATA_DIR")!;string Tone(string name,double frequency){var path=Path.Combine(dir,name+".wav");using var w=new BinaryWriter(File.Create(path));int n=44100*8;w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+n*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(44100);w.Write(88200);w.Write((short)2);w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(n*2);for(int i=0;i<n;i++)w.Write((short)(frequency==0?0:12000*Math.Sin(2*Math.PI*frequency*i/44100)));return path;}
        using var analyzer=new SoundSpectrum();
        int Peak(string path){analyzer.Open(path);var until=DateTime.UtcNow.AddSeconds(6);float[] bands=[];do{Thread.Sleep(40);bands=analyzer.Snapshot();}while(bands.Max()<.1&&DateTime.UtcNow<until);if(bands.Max()<.1)throw new Exception("No decoded PCM spectrum");return Array.IndexOf(bands,bands.Max());}
        int low=Peak(Tone("spectrum-low",220)),high=Peak(Tone("spectrum-high",6000));
        if(high-low<12)throw new Exception("Spectrum does not distinguish low/high source frequencies");Console.WriteLine("PASS: Decoded 220 Hz and 6000 Hz tones drive different spectrum bands");
        analyzer.Open(Tone("spectrum-silence",0));Thread.Sleep(700);if(analyzer.Snapshot().Any(v=>v>.001))throw new Exception("Silence generates false spectrum");Console.WriteLine("PASS: Silent media produces a flat spectrum");
    }
    private static void VerifyPlaybackRates(MainWindow win)
    {
        var rates=new[]{.5f,.75f,1f,1.25f,1.5f,1.75f,2f,2.25f,2.5f};
        var method=typeof(MainWindow).GetMethod("ApplyPlaybackRateAsync",BindingFlags.Instance|BindingFlags.NonPublic)!;
        var engine=(MediaEngine)typeof(MainWindow).GetField("player",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!;
        var video=(VlcSurface)win.FindName("VideoSurface")!;
        foreach(float rate in rates)
        {
            var task=(Task<bool>)method.Invoke(win,new object[]{rate})!;
            var limit=DateTime.UtcNow.AddSeconds(5);while(!task.IsCompleted&&DateTime.UtcNow<limit){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)};timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
            if(!task.IsCompleted||!task.GetAwaiter().GetResult())throw new Exception("Playback speed was rejected: "+rate);
            if(Math.Abs(engine.Native.Rate-rate)>.01f||Math.Abs(video.PlaybackRate-rate)>.01f)throw new Exception("Selected playback rate did not reach both players: "+rate);
        }
        Console.WriteLine("PASS: All nine playback rates reach audio and video players");
        VerifyPitchTimeStretch(rates);
    }
    private static void VerifyPitchTimeStretch(float[] rates)
    {
        const int sampleRate=44100, windowSize=8192;
        string path=Path.Combine(Environment.GetEnvironmentVariable("VOID_DATA_DIR")!,"pitch-preservation.wav");
        using(var writer=new BinaryWriter(File.Create(path)))
        {
            int frames=sampleRate*14;
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+frames*2);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(sampleRate);writer.Write(sampleRate*2);writer.Write((short)2);writer.Write((short)16);writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(frames*2);
            for(int i=0;i<frames;i++)writer.Write((short)(12000*Math.Sin(2*Math.PI*440*i/sampleRate)));
        }
        VerifyTempoWithSystemOutput(path,rates);
        foreach(float rate in rates)
        {
            var samples=new List<short>();var gate=new object();
            using var player=new VlcMediaPlayer(MediaEngine.SharedContext);
            player.SetAudioCallbacks((opaque,data,count,pts)=>{if(count>131072)return;var block=new short[checked((int)count*2)];Marshal.Copy(data,block,0,block.Length);lock(gate){samples.AddRange(block);int excess=samples.Count-sampleRate*4;if(excess>0)samples.RemoveRange(0,excess);}},null,null,null,null);
            player.SetAudioFormat("S16N",sampleRate,2);
            using var media=new Media(MediaEngine.SharedContext,new Uri(path));media.AddOption(":no-video");player.Media=media;
            if(!player.Play())throw new Exception("LibVLC did not start tone fixture at "+rate);
            if(player.SetRate(rate)!=0)throw new Exception("LibVLC rejected rate "+rate);
            var deadline=DateTime.UtcNow.AddSeconds(5);while(DateTime.UtcNow<deadline){lock(gate){if(samples.Count>=windowSize*2)break;}Thread.Sleep(20);}
            short[] pcm;lock(gate){if(samples.Count<windowSize*2)throw new Exception("No decoded audio callback at "+rate);pcm=samples.TakeLast(windowSize*2).ToArray();}
            double pitch=PeakFrequency(pcm,sampleRate,windowSize);
            if(Math.Abs(pitch-440)>12)throw new Exception($"Pitch changed at {rate:0.##}x: measured {pitch:0.0} Hz");
            Console.WriteLine($"PASS: {rate:0.##}x time-stretched PCM keeps pitch at {pitch:0.0} Hz");
            player.Stop();player.Media=null;
        }
        Console.WriteLine("PASS: Real LibVLC time-stretch preserves a 440 Hz tone across all nine speed settings");
    }
    private static void VerifyTempoWithSystemOutput(string path,float[] rates)
    {
        foreach(float rate in rates)
        {
            using var player=new VlcMediaPlayer(MediaEngine.SharedContext);player.Volume=0;
            using var media=new Media(MediaEngine.SharedContext,new Uri(path));media.AddOption(":no-video");player.Media=media;
            if(!player.Play())throw new Exception("Muted system-output playback did not start at "+rate);
            if(player.SetRate(rate)!=0)throw new Exception("System-output player rejected rate "+rate);
            var deadline=DateTime.UtcNow.AddSeconds(5);while((!player.IsPlaying||player.Time<150)&&DateTime.UtcNow<deadline)Thread.Sleep(20);
            long start=player.Time;var timer=System.Diagnostics.Stopwatch.StartNew();Thread.Sleep(1200);timer.Stop();long elapsed=player.Time-start;double measuredRate=elapsed/timer.Elapsed.TotalMilliseconds;
            if(Math.Abs(measuredRate-rate)>Math.Max(.18,rate*.2))throw new Exception($"System-output rate {rate:0.##}x measured {measuredRate:0.##}x (requested {player.Rate:0.##}x)");
            Console.WriteLine($"PASS: Muted Windows output tempo {rate:0.##}x measured {measuredRate:0.##}x");
            player.Stop();player.Media=null;
        }
    }
    private static double PeakFrequency(short[] pcm,int sampleRate,int size)
    {
        var values=new Complex[size];int offset=pcm.Length-size*2;
        for(int i=0;i<size;i++){double window=.5-.5*Math.Cos(2*Math.PI*i/(size-1));values[i]=new Complex(pcm[offset+i*2]/32768d*window,0);}
        for(int i=1,j=0;i<size;i++){int bit=size>>1;for(; (j&bit)!=0;bit>>=1)j^=bit;j^=bit;if(i<j)(values[i],values[j])=(values[j],values[i]);}
        for(int length=2;length<=size;length<<=1){var root=Complex.FromPolarCoordinates(1,-2*Math.PI/length);for(int start=0;start<size;start+=length){var factor=Complex.One;for(int j=0;j<length/2;j++){var even=values[start+j];var odd=values[start+j+length/2]*factor;values[start+j]=even+odd;values[start+j+length/2]=even-odd;factor*=root;}}}
        int first=(int)(350d*size/sampleRate),last=(int)(550d*size/sampleRate),peak=first;for(int i=first+1;i<=last;i++)if(values[i].Magnitude>values[peak].Magnitude)peak=i;return peak*(double)sampleRate/size;
    }
    private static IEnumerable<T> All<T>(DependencyObject parent)where T:DependencyObject{for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){var child=VisualTreeHelper.GetChild(parent,i);if(child is T t)yield return t;foreach(var nested in All<T>(child))yield return nested;}}
    private static void Save(FrameworkElement window,string name){var output=Environment.GetEnvironmentVariable("VOID_TEST_OUTPUT")??AppContext.BaseDirectory;var bitmap=new RenderTargetBitmap((int)window.ActualWidth,(int)window.ActualHeight,96,96,PixelFormats.Pbgra32);var drawing=new DrawingVisual();using(var context=drawing.RenderOpen())context.DrawRectangle(new VisualBrush(window){Stretch=Stretch.Fill},null,new Rect(0,0,window.ActualWidth,window.ActualHeight));bitmap.Render(drawing);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var file=File.Create(Path.Combine(output,name));encoder.Save(file);}
}


