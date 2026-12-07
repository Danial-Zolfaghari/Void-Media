using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using VoidAudio;
using VoidAudio.Models;
using VoidAudio.Services;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
class Smoke
{
 [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern IntPtr CreateRectRgn(int left,int top,int right,int bottom);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int GetWindowRgn(IntPtr window,IntPtr region);
 [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern bool PtInRegion(IntPtr region,int x,int y);
 [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr handle);
 [STAThread] static void Main()
 {
  if(Environment.GetEnvironmentVariable("VOID_SCAN_VERIFY") is string scanTarget){
    int count=0;foreach(var path in MediaScanner.Find(new[]{scanTarget},true,true,CancellationToken.None)){try{MediaTags.Read(new Track{Path=path});count++;}catch(Exception ex){throw new Exception("Metadata failed: "+path,ex);}}
    Assert(count>0,"Recursive scan and metadata reading completed: "+count+" files");return;
  }
  var dir=Path.Combine(AppContext.BaseDirectory,"test-data"); Directory.CreateDirectory(dir); Environment.SetEnvironmentVariable("VOID_DATA_DIR",dir);
  string wav=Path.Combine(dir,"Test signal.wav");
  using(var w=new BinaryWriter(File.Create(wav))) { int n=44100*4; w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36+n*2); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(44100); w.Write(88200); w.Write((short)2); w.Write((short)16); w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(n*2); for(int i=0;i<n;i++)w.Write((short)(800*Math.Sin(2*Math.PI*220*i/44100))); }
  var scanRoot=Path.Combine(dir,"scanner-fixtures");Directory.CreateDirectory(Path.Combine(scanRoot,"nested"));
  File.WriteAllText(Path.Combine(scanRoot,"song.MP3"),"");File.WriteAllText(Path.Combine(scanRoot,"nested","video.mp4"),"");File.WriteAllText(Path.Combine(scanRoot,"ignore.txt"),"");
  Assert(MediaScanner.Find(new[]{scanRoot},true,false,CancellationToken.None).Count()==1,"Scanner filters music and includes uppercase extensions");
  Assert(MediaScanner.Find(new[]{scanRoot},false,true,CancellationToken.None).Count()==1,"Scanner discovers video in subfolders");
  Assert(MediaScanner.Find(new[]{scanRoot,Path.Combine(scanRoot,"nested")},true,true,CancellationToken.None).Count()==2,"Scanner deduplicates overlapping targets and ignores non-media");
  using(var cancelled=new CancellationTokenSource()){cancelled.Cancel();bool stopped=false;try{MediaScanner.Find(new[]{scanRoot},true,true,cancelled.Token).ToList();}catch(OperationCanceledException){stopped=true;}Assert(stopped,"Scanner responds to cancellation");}
  var a=new Track{Path=wav}; var b=new Track{Path=Path.Combine(dir,"second.wav"),IsFavorite=true}; File.Copy(wav,b.Path,true);
  LibraryStore.Save(new LibraryState{Tracks=[a.Path,b.Path],TrackStats=[a,b],Playlists=[new MusicPlaylist{Name="Test mix",TrackPaths=[a.Path]}],Volume=.2});
  Assert(LibraryStore.Load().Playlists[0].TrackPaths.Count==1,"Library and playlist persistence");
  string legacy=Path.Combine(dir,"legacy-migration"), migrated=Path.Combine(dir,"music-migration-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(legacy);File.WriteAllText(Path.Combine(legacy,"library.json"),"{\"Volume\":0.42}");
  DataPaths.Migrate(legacy,migrated);
  Assert(File.Exists(Path.Combine(legacy,"library.json"))&&File.ReadAllText(Path.Combine(migrated,"library.json")).Contains("0.42"),"Migration copies the library while preserving the old data");
  File.WriteAllText(Path.Combine(migrated,"library.json"),"{\"Volume\":0.73}");DataPaths.Migrate(legacy,migrated);
  Assert(File.ReadAllText(Path.Combine(migrated,"library.json")).Contains("0.73"),"Migration never overwrites the destination library");
  Assert(LibraryStore.StorePath==Path.Combine(dir,"library.json")&&VideoThumbnails.CachePath(a.Path).StartsWith(dir),"Library and thumbnail storage share the configured data root");
  var app=new Application(); var win=new MainWindow(); win.Show();
  var taskbarFrame=new DispatcherFrame();Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>taskbarFrame.Continue=false));Dispatcher.PushFrame(taskbarFrame);
  var toolbar=typeof(MainWindow).GetField("taskbarToolbar",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win);
  Assert(toolbar!=null&&(bool)toolbar.GetType().GetField("added",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(toolbar)!,"Windows accepts the three-button taskbar thumbnail toolbar");
  Assert(((Array)toolbar!.GetType().GetField("icons",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(toolbar)!).Cast<IntPtr>().All(icon=>icon!=IntPtr.Zero),"Taskbar Previous, Play/Pause, and Next icons are available");
  object? Call(string name,params object[] args)=>typeof(MainWindow).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(win,args);
  T Get<T>(string name)=> (T)win.FindName(name);
  if(Environment.GetEnvironmentVariable("VOID_LAYOUT_VERIFY")=="1"){
    win.WindowState=WindowState.Maximized;
    var frame=new DispatcherFrame();Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>frame.Continue=false));Dispatcher.PushFrame(frame);win.UpdateLayout();
    var shell=Get<Border>("ShellFrame");var top=shell.PointToScreen(new Point(0,0));var bottom=shell.PointToScreen(new Point(shell.ActualWidth,shell.ActualHeight));
    var scale=PresentationSource.FromVisual(win)!.CompositionTarget.TransformToDevice;var area=SystemParameters.WorkArea;
    Assert(top.X>=area.Left*scale.M11-1&&top.Y>=area.Top*scale.M22-1&&bottom.X<=area.Right*scale.M11+1&&bottom.Y<=area.Bottom*scale.M22+1,"Maximized shell stays inside work area above taskbar");
    SaveRender(win,"maximized-fixed.png");win.WindowState=WindowState.Normal;win.UpdateLayout();Assert(shell.Margin==new Thickness(0),"Restore removes maximized frame inset");
    typeof(MainWindow).GetMethod("OpenMediaArguments",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(win,new object[]{new[]{wav}});
    Assert(Get<ListBox>("QueueList").Items.Count==1,"Opening a file argument queues the requested media");
    win.Close();app.Shutdown();Console.WriteLine("LAYOUT AND FILE OPEN CHECKS PASSED");return;
  }
  Assert(Get<ListBox>("QueueList").Items.Count==0,"Queue starts empty without auto-enqueuing the library");
  Assert(!new AppPreferences().Animations,"Spectrum is disabled by default");
  Call("ImportDroppedFiles",new string[]{a.Path,b.Path,a.Path},Get<Border>("QueuePanelCard"));
  Assert(Get<ListBox>("QueueList").Items.Count==2,"Multi-file queue drop deduplicates existing files");
  var queueFirst=(Track)Get<ListBox>("QueueList").Items[0];
  Call("MoveQueueTo",queueFirst,1);Assert(ReferenceEquals(Get<ListBox>("QueueList").Items[1],queueFirst),"Move to bottom preserves track identity");
  Call("MoveQueueTo",queueFirst,0);Assert(ReferenceEquals(Get<ListBox>("QueueList").Items[0],queueFirst),"Move to top preserves track identity");
  ((System.Collections.IList)typeof(MainWindow).GetField("queue",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!).Clear();
  ((HashSet<Track>)typeof(MainWindow).GetField("explicitQueue",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!).Clear();Call("SyncQueue");

  var artworkTimer=(DispatcherTimer)typeof(MainWindow).GetField("dashboardArtworkTimer",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!;
  Assert(artworkTimer.Interval==TimeSpan.FromMinutes(1)&&artworkTimer.IsEnabled,"Dashboard artwork timer runs every sixty seconds");
  var artworkUris=new HashSet<string>();for(int i=0;i<30;i++){var source=(BitmapImage)Get<Image>("HeroBackdrop").Source;Assert(source.PixelWidth>0,"Dashboard artwork decodes "+(i+1));artworkUris.Add(source.UriSource.ToString());if(i<29)Call("AdvanceDashboardArtwork");}
  Assert(artworkUris.Count==30,"Dashboard cycle contains thirty unique artwork resources");var lastArt=((BitmapImage)Get<Image>("HeroBackdrop").Source).UriSource;Call("AdvanceDashboardArtwork");Assert(((BitmapImage)Get<Image>("HeroBackdrop").Source).UriSource!=lastArt,"New artwork cycle never repeats the previous frame");
  var keys=new[]{"dashboard","music","videos","recent","watchlater","favorites","playlists","settings"};var seenBySection=keys.ToDictionary(k=>k,_=>new HashSet<string>());var previousBySection=new Dictionary<string,string>();
  for(int minute=0;minute<60;minute++){var currentImages=new HashSet<string>();foreach(string key in keys){var slot=Call("SectionArtwork",key)!;var source=(BitmapImage)slot.GetType().GetProperty("Source")!.GetValue(slot)!;string uri=source.UriSource.ToString();Assert(currentImages.Add(uri),"Unique image across tabs: "+key+" minute "+minute);if(previousBySection.TryGetValue(key,out var previous))Assert(previous!=uri,"No consecutive repeat: "+key);previousBySection[key]=uri;if(minute<30)seenBySection[key].Add(uri);}Call("AdvanceDashboardArtwork");}
  Assert(seenBySection.Values.All(images=>images.Count==30),"Every tab completes thirty unique images per cycle");
  var feature=(Border)Call("BuildFeaturedHero",a,false)!;var featureBrush=(ImageBrush)((Grid)feature.Child).Background;var previousSource=featureBrush.ImageSource;Call("AdvanceDashboardArtwork");Assert(!ReferenceEquals(previousSource,featureBrush.ImageSource),"Global rotation updates existing music banner binding");
  foreach(string page in new[]{"recent","watchlater","favorites","playlists","settings"}){Call("SelectView",page);win.UpdateLayout();Assert(Descendants<Border>(Get<StackPanel>("InfoPanel")).Any(b=>Equals(b.Tag,"RotatingSectionHero")),"Recent/favorite/playlist page exposes rotating hero: "+page);}Call("SelectView","all");
  var gallery=new DrawingVisual();using(var context=gallery.RenderOpen()){for(int i=1;i<=30;i++){var source=new BitmapImage(new Uri(Path.Combine(AppContext.BaseDirectory,$"Assets/Dashboard/scene-{i:00}.png")));context.DrawImage(source,new Rect(((i-1)%4)*400,((i-1)/4)*134,400,134));}}
  var galleryBitmap=new RenderTargetBitmap(1600,1072,96,96,PixelFormats.Pbgra32);galleryBitmap.Render(gallery);var galleryEncoder=new PngBitmapEncoder();galleryEncoder.Frames.Add(BitmapFrame.Create(galleryBitmap));using(var galleryFile=File.Create(Path.Combine(Environment.GetEnvironmentVariable("VOID_TEST_OUTPUT")??dir,"dashboard-gallery.png")))galleryEncoder.Save(galleryFile);

  Assert(!(bool)typeof(MainWindow).GetField("playing",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!,"Opening populated player panels does not start playback");
  Assert(Get<TextBlock>("HeroTitle").Text=="Test signal"&&Get<Image>("StripCover").Source!=null,"Current-track strip shows actual title and cover");
  Assert(Get<TextBlock>("FormatBadge").Text=="WAV"&&Get<TextBlock>("DepthBadge").Text=="16-bit"&&Get<TextBlock>("RateBadge").Text=="44.1 kHz","Quality badges use real WAV metadata");
  Get<Slider>("SeekSlider").Value=2;Assert(Math.Abs(Get<Slider>("HeroSeekSlider").Value-2)<.001,"Hero and Now Playing progress stay synchronized");Get<Slider>("SeekSlider").Value=0;
  Get<Slider>("HeroVolumeSlider").Value=.4;Assert(Math.Abs(Get<Slider>("VolumeSlider").Value-.4)<.001,"Hero volume controls actual player volume");Get<Slider>("VolumeSlider").Value=.2;
  Call("ShowQueueTab",true);Assert(Get<ScrollViewer>("LyricsPane").Visibility==Visibility.Visible&&Equals(Get<Button>("LyricsTab").Tag,"active"),"Lyrics tab selection is visible");Call("ShowQueueTab",false);
  Assert(Get<Border>("NavigationPanel").Visibility==Visibility.Visible && Get<ColumnDefinition>("NavColumn").Width.Value==76,"Navigation defaults to a visible icon rail");
  Call("ToggleNavigation_Click",win,new RoutedEventArgs()); Assert(Get<Border>("NavigationPanel").Visibility==Visibility.Visible,"Navigation opens");
  Assert(Descendants<Button>(Get<Border>("NavigationPanel")).Where(b=>b.Tag is string).All(b=>b.Content is Grid),"Navigation uses aligned icon, label and count columns");
  Assert(Descendants<Button>(Get<Border>("NavigationPanel")).First(b=>Equals(b.Tag,"recent")).Content is Grid nav && nav.Children.OfType<TextBlock>().Any(t=>t.Text=="2"),"Sidebar counts reflect the library");
  Call("ToggleNavigation_Click",win,new RoutedEventArgs()); Assert(Get<ColumnDefinition>("NavColumn").Width.Value==76,"Navigation minimizes to an icon rail");
  Assert(!Descendants<Button>(Get<Border>("NavigationPanel")).Any(x=>x.Tag is "formats" or "downloaded"),"Unused sidebar destinations are removed");
  Assert(Get<ListBox>("PlaylistList").Visibility==Visibility.Collapsed,"Playlist management is kept out of the sidebar");
  Assert(Get<Border>("FormatsPanelCard").Visibility==Visibility.Collapsed && Get<Border>("NowPanelCard").Height>=342,"Now Playing replaces the removed format panel");
  Assert(Get<StackPanel>("NavigationBrandText").Visibility==Visibility.Collapsed,"Collapsed rail hides labels while retaining icons");
  win.UpdateLayout();
  foreach(var button in Descendants<Button>(Get<Border>("NavigationPanel")).Where(x=>x.Tag is string)) {
    var icon=((Grid)button.Content).Children.OfType<TextBlock>().First();
    double center=icon.TranslatePoint(new Point(icon.ActualWidth/2,0),button).X;
    Assert(Math.Abs(center-button.ActualWidth/2)<1,"Collapsed navigation icon is centered: "+button.Tag);
  }
  Assert(Get<Image>("NowCoverImage").Stretch==Stretch.Uniform&&Get<Image>("StripCover").Stretch==Stretch.Uniform,"Playback artwork preserves the full image");
  Assert(Get<ScrollViewer>("MainScroll").VerticalScrollBarVisibility==ScrollBarVisibility.Hidden,"Main scrollbar is hidden");
  Call("SelectView","all"); Assert(Get<ListBox>("TrackList").Items.Count==2,"Audio library view");
  Get<TextBox>("SearchBox").Text="Test signal"; Assert(Get<ListBox>("TrackList").Items.Count==1,"Search filters media");
  Call("SelectView","favorites"); Assert(Get<ListBox>("TrackList").Items.Count==1,"Favorites and navigation clear search");
  Call("SelectView","videos"); Assert(Get<ListBox>("TrackList").Items.Count==0,"Video filtering");
  foreach(var page in new[]{"dashboard","formats","settings","playlists","albums","recent","foryou","categories"}) { Call("SelectView",page); win.UpdateLayout(); Assert(true,"Page renders: "+page); }
  Call("SelectView","settings");Get<TextBox>("SearchBox").Text="second";Assert(Get<StackPanel>("LibraryPanel").Visibility==Visibility.Visible&&Get<ListBox>("TrackList").Items.Count==1,"Search works from settings and information pages");Get<TextBox>("SearchBox").Clear();
  Get<ListBox>("PlaylistList").SelectedIndex=0; Assert(Get<ListBox>("TrackList").Items.Count==1,"Playlist opens stored selection");
  var uiPlaylist=(MusicPlaylist)Get<ListBox>("PlaylistList").SelectedItem;
  uiPlaylist.TrackPaths.Add(b.Path);Call("RefreshView");win.UpdateLayout();
  var moveDown=Descendants<Button>(Get<StackPanel>("InfoPanel")).First(x=>Equals(x.ToolTip,"Move down"));
  Assert(moveDown.IsEnabled,"Playlist rows expose reorder controls");moveDown.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Assert(uiPlaylist.TrackPaths.SequenceEqual(new[]{b.Path,a.Path})&&LibraryStore.Load().Playlists[0].TrackPaths.SequenceEqual(uiPlaylist.TrackPaths),"Visible reorder controls persist the exact track order");
  win.UpdateLayout();Assert(!Descendants<Button>(Get<StackPanel>("InfoPanel")).First(x=>Equals(x.ToolTip,"Move up")).IsEnabled,"First playlist row cannot move above the start");
  SaveRender(win,"playlist-order-preview.png");uiPlaylist.TrackPaths.Remove(b.Path);Call("RefreshView");
  Call("SelectView","all"); Get<TextBox>("SearchBox").Text="Test signal"; Call("PrepareQueue",false); Assert(Get<ListBox>("QueueList").Items.Count==1,"Queue respects search results");
  Call("SelectView","all"); Call("PrepareQueue",false); Get<ListBox>("QueueList").SelectedIndex=0; Call("MoveQueue",1); Assert(((Track)Get<ListBox>("QueueList").Items[1]).Path==a.Path,"Queue reordering");
  var rank=RecommendationEngine.Rank(new[]{a,b},a); Assert(rank.Count==1 && rank[0]==b,"Recommendations exclude current media");
  Call("SelectView","dashboard"); win.Width=1100; win.Height=740; win.UpdateLayout(); Assert(Get<Grid>("DashboardPanel").ActualWidth>400,"Minimum window layout");
  Call("SelectView","settings");win.UpdateLayout();Get<ScrollViewer>("MainScroll").ScrollToEnd();win.UpdateLayout();Assert(Get<ScrollViewer>("MainScroll").VerticalOffset>0,"Content scrolls with hidden scrollbar");
  win.Width=1500;win.Height=940;Call("SelectView","dashboard");win.UpdateLayout();
  SaveRender(win,"dashboard-preview.png");
  app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
    var dialog=app.Windows.OfType<Window>().First(w=>w!=win);dialog.UpdateLayout();
    var boxes=Descendants<TextBox>(dialog).ToArray();boxes[0].Text="Night orbit";boxes[1].Text="A collection for late-night listening.";
    dialog.UpdateLayout();SaveRender(dialog,"playlist-editor-preview.png");
    Descendants<Button>(dialog).First(b=>Equals(b.Content,"Create playlist")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  }));
  var edited=PlaylistDialog.Edit(win);Assert(edited?.Name=="Night orbit"&&edited?.Description.Contains("late-night")==true,"Playlist editor accepts name and description");
  app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
    var dialog=app.Windows.OfType<Window>().First(w=>w!=win);dialog.UpdateLayout();
    Descendants<CheckBox>(dialog).First().IsChecked=true;
    var search=Descendants<TextBox>(dialog).First();search.Text="second";dialog.UpdateLayout();
    Descendants<CheckBox>(dialog).First().IsChecked=true;search.Text="";dialog.UpdateLayout();SaveRender(dialog,"playlist-picker-preview.png");
    Descendants<Button>(dialog).First(b=>b.Content?.ToString()=="Add 2 items").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  }));
  var picked=PlaylistDialog.Pick(win,new[]{a,b},Array.Empty<string>());Assert(picked?.Count==2,"Playlist picker preserves selection through search");
  Assert(System.Windows.Shell.WindowChrome.GetWindowChrome(win)?.GlassFrameThickness==new Thickness(0),"Custom window chrome removes native white title frame");
  Assert(Get<Border>("ShellFrame").Margin==new Thickness(0)&&System.Windows.Shell.WindowChrome.GetWindowChrome(win)?.CornerRadius==new CornerRadius(20),"Rounded shell fills the window without a square outer frame");
  var region=CreateRectRgn(0,0,0,0);try{int type=GetWindowRgn(new System.Windows.Interop.WindowInteropHelper(win).Handle,region);Assert(type!=0&&!PtInRegion(region,0,0)&&PtInRegion(region,100,100),"Native window region removes the sharp screen corners");}finally{DeleteObject(region);}
  var library=(System.Collections.ObjectModel.ObservableCollection<Track>)typeof(MainWindow).GetField("tracks",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!;var originalLibrary=library.ToArray();
  var now=DateTime.UtcNow;for(int i=0;i<45;i++)library.Add(new Track{Path=Path.Combine(dir,$"history-{i}.wav"),AddedUtc=now.AddMinutes(i),LastPlayedUtc=now.AddMinutes(45-i)});
  foreach(string page in new[]{"recent","watchlater"}){typeof(MainWindow).GetField("view",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(win,page);var items=(List<Track>)Call("ResolveView")!;Assert(items.Count==30&&items[0].Path.EndsWith(page=="recent"?"history-44.wav":"history-0.wav"),"Recent page keeps the latest thirty in chronological order: "+page);}
  library.Clear();foreach(var track in originalLibrary)library.Add(track);Call("SelectView","all");

  Call("VideoFullscreen_Click",win,new RoutedEventArgs());
  Assert(app.Windows.Count==1,"Fullscreen does not maximize the app when no video is playing");
  void WaitFor(Func<bool> condition) {
    var until=DateTime.UtcNow.AddSeconds(12);
    while(!condition()&&DateTime.UtcNow<until) {
      var frame=new DispatcherFrame();var tick=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(40)};
      tick.Tick+=(_,_)=>{tick.Stop();frame.Continue=false;};tick.Start();Dispatcher.PushFrame(frame);
    }
    if(!condition()){var debugEngine=(MediaEngine)typeof(MainWindow).GetField("player",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!;Console.WriteLine($"TIMEOUT: state={debugEngine.Native.State}, time={debugEngine.Native.Time}, length={debugEngine.Native.Length}, duration={debugEngine.NaturalDuration}, media={debugEngine.Native.Media?.Mrl}");}
    Assert(condition(),"Video opens with a decoded frame");
  }
  var engine=(MediaEngine)typeof(MainWindow).GetField("player",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!;
  Call("PlaySet",new[]{a,b},null!,false);
  Call("PlaySet",new[]{a,b},a,false);WaitFor(()=>engine.NaturalDuration.HasTimeSpan);
  Assert(Get<ListBox>("QueueList").Items.Count==1&&ReferenceEquals(Get<ListBox>("QueueList").Items[0],a),"Clicking one media queues only that media");
  Call("PlaySet",new[]{a,b},null!,false);WaitFor(()=>engine.NaturalDuration.HasTimeSpan);
  Assert(Get<ListBox>("QueueList").Items.Count==2,"Explicit playlist play queues the playlist in order");
  Call("PlaySingle",b);WaitFor(()=>engine.NaturalDuration.HasTimeSpan);
  Assert(Get<ListBox>("QueueList").Items.Count==1&&ReferenceEquals(Get<ListBox>("QueueList").Items[0],b),"A library click replaces the previous playlist queue");
  Call("Enqueue",a);Call("PlaySingle",b);WaitFor(()=>engine.NaturalDuration.HasTimeSpan);
  Assert(Get<ListBox>("QueueList").Items.Count==2,"Manually added media remain in the queue when playing a selection");
  Get<Slider>("VolumeSlider").Value=.37;
  Assert(Get<TextBlock>("VolumePercent").Text=="37%","Volume percentage follows the master setting");
  Call("HandlePlaybackArrow",System.Windows.Input.Key.Up);Assert(Math.Abs(Get<Slider>("VolumeSlider").Value-.42)<.001,"Arrow Up increases volume exactly five percentage points");
  Call("HandlePlaybackArrow",System.Windows.Input.Key.Down);Assert(Math.Abs(Get<Slider>("VolumeSlider").Value-.37)<.001,"Arrow Down decreases volume exactly five percentage points");
  Get<Slider>("VolumeSlider").Value=1;Call("HandlePlaybackArrow",System.Windows.Input.Key.Up);Assert(Get<Slider>("VolumeSlider").Value==1,"Volume clamps at one hundred percent");
  Get<Slider>("VolumeSlider").Value=0;Call("HandlePlaybackArrow",System.Windows.Input.Key.Down);Assert(Get<Slider>("VolumeSlider").Value==0,"Volume clamps at zero percent");Get<Slider>("VolumeSlider").Value=.37;

  foreach(var audio in new[]{a,b}) {
    Call("PlayTrack",audio,false);WaitFor(()=>engine.NaturalDuration.HasTimeSpan);
    Assert(Math.Abs(engine.Volume-.37)<.001&&Math.Abs(Get<Slider>("VolumeSlider").Value-.37)<.001,"Audio decoder preserves volume across media changes");
  }
  Call("PlayPause_Click",win,new RoutedEventArgs());
  Call("SelectView","dashboard");
  var scrub=Get<Slider>("HeroSeekSlider");
  scrub.RaiseEvent(new System.Windows.Controls.Primitives.DragStartedEventArgs(0,0){RoutedEvent=System.Windows.Controls.Primitives.Thumb.DragStartedEvent});
  scrub.Value=2;
  Assert(Get<TextBlock>("PositionText").Text=="00:02"&&((ToolTip)scrub.ToolTip).Content.ToString()!.StartsWith("00:02"),"Dragging the timeline previews the target time");
  scrub.RaiseEvent(new System.Windows.Controls.Primitives.DragCompletedEventArgs(0,0,false){RoutedEvent=System.Windows.Controls.Primitives.Thumb.DragCompletedEvent});
  WaitFor(()=>Math.Abs(engine.Native.Time-2000)<200); Assert(Math.Abs(engine.Position.TotalSeconds-2)<.2,"Releasing the timeline seeks to the previewed time");
  foreach(var name in new[]{"HeroSeekSlider","SeekSlider"}) {
    var timeline=Get<Slider>(name);win.UpdateLayout();
    Call("SeekToPoint",timeline,new Point(5.5+(timeline.ActualWidth-11)*.75,timeline.ActualHeight/2));
    for(int tick=0;tick<8;tick++){Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.Background);Assert(Math.Abs(timeline.Value-3)<.02,"Timeline stays at clicked point while decoder seeks: "+name);}
    WaitFor(()=>Math.Abs(engine.Native.Time-3000)<200);
    Assert(Math.Abs(timeline.Value-3)<.02,"Clicking a timeline point seeks directly: "+name);
  }
  foreach(bool videoDecoder in new[]{false,true}) {
    using var seekEngine=new MediaEngine(videoDecoder);
    var report=typeof(MediaEngine).GetMethod("ApplyNativePosition",BindingFlags.Instance|BindingFlags.NonPublic)!;
    foreach(var pair in new[]{(old:1d,target:3d),(old:3d,target:1d)}) {
      seekEngine.Position=TimeSpan.FromSeconds(pair.target);
      report.Invoke(seekEngine,new object[]{(long)(pair.old*1000)});
      Assert(Math.Abs(seekEngine.Position.TotalSeconds-pair.target)<.001,"Stale decoder time cannot bounce seek position: video="+videoDecoder+" target="+pair.target);
      report.Invoke(seekEngine,new object[]{(long)(pair.target*1000)});
      Assert(Math.Abs(seekEngine.Position.TotalSeconds-pair.target)<.001,"Decoder acknowledges forward/backward seek: video="+videoDecoder);
    }
  }
  foreach(var fixture in new[]{"landscape","portrait"}) {
    var video=new Track{Path=Path.Combine(AppContext.BaseDirectory,"Fixtures",fixture+".mp4")};
    Call("PlayTrack",video,false);
    var surface=Get<VlcSurface>("VideoSurface");
    WaitFor(()=>surface.NaturalVideoWidth>0&&surface.NaturalDuration.HasTimeSpan);
    WaitFor(()=>((Image)surface).Source is BitmapSource);
    var preview=Get<Image>("NowCoverImage");
    Assert(ReferenceEquals(preview.Source,((Image)surface).Source),"Now Playing shares the live decoded frame: "+fixture);
    byte[] PreviewPixels(){var bitmap=(BitmapSource)preview.Source;var pixels=new byte[bitmap.PixelWidth*bitmap.PixelHeight*4];bitmap.CopyPixels(pixels,bitmap.PixelWidth*4,0);return pixels;}
    var initialPreview=PreviewPixels();
    WaitFor(()=>!initialPreview.SequenceEqual(PreviewPixels()));
    Assert(true,"Now Playing video pixels advance during playback: "+fixture);
    Call("UpdateVisualCover",video);
    Assert(ReferenceEquals(preview.Source,((Image)surface).Source),"Thumbnail refresh preserves live Now Playing video: "+fixture);
    Assert(Math.Abs(surface.Volume-.37)<.001,"Video decoder preserves the shared volume");
    win.UpdateLayout();
    Assert(surface.Stretch==Stretch.Uniform&&Get<Image>("HeroBackdrop").Visibility==Visibility.Collapsed,"Video uses original aspect ratio on a black background: "+fixture);
    Assert(Get<Border>("VideoCard").ActualHeight>310,"Video viewport adapts to its aspect ratio: "+fixture);
    var bounds=new Rect(win.Left,win.Top,win.Width,win.Height);var state=win.WindowState;var source=surface.Source;
    Call("PlayPause_Click",win,new RoutedEventArgs()); // Pause before moving the live decoder.
    Call("SetPosition",TimeSpan.FromSeconds(2));
    Call("HandlePlaybackArrow",System.Windows.Input.Key.Right);Assert(Math.Abs(surface.Position.TotalSeconds-7)<.01,"Right arrow seeks exactly five seconds: "+fixture);
    Call("HandlePlaybackArrow",System.Windows.Input.Key.Left);Assert(Math.Abs(surface.Position.TotalSeconds-2)<.01,"Left arrow seeks exactly five seconds: "+fixture);
    Call("SetPosition",TimeSpan.Zero);Call("HandlePlaybackArrow",System.Windows.Input.Key.Left);Assert(surface.Position==TimeSpan.Zero,"Seeking never goes below zero");
    Call("SetPosition",TimeSpan.FromSeconds(7));Call("HandlePlaybackArrow",System.Windows.Input.Key.Right);Assert(surface.Position.TotalSeconds<=surface.NaturalDuration.TimeSpan.TotalSeconds,"Seeking clamps at media duration");
    Call("SetPosition",TimeSpan.FromSeconds(2));
    WaitFor(()=>Math.Abs(surface.DecodedPosition.TotalSeconds-2)<.2);
    Assert(ReferenceEquals(preview.Source,((Image)surface).Source),"Now Playing remains synchronized after seeking: "+fixture);
    Get<Slider>("HeroVolumeSlider").Focus();
    var routed=new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,PresentationSource.FromVisual(win),0,System.Windows.Input.Key.Right){RoutedEvent=System.Windows.Input.Keyboard.PreviewKeyDownEvent};
    Get<Slider>("HeroVolumeSlider").RaiseEvent(routed);
    Assert(routed.Handled&&Math.Abs(surface.Position.TotalSeconds-7)<.01,"Arrow routing seeks once even with a volume slider focused");
    Call("SetPosition",TimeSpan.FromSeconds(2));WaitFor(()=>Math.Abs(surface.DecodedPosition.TotalSeconds-2)<.2);
    var position=surface.Position;
    Call("VideoFullscreen_Click",win,new RoutedEventArgs());win.UpdateLayout();
    var full=app.Windows.OfType<Window>().Single(w=>w!=win);full.UpdateLayout();
    Assert(full.Title=="VOID · Video"&&ReferenceEquals(Window.GetWindow(surface),full),"Fullscreen contains the original video surface: "+fixture);
    Assert(win.WindowState==state&&new Rect(win.Left,win.Top,win.Width,win.Height)==bounds,"Fullscreen preserves main-window size and location: "+fixture);
    Assert(!Descendants<TextBox>(full).Any(),"Fullscreen contains no dashboard or search UI");
    SaveRender(full,fixture+"-fullscreen.png");
    Call("ExitVideoFullscreen");win.UpdateLayout();
    Assert(ReferenceEquals(surface.Parent,Get<Grid>("VideoHost"))&&surface.Source==source&&Math.Abs((surface.Position-position).TotalSeconds)<.2,"Exit restores the same decoder and paused position: "+fixture);
    SaveRender(win,fixture+"-player.png");
  }
  foreach(var spec in new[]{("flac","transcode{acodec=flac}:","raw"),("ogg","transcode{acodec=vorb,ab=96}:","ogg")}) {
    var file=FormatFixtures.Convert(a.Path,Path.Combine(dir,"codec-check."+spec.Item1),spec.Item2,spec.Item3);
    Call("PlayTrack",new Track{Path=file},false);WaitFor(()=>engine.NaturalDuration.HasTimeSpan);WaitFor(()=>engine.Native.Time>0);
    Assert(engine.NaturalDuration.TimeSpan.TotalSeconds>3&&Math.Abs(engine.Volume-.37)<.001,"Real decoded playback and volume: "+spec.Item1);
  }
  var mkv=FormatFixtures.Convert(Path.Combine(AppContext.BaseDirectory,"Fixtures","landscape.mp4"),Path.Combine(dir,"codec-check.mkv"),"","avformat{mux=matroska}");
  Call("PlayTrack",new Track{Path=mkv},false);WaitFor(()=>Get<VlcSurface>("VideoSurface").NaturalDuration.HasTimeSpan&&Get<VlcSurface>("VideoSurface").DecodedPosition.TotalSeconds>0);
  Assert(Get<VlcSurface>("VideoSurface").NaturalVideoWidth>0,"Real MKV container decodes video frames");
  Call("PlayTrack",a,false);Call("PlayPause_Click",win,new RoutedEventArgs());
  Assert(!System.Windows.Data.BindingOperations.IsDataBound(Get<Image>("NowCoverImage"),Image.SourceProperty),"Switching back to music restores static artwork");
  Call("SelectView","all");var played = Get<ListBox>("TrackList").Items.OfType<Track>().ToList();played[0].LastPlayedUtc=DateTime.UtcNow;played[1].LastPlayedUtc=default;Call("SelectView","watchlater");Assert(Get<ListBox>("TrackList").Items.Count==1,"Watch Recently filters actual playback history");
  foreach(var libraryPage in new[]{"recent","watchlater"}) {
    Call("SelectView",libraryPage);win.UpdateLayout();
    Assert(Get<StackPanel>("InfoPanel").Visibility==Visibility.Visible&&Get<StackPanel>("LibraryPanel").Visibility==Visibility.Collapsed,"Library uses artwork cards: "+libraryPage);
    foreach(var tab in new[]{"Videos","Music"}) {
      Descendants<Button>(Get<StackPanel>("InfoPanel")).First(x=>Equals(x.Content,tab)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();
      Assert(Descendants<Button>(Get<StackPanel>("InfoPanel")).Any(x=>Equals(x.Content,tab)&&Equals(x.Tag,"active")),"Library media tab switches: "+libraryPage+" "+tab);
    }
    SaveRender(win,libraryPage+"-cards.png");
  }
  Call("SelectView","downloaded");Assert(Get<ListBox>("TrackList").Items.Count==2,"Downloaded shows local imported files");
  Call("SelectView","dashboard");Call("ToggleNavigation_Click",win,new RoutedEventArgs());win.UpdateLayout();SaveRender(win,"sidebar-preview.png");
  Get<Slider>("VolumeSlider").Value=.2;
  foreach(var page in new[]{"all","videos","playlists","settings"}) {Call("SelectView",page);win.UpdateLayout();SaveRender(win,page+"-page.png");Assert(Get<StackPanel>("InfoPanel").Visibility==Visibility.Visible,"Reference workspace renders: "+page);}
  Call("SelectView","all");foreach(var tab in new[]{"Albums","Artists","Genres","Folders","Songs"}){var button=Descendants<Button>(Get<StackPanel>("InfoPanel")).First(b=>Equals(b.Content,tab));button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();Assert(Get<StackPanel>("InfoPanel").ActualHeight>200,"Music tab works: "+tab);}
  Call("SelectView","settings");
  foreach(var section in new[]{"Playback","Appearance","Library","Hotkeys","Privacy","Advanced","General"}){typeof(MainWindow).GetField("settingsSection",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(win,section);Call("BuildRichPage");win.UpdateLayout();Assert(Get<StackPanel>("InfoPanel").ActualHeight>200,"Settings section renders: "+section);if(section=="Appearance")SaveRender(win,"appearance-settings.png");}
  var settingsHero=(Border)Get<StackPanel>("InfoPanel").Children[0];
  Assert(Descendants<Button>(settingsHero).Count(b=>Descendants<TextBlock>(b).Any(t=>t.Text is "Apply Changes" or "Cancel" or "Reset to Default"))==3,"All three settings actions are inside the hero banner");
  SaveRender(win,"settings-hero-actions.png");
  var draft=(AppPreferences)typeof(MainWindow).GetField("settingsDraft",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!;draft.SeekSeconds=15;draft.Animations=false;
  draft.ArtworkIntervalSeconds=0;draft.SectionImages["dashboard"]="builtin:5";
  Call("ApplySettingsDraft");Assert(LibraryStore.Load().Preferences.SeekSeconds==15&&!LibraryStore.Load().Preferences.Animations,"Apply Changes persists real settings");
  Assert(!artworkTimer.IsEnabled,"Static artwork stops the rotation timer");
  Assert(((BitmapImage)Get<Image>("HeroBackdrop").Source).UriSource.ToString().Contains("scene-05"),"Per-section artwork selection updates the live hero");
  Assert(LibraryStore.Load().Preferences.SectionImages["dashboard"]=="builtin:5","Per-section image selection persists");

  draft.SeekSeconds=30;Descendants<Button>(Get<StackPanel>("InfoPanel")).First(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Cancel").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Assert(((AppPreferences)typeof(MainWindow).GetField("settingsDraft",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!).SeekSeconds==15,"Cancel discards uncommitted settings");
  var menu=(ContextMenu)Call("CreateMediaMenu",Get<Button>("PlayButton"))!;
  var menuItem=new MenuItem{Header="Track actions"};menuItem.Items.Add(new MenuItem{Header="Add to playlist"});menu.Items.Add(menuItem);menu.Items.Add(new MenuItem{Header="Play / pause"});menu.IsOpen=true;menu.UpdateLayout();menuItem.ApplyTemplate();
  Assert(menu.Template!=null&&menuItem.Template.FindName("MenuRow",menuItem)!=null,"Context menu rows use the custom dark template without a system icon gutter");
  SaveRender(menu,"menu-preview.png");menu.IsOpen=false;
  var fixturePath=Path.Combine(AppContext.BaseDirectory,"Fixtures","landscape.mp4");
  string thumbnail=VideoThumbnails.CachePath(fixturePath);if(File.Exists(thumbnail))File.Delete(thumbnail);
  var extraction=VideoThumbnails.EnsureAsync(fixturePath);WaitFor(()=>extraction.IsCompleted);
  Assert(extraction.Result && File.Exists(thumbnail),"Video thumbnail extracted and persisted from decoded frame");
  var stamp=File.GetLastWriteTimeUtc(thumbnail);var cached=VideoThumbnails.EnsureAsync(fixturePath);WaitFor(()=>cached.IsCompleted);
  Assert(cached.Result&&File.GetLastWriteTimeUtc(thumbnail)==stamp,"Cached thumbnail reused without re-extraction");
  Assert(typeof(MainWindow).GetMethod("TrackArt",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,new object[]{new Track{Path=fixturePath}}) is BitmapImage,"Video cards load their own cached frame");
  var importedVideo=Path.Combine(AppContext.BaseDirectory,"Fixtures","portrait.mp4");
  string importedThumbnail=VideoThumbnails.CachePath(importedVideo);if(File.Exists(importedThumbnail))File.Delete(importedThumbnail);
  Call("AddPaths",(object)new[]{importedVideo});WaitFor(()=>File.Exists(importedThumbnail));
  Assert(File.Exists(importedThumbnail),"Import automatically creates video artwork");
  Call("SelectView","recent");
  var importedTrack=Get<ListBox>("TrackList").Items.OfType<Track>().Single(t=>t.Path==importedVideo);importedTrack.LastPlayedUtc=DateTime.UtcNow;
  Call("SelectView","watchlater");
  Assert(Get<ListBox>("TrackList").Items.OfType<Track>().Any(t=>t.IsVideo)&&Get<ListBox>("TrackList").Items.OfType<Track>().Any(t=>!t.IsVideo),"Playback history includes music and video");
  Descendants<Button>(Get<StackPanel>("InfoPanel")).First(x=>Equals(x.Content,"Videos")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();
  Assert(Descendants<Image>(Get<StackPanel>("InfoPanel")).Count(image=>image.Source is not BitmapImage bitmap||bitmap.UriSource?.ToString().Contains("/Assets/Dashboard/")!=true)==1,"Videos tab displays only the video artwork card");
  SaveRender(win,"history-video-cards.png");
  Assert(Math.Abs(Get<Slider>("VolumeSlider").Value-.2)<.001,"Thumbnail extraction preserves master playback volume");
  Assert(win.Icon!=null,"Window icon is loaded from the packaged resource");
  foreach(var page in new[]{"foryou","favorites","recent","watchlater","playlists","videos"}) {
    Call("SelectView",page);win.UpdateLayout();
    foreach(var mode in new[]{"List view","Grid view"}) {
      var toggle=Descendants<Button>(Get<StackPanel>("InfoPanel")).First(x=>Equals(x.ToolTip,mode));toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();
      string key=page=="playlists"?"playlist":page;
      Assert(LibraryStore.Load().Preferences.ListViews[key]==(mode=="List view"),"Display mode is saved: "+page+" "+mode);
      if(page=="videos") {
        var videoPanel=Get<StackPanel>("InfoPanel");
        var heroGrid=(Grid)((Border)videoPanel.Children[0]).Child;
        Assert(heroGrid.Background is ImageBrush backdrop&&backdrop.ImageSource!=null&&Descendants<Image>(videoPanel).Any(image=>image.Source!=null),"Video backdrop and media thumbnail remain visible in "+mode);
      }
    }
    SaveRender(win,page+"-display-mode.png");
  }
  foreach(var page in new[]{"recent","favorites","watchlater","foryou","playlists"}) {
    Call("SelectView","dashboard");Call("SelectView",page);win.UpdateLayout();
    var tabs=Descendants<Button>(Get<StackPanel>("InfoPanel")).Where(x=>x.Content is string text&&new[]{"All","Music","Videos"}.Contains(text)).ToList();
    Assert(tabs.Count==3 && Equals(tabs[0].Content,"All") && Equals(tabs[0].Tag,"active"),"All is the default category: "+page);
    tabs[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();
    Assert(Equals(Descendants<Button>(Get<StackPanel>("InfoPanel")).First(x=>Equals(x.Content,"Videos")).Tag,"active"),"Video category can be selected: "+page);
    Call("SelectView","dashboard");Call("SelectView",page);
    Assert(Equals(Descendants<Button>(Get<StackPanel>("InfoPanel")).First(x=>Equals(x.Content,"All")).Tag,"active"),"Reopening category resets to All: "+page);
  }
  Call("SelectView","favorites");
  Assert(Descendants<Button>(Get<StackPanel>("InfoPanel")).Any(x=>Equals(x.Content,"Music"))&&Descendants<Button>(Get<StackPanel>("InfoPanel")).Any(x=>Equals(x.Content,"Videos")),"Favorites provides separate Music and Videos tabs");
  Call("PlaySingle",a);Call("SelectView","player");win.UpdateLayout();
  object[] taskbarClick=[new System.Windows.Interop.WindowInteropHelper(win).Handle,0x0111,(IntPtr)((0x1800<<16)|2),IntPtr.Zero,false];
  toolbar!.GetType().GetMethod("WindowMessage",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(toolbar,taskbarClick);
  Assert((bool)taskbarClick[4]&&!(bool)typeof(MainWindow).GetField("playing",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!,"Taskbar Pause button receives the standard Windows thumbnail click");
  object[] taskbarResume=[new System.Windows.Interop.WindowInteropHelper(win).Handle,0x0111,(IntPtr)((0x1800<<16)|2),IntPtr.Zero,false];toolbar.GetType().GetMethod("WindowMessage",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(toolbar,taskbarResume);
  Assert((bool)taskbarResume[4]&&(bool)typeof(MainWindow).GetField("playing",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!,"Taskbar Resume button restores playback");
  Assert(Descendants<TextBlock>(Get<StackPanel>("RightPanels")).Any(x=>x.Text=="▶ Playing"),"Detail queue identifies the playing media");
  Call("PlayPause_Click",win,new RoutedEventArgs());
  Assert(Descendants<TextBlock>(Get<StackPanel>("RightPanels")).Any(x=>x.Text=="Ⅱ Paused"),"Detail queue updates its paused marker");
  Call("PlayPause_Click",win,new RoutedEventArgs());
  Assert(Descendants<TextBlock>(Get<StackPanel>("RightPanels")).Any(x=>x.Text=="▶ Playing"),"Detail queue restores playing marker on resume");
  Assert((bool)Call("HandleMediaCommand",14)!,"Hardware play/pause command is handled");
  Assert(Get<Button>("PlayButton").Content!.ToString()=="\uE768","Hardware play/pause pauses current media");
  Call("HandleMediaCommand",14);
  Assert(Get<Button>("PlayButton").Content!.ToString()=="\uE769","Hardware play/pause resumes current media");
  Assert(!(bool)Call("HandleMediaCommand",0)!,"Unrelated hardware commands are left untouched");
  PlaybackExperience.Verify(win,a,new Track{Path=Path.Combine(AppContext.BaseDirectory,"Fixtures","landscape.mp4")});Get<Slider>("VolumeSlider").Value=.2;
  Responsiveness.Verify(win);
  var trayField=typeof(MainWindow).GetField("trayIcon",BindingFlags.Instance|BindingFlags.NonPublic)!;
  var nativeTray=trayField.GetValue(win)!;
  Assert((bool)nativeTray.GetType().GetProperty("Available")!.GetValue(nativeTray)!,"Native tray icon is registered");
  var currentBeforeTray=typeof(MainWindow).GetField("current",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win);
  bool playingBeforeTray=(bool)typeof(MainWindow).GetField("playing",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!;
  win.Close();Assert(!win.IsVisible,"Close hides the main window in the tray");
  Assert(!(bool)typeof(MainWindow).GetField("windowClosing",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!,"Hide leaves media decoders alive");
  Assert((bool)typeof(MainWindow).GetField("playing",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)! == playingBeforeTray,"Closing preserves playback state");
  Call("ShowTrayMenu");
  var trayWindow=(Window)typeof(MainWindow).GetField("trayMenu",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!;trayWindow.UpdateLayout();
  var trayLabels=Descendants<TextBlock>(trayWindow).Select(t=>t.Text).ToList();
  Assert(trayLabels.Contains("Next music")&&trayLabels.Contains("Previous music")&&trayLabels.Contains("Quit"),"Custom tray menu exposes transport and exit actions");
  Assert(Descendants<Button>(trayWindow).Count()==4&&Descendants<TextBlock>(trayWindow).Count(t=>t.FontFamily.Source=="Segoe MDL2 Assets")==4,"Each tray action has its own icon");
  Assert(trayLabels.Contains(playingBeforeTray?"Stop":"Resume"),"Tray label reflects current playback");
  SaveRender(trayWindow,"tray-menu-preview.png");trayWindow.Close();
  Call("ToggleTrayPlayback");Assert((bool)typeof(MainWindow).GetField("playing",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)! != playingBeforeTray,"Tray transport toggles playback while hidden");
  Call("ToggleTrayPlayback");Call("RestoreFromTray");Assert(win.IsVisible&&ReferenceEquals(currentBeforeTray,typeof(MainWindow).GetField("current",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)),"Tray click restores the same player and media");
  typeof(MainWindow).GetField("allowTrayExit",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(win,true);
  win.Close(); Assert(Math.Abs(LibraryStore.Load().Volume-.2)<.001,"Settings survive app close");
  Assert(!(bool)nativeTray.GetType().GetProperty("Available")!.GetValue(nativeTray)!,"Actual exit removes the tray icon");

  var playlist=new MusicPlaylist{Name="New",Description="A test collection"};
  Assert(PlaylistOperations.Add(playlist,new[]{a,a,b})==2,"Playlist additions deduplicate");
  Assert(PlaylistOperations.Move(playlist,a.Path,1)&&playlist.TrackPaths[1]==a.Path,"Playlist reorder persists order");
  Assert(!PlaylistOperations.Move(playlist,a.Path,1),"Playlist boundary does not corrupt order");
  var favorite=new Track{Path="C:/favorites/preferred.mp3",IsFavorite=true};
  var skipped=new Track{Path="C:/skip/skipped.mp3",PlayCount=20,SkipCount=20,PlayedSeconds=25};
  var finished=new Track{Path="C:/watch/finished.mp4",PlayCount=3,CompletionCount=3,PlayedSeconds=300,DurationSeconds=100};
  var fresh=new Track{Path="C:/watch/new.mp4"};
  var picks=RecommendationEngine.Recommend(new[]{favorite,skipped,finished,fresh},null,10);
  Assert(picks.First(x=>x.Track==favorite).Score>picks.First(x=>x.Track==skipped).Score,"Favorite outweighs repeated early skips");
  Assert(picks.First(x=>x.Track==fresh).Score>RecommendationEngine.Recommend(new[]{fresh})[0].Score,"Viewing history boosts related discovery");
  Assert(picks.All(x=>!string.IsNullOrEmpty(x.Reason)),"Recommendations explain each suggestion");
  Assert(RecommendationEngine.Rank(new[]{a,a,b},null,20).Count==2,"Recommendations have no duplicates");
  Assert(RecommendationEngine.Rank(Array.Empty<Track>()).Count==0,"Empty recommendation library");
  WaveMetadata.Read(a);Assert(a.BitDepth==16&&a.SampleRateHz==44100&&Math.Abs(a.DurationSeconds-4)<.001,"WAV metadata duration and quality are accurate");
  var autoChapters=ChapterService.Get(a,120);Assert(autoChapters.Count==3&&autoChapters[1].Seconds==40&&autoChapters[2].Seconds==80,"Automatic chapter points divide duration safely");
  ChapterService.Add(a,"The signal",30);ChapterService.Add(a,"Updated signal",30.1);Assert(a.Chapters.Count==1&&a.Chapters[0].Title=="Updated signal","Nearby saved chapters update instead of duplicating");
  ChapterService.Add(a,"Finale",90);Assert(ChapterService.Get(a,60).Count==2,"Chapters outside media duration are ignored");
  Assert(ChapterService.Get(a,double.NaN).Count==0,"Invalid duration creates no seek targets");
  LibraryStore.Save(new LibraryState{TrackStats=[a]});Assert(LibraryStore.Load().TrackStats[0].Chapters.Count==2,"Named chapters persist with library");
  var mp3=new Track{Path=Path.Combine(dir,"metadata.mp3")};var frames=new byte[834];frames[0]=frames[417]=255;frames[1]=frames[418]=251;frames[2]=frames[419]=144;File.WriteAllBytes(mp3.Path,frames);AudioMetadata.Read(mp3);Assert(mp3.SampleRateHz==44100&&mp3.Channels==2,"MP3 badges read validated frame headers");
  var invalid=new Track{Path=Path.Combine(dir,"invalid.mp3")};File.WriteAllBytes(invalid.Path,new byte[32]);AudioMetadata.Read(invalid);Assert(invalid.SampleRateHz==0&&invalid.Channels==0,"Malformed metadata does not invent audio quality");
  var artMethod=typeof(MainWindow).GetMethod("TrackArt",BindingFlags.Static|BindingFlags.NonPublic)!;
  var cover=Path.Combine(dir,"cover.png");var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(1,1,96,96,PixelFormats.Bgra32,null,new byte[]{90,180,230,255},4)));using(var stream=File.Create(cover))encoder.Save(stream);
  Assert(artMethod.Invoke(null,new object[]{a}) is DrawingImage,"A track without artwork never borrows the folder cover");
  string ownCover=Path.ChangeExtension(a.Path,".png");File.Copy(cover,ownCover,true);
  Assert(artMethod.Invoke(null,new object[]{a}) is BitmapImage own && own.UriSource.LocalPath==ownCover,"Matching per-file artwork is used only for its own track");
  Assert(artMethod.Invoke(null,new object[]{b}) is DrawingImage,"Another playlist track does not inherit that cover");
  File.Delete(ownCover);
  using(var tagged=TagLib.File.Create(b.Path)){tagged.Tag.Pictures=new[]{new TagLib.Picture(cover){Type=TagLib.PictureType.FrontCover}};tagged.Save();}
  Assert(artMethod.Invoke(null,new object[]{b}) is BitmapImage embedded && embedded.UriSource==null,"Embedded artwork is read from the media itself");
  Assert(artMethod.Invoke(null,new object[]{a}) is DrawingImage,"Embedded artwork is never shared with neighboring media");
  Assert(new Track{Path="movie.mkv"}.IsVideo && new Track{Path="movie.webm"}.IsVideo && !new Track{Path="song.flac"}.IsVideo,"Expanded format detection distinguishes audio and video");
  
  Console.WriteLine("ALL CHECKS PASSED"); app.Shutdown();
 }
 static void Assert(bool value,string label) { if(!value)throw new Exception(label); Console.WriteLine("PASS: "+label); }
 static IEnumerable<T> Descendants<T>(DependencyObject parent) where T:DependencyObject {for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){var c=VisualTreeHelper.GetChild(parent,i);if(c is T t)yield return t;foreach(var d in Descendants<T>(c))yield return d;}}
 static void SaveRender(FrameworkElement window,string file){var bitmap=new RenderTargetBitmap((int)window.ActualWidth,(int)window.ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(window);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var stream=File.Create(System.IO.Path.Combine(Environment.GetEnvironmentVariable("VOID_TEST_OUTPUT") ?? AppContext.BaseDirectory,file));encoder.Save(stream);}
}









