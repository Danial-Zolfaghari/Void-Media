using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using VoidAudio.Models;
using VoidAudio.Services;
namespace VoidAudio;
public partial class MainWindow
{
    private bool libraryScanRunning;
    private void OpenLibraryScan()
    {
        if(libraryScanRunning)return;
        var dialog=new Window{Owner=this,Title="Scan for media",Width=560,Height=480,ResizeMode=ResizeMode.NoResize,WindowStyle=WindowStyle.None,AllowsTransparency=true,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=System.Windows.Media.Brushes.Transparent,Foreground=Ink("#DFEBF7")};
        dialog.Resources.MergedDictionaries.Add(Resources);
        dialog.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("pack://application:,,,/VOID.Audio;component/ScanDialogTheme.xaml")});
        var frame=new Border{Background=(System.Windows.Media.Brush)FindResource("GlassSurfaceBrush"),BorderBrush=(System.Windows.Media.Brush)FindResource("GlassBorderBrush"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(16)};dialog.Content=frame;
        var layout=new DockPanel();frame.Child=layout;
        var header=new DockPanel{Margin=new Thickness(18,10,10,0)};DockPanel.SetDock(header,Dock.Top);layout.Children.Add(header);
        var close=Act("×",()=>dialog.Close());close.Width=32;close.Height=32;close.Padding=new Thickness(0);DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);header.Children.Add(Label("Scan for media",12,"#9CBCD1"));header.MouseLeftButtonDown+=(_,e)=>{if(e.ChangedButton==System.Windows.Input.MouseButton.Left)dialog.DragMove();};
        var body=new StackPanel{Margin=new Thickness(24,16,24,24)};layout.Children.Add(body);
        body.Children.Add(Label("Find music and videos",22));body.Children.Add(Label("Includes subfolders. Existing library files are skipped.",12,"#8FAFC8"));
        var scope=new ComboBox{ItemsSource=new[]{"All drives","One drive","One folder"},SelectedIndex=0,Margin=new Thickness(0,18,0,10),Padding=new Thickness(8)};body.Children.Add(scope);
        var drives=DriveInfo.GetDrives().Where(d=>d.IsReady).Select(d=>d.RootDirectory.FullName).ToArray();
        var drive=new ComboBox{ItemsSource=drives,SelectedIndex=drives.Length>0?0:-1,Padding=new Thickness(8),Visibility=Visibility.Collapsed};body.Children.Add(drive);
        var target=Label("",12,"#6FD5E1");string folder="";var choose=IconAct("Choose folder…","\uE8B7",()=>{var picker=new OpenFolderDialog{Title="Choose scan target"};if(picker.ShowDialog(dialog)==true){folder=picker.FolderName;UpdateTarget();}});choose.Visibility=Visibility.Collapsed;body.Children.Add(choose);
        target.Margin=new Thickness(0,12,0,12);body.Children.Add(target);
        string[] Roots()=>scope.SelectedIndex==0?drives:scope.SelectedIndex==1&&drive.SelectedItem is string selected?new[]{selected}:string.IsNullOrEmpty(folder)?Array.Empty<string>():new[]{folder};
        void UpdateTarget(){target.Text="Target: "+(Roots().Length==0?"Choose a folder":string.Join("  ·  ",Roots()));}
        scope.SelectionChanged+=(_,_)=>{drive.Visibility=scope.SelectedIndex==1?Visibility.Visible:Visibility.Collapsed;choose.Visibility=scope.SelectedIndex==2?Visibility.Visible:Visibility.Collapsed;UpdateTarget();};drive.SelectionChanged+=(_,_)=>UpdateTarget();UpdateTarget();
        var types=new StackPanel{Orientation=Orientation.Horizontal};var music=new CheckBox{Content="Music",IsChecked=true,Margin=new Thickness(0,6,24,12)};var video=new CheckBox{Content="Videos",IsChecked=true,Margin=new Thickness(0,6,0,12)};types.Children.Add(music);types.Children.Add(video);body.Children.Add(types);
        var progress=new ProgressBar{Height=5,Margin=new Thickness(0,10,0,12)};body.Children.Add(progress);var status=Label("Ready to scan",12,"#9CB8D0");body.Children.Add(status);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,20,0,0)};body.Children.Add(buttons);var start=IconAct("Scan and add","\uE721",()=>{},true);buttons.Children.Add(start);var cancel=Act("Close",()=>{});buttons.Children.Add(cancel);CancellationTokenSource? cancellation=null;
        cancel.Click+=(_,_)=>{if(libraryScanRunning)cancellation?.Cancel();else dialog.Close();};dialog.Closing+=(_,e)=>{if(cancellation!=null&&libraryScanRunning){cancellation.Cancel();e.Cancel=true;}};
        start.Click+=async (_,_)=>{
            var roots=Roots();bool audio=music.IsChecked==true,visual=video.IsChecked==true;if(roots.Length==0||(!audio&&!visual)){status.Text="Choose a target and at least one media type.";return;}
            libraryScanRunning=true;cancellation=new();var token=cancellation.Token;start.IsEnabled=scope.IsEnabled=drive.IsEnabled=choose.IsEnabled=music.IsEnabled=video.IsEnabled=false;cancel.Content="Cancel scan";progress.IsIndeterminate=true;
            var known=tracks.Select(t=>t.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);int found=0,added=0;
            try{await Task.Run(async ()=>{
                var batch=new List<Track>();
                async Task Flush(){var ready=batch.ToArray();batch.Clear();await Dispatcher.InvokeAsync(()=>{var live=tracks.Select(t=>t.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);foreach(var item in ready)if(live.Add(item.Path)){tracks.Add(item);added++;}status.Text=$"Found {found} media files · Added {added}";});}
                foreach(var path in MediaScanner.Find(roots,audio,visual,token)){found++;if(known.Add(path)){var item=new Track{Path=path};MediaTags.Read(item);batch.Add(item);}if(batch.Count>=50||found%100==0)await Flush();}
                await Flush();
            },token);status.Text=$"Completed · Found {found} · Added {added} · Skipped {found-added} existing files";}
            catch(OperationCanceledException){status.Text=$"Scan cancelled · {added} files added";}
            catch(Exception ex){status.Text="Scan stopped: "+ex.Message;}
            finally{libraryScanRunning=false;cancellation.Dispose();cancellation=null;progress.IsIndeterminate=false;start.IsEnabled=scope.IsEnabled=drive.IsEnabled=choose.IsEnabled=music.IsEnabled=video.IsEnabled=true;cancel.Content="Close";RefreshView();Save();_ = RefreshVideoArtworkAsync();}
        };
        dialog.ShowDialog();
    }
}
