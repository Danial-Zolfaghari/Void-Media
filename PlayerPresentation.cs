using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using VoidAudio.Models;
using VoidAudio.Services;
namespace VoidAudio;

public partial class MainWindow
{
    private Track? presentedTrack;
    private readonly SoundSpectrum soundSpectrum=new();
    private int durationProbeVersion;
    private bool visualizerEnabled, windowClosing;
    private double previousVolume=.65;
    private static readonly (float Rate,string Label)[] PlaybackRates=[
        (.5f,"0.5×"),(.75f,"0.75×"),(1f,"1×"),(1.25f,"1.25×"),
        (1.5f,"1.5×"),(1.75f,"1.75×"),(2f,"2×"),(2.25f,"2.25×"),(2.5f,"2.5×")
    ];

    private void InitializePlayerPanels()
    {
        BuildFormatTiles();
        queue.Clear();SyncQueue();
        if(tracks.Count>0) { PresentTrack(tracks[0]); }
        Closing+=(_,_)=>{windowClosing=true;durationProbeVersion++;};
    }
    private void PresentTrack(Track t)
    {
        presentedTrack=t;AudioMetadata.Read(t);
        HeroTitle.Text=FooterTitle.Text=t.Title;
        HeroSubtitle.Text=FooterSubtitle.Text=t.Collection;
        UpdateNowPlayingImage(t);StripCover.Source=TrackArt(t);
        NowCoverPlaceholder.Visibility=StripPlaceholder.Visibility=Visibility.Collapsed;
        FormatBadge.Text=t.Format;
        DepthBadge.Text=t.BitDepth>0?$"{t.BitDepth}-bit":t.Channels==2?"STEREO":t.Channels==1?"MONO":t.Kind.ToUpperInvariant();
        RateBadge.Text=t.SampleRateHz>0?$"{t.SampleRateHz/1000.0:0.#} kHz":"LOCAL";
        if(current==null) { DurationText.Text=t.LengthLabel;SeekSlider.Maximum=Math.Max(1,t.DurationSeconds); }
        HeroSeekSlider.IsEnabled=SeekSlider.IsEnabled=current!=null&&durationKnown;
        LoadLyrics(t);UpdateFavoriteIcons();UpdateQueueMarkers();
    }
    private void MediaPresentationOpened()
    {
        if(current==null)return;
        PresentTrack(current);RefreshDetachedContent();
        if(view=="player")BuildRichPage();
    }
    private void UpdateNowPlayingImage(Track track)
    {
        if(ReferenceEquals(track,current)&&track.IsVideo)
        {
            // Bind the decoded ImageSource dependency property, not VlcSurface.Source (the media URI).
            System.Windows.Data.BindingOperations.SetBinding(NowCoverImage,Image.SourceProperty,
                new System.Windows.Data.Binding{Source=VideoSurface,Path=new PropertyPath(Image.SourceProperty),Mode=System.Windows.Data.BindingMode.OneWay});
        }
        else
        {
            System.Windows.Data.BindingOperations.ClearBinding(NowCoverImage,Image.SourceProperty);
            NowCoverImage.Source=TrackArt(track);
        }
    }
    private void UpdateQueueMarkers()
    {
        UpdateDetailQueueMarkers();
        for(int i=0;i<queue.Count;i++){queue[i].QueueNumber=i+1;queue[i].IsCurrent=ReferenceEquals(queue[i],current);queue[i].IsPlaying=queue[i].IsCurrent&&playing;}
        QueueCountText.Text=$"{(current==null?0:Math.Max(0,queue.IndexOf(current)+1))} / {queue.Count}";
    }
    private void QueueItemMenu_Click(object sender,RoutedEventArgs e)
    {
        if(sender is not Button button || button.DataContext is not Track t)return;
        QueueList.SelectedItem=t;
        var menu=CreateMediaMenu(button);
        AddMenu(menu,"Play now",()=>PlayTrack(t));
        AddMenu(menu,"Move up",()=>MoveQueue(-1));AddMenu(menu,"Move down",()=>MoveQueue(1));
        AddMenu(menu,"Move to top",()=>MoveQueueTo(t,0),"\uE70E");AddMenu(menu,"Move to bottom",()=>MoveQueueTo(t,queue.Count-1),"\uE70D");
        AddMenu(menu,t.IsFavorite?"Remove favorite":"Add to favorites",()=>{t.IsFavorite=!t.IsFavorite;RefreshView();Save();});
        AddMenu(menu,"Remove from queue",()=>{explicitQueue.Remove(t);queue.Remove(t);SyncQueue();});menu.IsOpen=true;e.Handled=true;
    }
    private static void AddMenu(ContextMenu menu,string label,Action action,string? glyph=null)
    {
        glyph ??= label switch {"Play" or "Play now"=>"\uE768","Add to favorites" or "Remove from favorites" or "Remove favorite"=>"\uEB51","Add to queue"=>"\uE710","New playlist with this media"=>"\uE8F4","Move up"=>"\uE70E","Move down"=>"\uE70D",_=>"\uE74D"};
        var item=new MenuItem{Header=label,Icon=MenuGlyph(glyph)};item.Click+=(_,_)=>action();menu.Items.Add(item);
    }
    private static TextBlock MenuGlyph(string glyph)=>new(){Text=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=14,Foreground=Ink("#76DDE8"),VerticalAlignment=VerticalAlignment.Center};
    private ContextMenu CreateMediaMenu(UIElement? target=null)
    {
        var menu=new ContextMenu{PlacementTarget=target,Style=(Style)FindResource(typeof(ContextMenu))};
        menu.Resources[typeof(MenuItem)]=FindResource(typeof(MenuItem));
        menu.Resources[typeof(Separator)]=FindResource(typeof(Separator));
        if(target is FrameworkElement element)element.ContextMenu=menu;
        return menu;
    }
    private void QueueMenu_Click(object sender,RoutedEventArgs e)
    {
        var menu=CreateMediaMenu((UIElement)sender);
        AddMenu(menu,"Start a personal mix",()=>SmartMix_Click(this,new RoutedEventArgs()),"\uE8B1");
        AddMenu(menu,"Save queue as playlist",()=>{
            if(queue.Count==0)return;var details=PlaylistDialog.Edit(this);if(details==null)return;
            var playlist=new MusicPlaylist{Name=details.Value.Name,Description=details.Value.Description};PlaylistOperations.Add(playlist,queue);playlists.Add(playlist);Save();
        },"\uE74E");
        AddMenu(menu,"Load library into queue",()=>{explicitQueue.Clear();queue=tracks.ToList();SyncQueue();},"\uE8B5");
        AddMenu(menu,"Clear queue",()=>{explicitQueue.Clear();queue.Clear();SyncQueue();},"\uE74D");menu.IsOpen=true;
    }
    private void CurrentTrackMenu_Click(object sender,RoutedEventArgs e)
    {
        var t=current??presentedTrack;if(t==null)return;
        var menu=CreateMediaMenu((UIElement)sender);
        menu.Items.Add(BuildPlaybackRateMenu());
        AddMenu(menu,"Fullscreen",()=>OpenDetachedPlayer(true),"\uE740");
        AddMenu(menu,"Floating player",()=>OpenDetachedPlayer(false),"\uE8A7");
        AddMenu(menu,visualizerEnabled?"Hide live spectrum":"Show live spectrum",()=>Visualizer_Click(this,new()),"\uE9D9");
        AddMenu(menu,"Player settings",()=>SelectView("settings"),"\uE713");
        AddMenu(menu,"Play / pause",()=>PlayPause_Click(this,new RoutedEventArgs()),playing?"\uE769":"\uE768");
        AddMenu(menu,"Find in library",()=>{SelectView(t.IsVideo?"videos":"all");SearchBox.Text=t.Title;},"\uE721");
        foreach(var playlist in playlists) { var target=playlist;AddMenu(menu,$"Add to {target.Name}",()=>{PlaylistOperations.Add(target,new[]{t});Save();},"\uE93C"); }
        AddMenu(menu,"New playlist with this media",()=>{var details=PlaylistDialog.Edit(this);if(details==null)return;var p=new MusicPlaylist{Name=details.Value.Name,Description=details.Value.Description};PlaylistOperations.Add(p,new[]{t});playlists.Add(p);Save();},"\uE710");
        menu.IsOpen=true;
    }
    private MenuItem BuildPlaybackRateMenu()
    {
        var submenu=new MenuItem{Header=$"Playback speed · {PlaybackRates.First(x=>Math.Abs(x.Rate-playbackRate)<.001f).Label}",Icon=MenuGlyph("\uE8D5")};
        AddPlaybackRateChoices(submenu.Items);
        return submenu;
    }
    private void AddPlaybackRateChoices(ItemCollection items)
    {
        foreach(var (rate,label) in PlaybackRates)
        {
            var choice=new MenuItem{Header=label,IsCheckable=true,IsChecked=Math.Abs(rate-playbackRate)<.001f};
            choice.Click+=async (_,_)=>await ApplyPlaybackRateAsync(rate);
            items.Add(choice);
        }
    }
    private void DashboardPlaybackRate_Click(object sender,RoutedEventArgs e)
    {
        var menu=CreateMediaMenu((UIElement)sender);
        menu.Items.Add(new MenuItem{Header="Playback speed",IsEnabled=false,Icon=MenuGlyph("\uE8D5")});
        AddPlaybackRateChoices(menu.Items);
        menu.IsOpen=true;
    }
    private async Task<bool> ApplyPlaybackRateAsync(float rate)
    {
        if(!PlaybackRates.Any(x=>Math.Abs(x.Rate-rate)<.001f))return false;
        playbackRate=rate;
        DashboardSpeedLabel.Text=PlaybackRates.First(x=>Math.Abs(x.Rate-rate)<.001f).Label;
        DashboardSpeedButton.ToolTip=$"Playback speed · {PlaybackRates.First(x=>Math.Abs(x.Rate-rate)<.001f).Label}";
        soundSpectrum.SetPlaybackRate(rate);
        var accepted=await Task.WhenAll(player.SetPlaybackRateAsync(rate),VideoSurface.SetPlaybackRateAsync(rate));
        if(accepted.Any(ok=>!ok))
        {
            MessageBox.Show(this,"This media could not apply the selected playback speed.","Playback speed",MessageBoxButton.OK,MessageBoxImage.Information);
            return false;
        }
        return true;
    }
    private void SaveCurrentMenu_Click(object sender,RoutedEventArgs e)
    {
        var t=current;if(t==null)return;
        var menu=CreateMediaMenu((UIElement)sender);
        AddMenu(menu,t.IsFavorite?"Remove from favorites":"Add to favorites",()=>{t.IsFavorite=!t.IsFavorite;Save();UpdateFavoriteIcons();RefreshView();});
        var destinations=new MenuItem{Header="Add to playlist"};
        foreach(var playlist in playlists){var target=playlist;var item=new MenuItem{Header=target.Name};item.Click+=(_,_)=>{PlaylistOperations.Add(target,new[]{t});Save();};destinations.Items.Add(item);}
        var create=new MenuItem{Header="New playlist…"};create.Click+=(_,_)=>{var details=PlaylistDialog.Edit(this);if(details==null)return;var p=new MusicPlaylist{Name=details.Value.Name,Description=details.Value.Description};PlaylistOperations.Add(p,new[]{t});playlists.Add(p);Save();};destinations.Items.Add(create);menu.Items.Add(destinations);menu.IsOpen=true;
    }
    private void Mute_Click(object sender,RoutedEventArgs e)
    {
        if(VolumeSlider.Value>0){previousVolume=VolumeSlider.Value;VolumeSlider.Value=0;}else VolumeSlider.Value=Math.Max(.05,previousVolume);
    }
    private void PlayerFocus_Click(object sender,RoutedEventArgs e)
    {
        ToggleMiniPlayer();
    }
    private void Visualizer_Click(object sender,RoutedEventArgs e)
    {
        SetSpectrumEnabled(!visualizerEnabled);preferences.Animations=visualizerEnabled;Save();
    }
    private void TickPresentation(double position)
    {
        
        var spectrum=soundSpectrum.Snapshot();bool active=playing&&visualizerEnabled;
        foreach(var canvas in new[]{WaveCanvas}.Concat(detachedSpectra))PaintSpectrum(canvas,spectrum,active,VolumeSlider.Value);
        foreach(var indicator in tableSpectrumIndicators){bool selected=ReferenceEquals(indicator.Tag,current)&&playing&&visualizerEnabled;indicator.Visibility=selected?Visibility.Visible:Visibility.Hidden;PaintSpectrum(indicator,spectrum,selected);}
    }
    private void BuildFormatTiles()
    {
        foreach(var format in new[]{"MP4","MKV","AVI","MP3","FLAC","WAV","OGG"})
        {
            bool enabled=format is "MP4" or "MP3" or "WAV";
            var content=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center};
            if(format is "WAV" or "FLAC" or "OGG")content.Children.Add(WaveIcon());
            else content.Children.Add(new TextBlock{Text=format is "MP4" or "MKV" or "AVI"?"\uE714":"\uE8D6",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=17,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,8)});
            content.Children.Add(new TextBlock{Text=format,FontSize=8,HorizontalAlignment=HorizontalAlignment.Center});
            var b=new Button{Content=content,Padding=new Thickness(3,7,3,6),Margin=new Thickness(2,0,2,0),Background=Ink("#101C28"),BorderBrush=Ink("#203649"),BorderThickness=new Thickness(1),Opacity=enabled?1:.44,ToolTip=enabled?$"{format}: enabled (Windows codec support applies)":$"{format}: not enabled; see format details"};
            b.Click+=(_,_)=>SelectView("formats");FormatTiles.Children.Add(b);
        }
    }
    private static Canvas WaveIcon()
    {
        var canvas=new Canvas{Width=20,Height=18,Margin=new Thickness(0,0,0,7),HorizontalAlignment=HorizontalAlignment.Center};
        int[] heights={6,12,18,10,5};
        for(int i=0;i<5;i++){var bar=new Rectangle{Width=2,Height=heights[i],RadiusX=1,RadiusY=1,Fill=Ink("#C5D7EB")};Canvas.SetLeft(bar,i*4);Canvas.SetTop(bar,(18-heights[i])/2.0);canvas.Children.Add(bar);}return canvas;
    }
    private async void ScheduleDurationProbe()
    {
        int version=++durationProbeVersion;
        foreach(var track in queue.Where(t=>t.DurationSeconds<=0).Take(50).ToArray()){
            if(windowClosing||version!=durationProbeVersion)return;
            double duration=await Task.Run(()=>{
                try {using var file=TagLib.File.Create(track.Path);return file.Properties.Duration.TotalSeconds;}
                catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or TagLib.CorruptFileException or TagLib.UnsupportedFormatException){return 0d;}
            });
            if(windowClosing||version!=durationProbeVersion)return;
            if(duration>0)track.DurationSeconds=duration;
        }
    }
}



