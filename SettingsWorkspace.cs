using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using VoidAudio.Services;
namespace VoidAudio;
public partial class MainWindow
{
    private AppPreferences preferences=new();
    private AppPreferences? settingsDraft;
    private bool draftRecommendations;
    private string settingsSection="General";
    private Popup? nowPlayingNotice;
    private static AppPreferences CopyPreferences(AppPreferences p)=>JsonSerializer.Deserialize<AppPreferences>(JsonSerializer.Serialize(p))!;
    private void InitializePagePreferences(LibraryState state)
    {
        preferences=state.Preferences??new();preferences.SeekSeconds=Math.Clamp(preferences.SeekSeconds,1,60);
        Loaded+=async(_,_)=>await RefreshMetadataAsync();
        SetSpectrumEnabled(preferences.Animations);ConfigureArtworkRotation();
        if(!preferences.RememberVolume)VolumeSlider.Value=.65;
        Loaded+=(_,_)=>{
            ApplyNavigationState(preferences.ShowNavigation);
            if(new[]{"dashboard","all","videos","playlists"}.Contains(preferences.DefaultPage))SelectView(preferences.DefaultPage);
            if(preferences.StartMinimized)WindowState=WindowState.Minimized;
        };
        Closing+=(_,_)=>{if(nowPlayingNotice!=null)nowPlayingNotice.IsOpen=false;};
    }
    private void BuildSettingsWorkspace()
    {
        if(settingsDraft==null){settingsDraft=CopyPreferences(preferences);draftRecommendations=recommendationsEnabled;}
        var hero=(Border)BuildLibraryArtwork("settings","Settings","Customize your VOID Media experience");
        var heroCopy=((Grid)hero.Child).Children.OfType<StackPanel>().First();
        var actions=new WrapPanel{Margin=new Thickness(0,18,0,0)};
        actions.Children.Add(HeroAction("\uE74E","Apply Changes",ApplySettingsDraft,true,36));
        actions.Children.Add(HeroAction("\uE711","Cancel",()=>{settingsDraft=null;BuildRichPage();},false,36));
        actions.Children.Add(HeroAction("\uE777","Reset to Default",()=>{settingsDraft=new();draftRecommendations=true;BuildRichPage();},false,36));
        heroCopy.Children.Add(actions);InfoPanel.Children.Add(hero);
        var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(184)});grid.ColumnDefinitions.Add(new ColumnDefinition());
        var navigation=new StackPanel();foreach(var (name,icon,description) in new[]{("General","⚙","App behavior and startup"),("Playback","▷","Audio & video playback"),("Appearance","▣","Theme and interface"),("Library","▤","Media sources and scanning"),("Hotkeys","⌨","Keyboard shortcuts"),("Privacy","◇","Local recommendation data"),("Advanced","☷","Backup and diagnostics")}){
            var text=new StackPanel();text.Children.Add(Label(icon+"   "+name,14,name==settingsSection?"#28E4F3":"#DCEBFA"));var sub=Label(description,10,"#7FABC9");sub.Margin=new Thickness(26,6,0,0);text.Children.Add(sub);
            var b=Act("",()=>{settingsSection=name;BuildRichPage();});b.Content=text;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Padding=new Thickness(12,16,8,16);b.Background=name==settingsSection?Ink("#123040"):Brushes.Transparent;b.BorderThickness=new Thickness(name==settingsSection?3:0,0,0,0);b.BorderBrush=Ink("#25DAE9");navigation.Children.Add(b);
        }
        var navBox=Box(navigation,new Thickness(0,0,10,0));navBox.Padding=new Thickness(5);navBox.MinHeight=640;grid.Children.Add(navBox);
        var body=new StackPanel();Grid.SetColumn(body,1);grid.Children.Add(body);InfoPanel.Children.Add(grid);
        body.Children.Add(SectionTitle(settingsSection));
        void Card(string title,params UIElement[] rows){var s=new StackPanel();var header=(FrameworkElement)SectionTitle(title);header.Margin=new Thickness(0,0,0,12);s.Children.Add(header);foreach(var row in rows)s.Children.Add(row);body.Children.Add(Box(s));}
        UIElement Toggle(string title,string description,bool value,Action<bool> changed){var toggle=new CheckBox{IsChecked=value,Style=(Style)FindResource("SettingSwitch")};toggle.Checked+=(_,_)=>changed(true);toggle.Unchecked+=(_,_)=>changed(false);return SettingRow(title,description,toggle);}
        if(settingsSection=="General"){
            Card("Startup & Behavior",
                Toggle("Start minimized","Keep the app in the taskbar when it opens",settingsDraft.StartMinimized,v=>settingsDraft.StartMinimized=v),
                Toggle("Expand navigation on startup","Open the left menu when VOID starts",settingsDraft.ShowNavigation,v=>settingsDraft.ShowNavigation=v),
                SettingRow("Default view on startup","Choose which page opens first",Choices(new[]{"Dashboard","Music","Videos","Playlists"},settingsDraft.DefaultPage switch {"all"=>"Music","videos"=>"Videos","playlists"=>"Playlists",_=>"Dashboard"},v=>settingsDraft.DefaultPage=v=="Music"?"all":v.ToLowerInvariant(),118)));
            Card("Notifications",Toggle("Now playing notifications","Show an in-app notice when the media changes",settingsDraft.ShowNowPlayingNotice,v=>settingsDraft.ShowNowPlayingNotice=v));
            Card("Application",SettingRow("Local media player","Playback and your library work on this computer",Label("VOID Media",11,"#28DCE9")),SettingRow("Updates","Install a newer build to update this application",Label("Manual",11,"#8EAFC9")));
        }else if(settingsSection=="Playback"){
            var volume=new Slider{Minimum=0,Maximum=1,Width=115,Style=(Style)FindResource(typeof(Slider))};volume.SetBinding(Slider.ValueProperty,new System.Windows.Data.Binding("Value"){Source=VolumeSlider,Mode=System.Windows.Data.BindingMode.TwoWay});AttachSliderFeedback(volume,true);
            Card("Audio",SettingRow("Master volume","Applies to every audio and video file",volume),Toggle("Remember volume","Restore the same volume on the next launch",settingsDraft.RememberVolume,v=>settingsDraft.RememberVolume=v));
            Card("Video",SettingRow("Aspect ratio","Keep the entire picture without stretching",Label("Original",12,"#28DCE9")),SettingRow("Fullscreen","F11 or double-click the video; Escape exits",Label("Video only",12,"#28DCE9")));
            Card("Queue",SettingRow("Shuffle","Choose media in random order",Act(shuffle?"On":"Off",()=>{Shuffle_Click(this,new());BuildRichPage();})),SettingRow("Repeat","Cycle between off, queue and one item",Act(repeatMode==0?"Off":repeatMode==1?"Queue":"One",()=>{Repeat_Click(this,new());BuildRichPage();})));
        }else if(settingsSection=="Appearance"){
            Card("Interface",Toggle("Playback animation","Animate the decorative spectrum while playing",settingsDraft.Animations,v=>settingsDraft.Animations=v),Toggle("Expand navigation on startup","The menu can always be opened with ☰",settingsDraft.ShowNavigation,v=>settingsDraft.ShowNavigation=v),SettingRow("Theme","Deep black surfaces with cyan and violet accents",Label("VOID Dark",12,"#29DDEB")),SettingRow("Scrollbars","Mouse wheel and touchpad scrolling stay available",Label("Hidden",12,"#8FAFC8")));
            BuildArtworkSettings(body);
        }else if(settingsSection=="Library"){
            Card("Automatic discovery",SettingRow("Scan for media","Search all drives, one drive or a folder, including subfolders",IconAct("Scan media…","\uE721",OpenLibraryScan,true)));
            Card("Your collection",SettingRow("Music",$"{tracks.Count(t=>!t.IsVideo)} imported tracks",Act("Import files",()=>AddFiles_Click(this,new()))),SettingRow("Videos",$"{tracks.Count(t=>t.IsVideo)} imported videos",Act("Import folder",()=>AddFolder_Click(this,new()))));
            var folders=new StackPanel();foreach(var folder in tracks.Select(t=>t.Folder).Distinct())folders.Children.Add(Label(folder,11,"#89ACC7"));Card("Media folders",folders,Label("Original files remain in their existing locations. Importing a folder adds its supported files.",11,"#7197B3"));
        }else if(settingsSection=="Hotkeys"){
            Card("Playback shortcuts",SettingRow("Play / pause","When focus is outside text fields",Label("Space",12,"#2FE3EB")),SettingRow("Skip backward / forward","Each press moves exactly five seconds",Label("← / → · 5 sec",12,"#2FE3EB")),SettingRow("Volume down / up","Each press changes volume by five percent",Label("↓ / ↑ · 5%",12,"#2FE3EB")),SettingRow("Fullscreen / exit","Only the active video is expanded",Label("F11 / Esc",12,"#2FE3EB")),SettingRow("Video fullscreen","Double-click the picture",Label("Double-click",12,"#2FE3EB")));
        }else if(settingsSection=="Privacy"){
            Card("Personalization",Toggle("Personal recommendations","Use local play time, favorites and skips to order suggestions",draftRecommendations,v=>draftRecommendations=v),SettingRow("Data location","Your library and listening history stay on this computer",Label("Local only",12,"#25DDEB")));
            Card("Storage",Label("No account, online catalog or telemetry service is connected. Disabling personalization shows recently added media instead of ranked suggestions.",12,"#92B1C9"));
        }else {
            Card("Backup",SettingRow("Export library backup","Includes playlists, settings and local file references",Act("Export…",ExportLibraryBackup)));
            Card("Playback support",Label("MP3 · FLAC · OGG · AAC · WAV · MP4 · MKV · AVI · WebM",13,"#2DDAE9"),Label("The bundled LibVLC engine decodes common audio and video formats. Damaged or protected media may not play. Backups contain file references.",12,"#8BAFC8"));
        }
    }
    private UIElement SettingRow(string title,string description,UIElement action)
    {
        var row=new Grid{Margin=new Thickness(0,8,0,10)};row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        var text=new StackPanel{Margin=new Thickness(0,0,12,0)};text.Children.Add(Label(title,12));var detail=Label(description,10,"#7199B8");detail.Margin=new Thickness(0,5,0,0);text.Children.Add(detail);row.Children.Add(text);Grid.SetColumn(action,1);row.Children.Add(action);return row;
    }
    private void ApplySettingsDraft()
    {
        if(settingsDraft==null)return;PrepareArtworkDraft();preferences=CopyPreferences(settingsDraft);recommendationsEnabled=draftRecommendations;SetSpectrumEnabled(preferences.Animations);ConfigureArtworkRotation();
        ApplyNavigationState(preferences.ShowNavigation);
        Save();RefreshRecommendations();UpdateLayout();HighlightNavigation(this);BuildRichPage();
    }
    private void ExportLibraryBackup()
    {
        var d=new Microsoft.Win32.SaveFileDialog{Filter="VOID library backup|*.json",FileName="VOID-library-backup.json"};if(d.ShowDialog(this)!=true)return;
        try{Save();File.WriteAllText(d.FileName,JsonSerializer.Serialize(LibraryStore.Load(),new JsonSerializerOptions{WriteIndented=true}));}catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){MessageBox.Show(this,ex.Message,"Backup could not be saved");}
    }
    private void ShowTrackNotice(string title)
    {
        if(!preferences.ShowNowPlayingNotice)return;if(nowPlayingNotice!=null)nowPlayingNotice.IsOpen=false;
        var text=new StackPanel();text.Children.Add(Label("NOW PLAYING",9,"#27DDEB"));text.Children.Add(Label(title,13));nowPlayingNotice=new Popup{PlacementTarget=this,Placement=PlacementMode.Relative,HorizontalOffset=Math.Max(0,ActualWidth-330),VerticalOffset=80,StaysOpen=true,AllowsTransparency=true,Child=Box(text)};nowPlayingNotice.IsOpen=true;
        var popup=nowPlayingNotice;var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};timer.Tick+=(_,_)=>{popup.IsOpen=false;timer.Stop();};timer.Start();
    }
}


