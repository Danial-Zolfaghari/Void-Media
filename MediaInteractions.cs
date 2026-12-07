using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using VoidAudio.Models;
using VoidAudio.Services;
namespace VoidAudio;
public partial class MainWindow
{
    private Point queueDragStart;
    private Track? queueDragTrack;
    private readonly DispatcherTimer spectrumTimer=new(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(16.67)};
    private void InitializeSmoothSpectrum(){
        spectrumTimer.Tick+=(_,_)=>{if(visualizerEnabled&&IsVisible&&WindowState!=WindowState.Minimized)TickPresentation(0);};
        IsVisibleChanged+=(_,_)=>RefreshAnimationTimer();StateChanged+=(_,_)=>RefreshAnimationTimer();RefreshAnimationTimer();Closed+=(_,_)=>spectrumTimer.Stop();
    }
    private void SetSpectrumEnabled(bool enabled){
        bool changed=visualizerEnabled!=enabled;visualizerEnabled=enabled;
        WaveCanvas.Visibility=enabled?Visibility.Visible:Visibility.Hidden;
        if(changed&&current!=null){if(enabled){soundSpectrum.Open(current.Path);soundSpectrum.Synchronize((IsVideo?VideoSurface.Position:player.Position).TotalSeconds,playing);}else soundSpectrum.Synchronize(0,false);}
        RefreshAnimationTimer();TickPresentation(0);
    }
    private void MoveQueueTo(Track track,int destination){
        int source=queue.IndexOf(track);if(source<0)return;
        destination=Math.Clamp(destination,0,queue.Count-1);queue.RemoveAt(source);queue.Insert(destination,track);
        SyncQueue();QueueList.SelectedItem=track;QueueList.ScrollIntoView(track);
    }
    private void QueueHandle_Down(object sender,MouseButtonEventArgs e){
        queueDragTrack=(sender as FrameworkElement)?.DataContext as Track;queueDragStart=e.GetPosition(QueueList);
    }
    private void QueueHandle_Move(object sender,MouseEventArgs e){
        if(e.LeftButton!=MouseButtonState.Pressed){queueDragTrack=null;return;}
        if(queueDragTrack==null)return;var point=e.GetPosition(QueueList);
        if(Math.Abs(point.X-queueDragStart.X)<SystemParameters.MinimumHorizontalDragDistance&&Math.Abs(point.Y-queueDragStart.Y)<SystemParameters.MinimumVerticalDragDistance)return;
        var track=queueDragTrack;queueDragTrack=null;QueueList.SelectedItem=track;
        DragDrop.DoDragDrop((DependencyObject)sender,new DataObject("VOID.QueueTrack",track),DragDropEffects.Move);e.Handled=true;
    }
    private static bool Within(DependencyObject? node,DependencyObject ancestor){
        while(node!=null){if(ReferenceEquals(node,ancestor))return true;node=node is Visual or System.Windows.Media.Media3D.Visual3D?VisualTreeHelper.GetParent(node):LogicalTreeHelper.GetParent(node);}return false;
    }
    private void Window_DragOver(object sender,DragEventArgs e){
        if(e.Data.GetDataPresent(DataFormats.FileDrop)){e.Effects=DragDropEffects.Copy;e.Handled=true;return;}
        if(!e.Data.GetDataPresent("VOID.QueueTrack"))return;
        e.Effects=Within(e.OriginalSource as DependencyObject,QueueList)?DragDropEffects.Move:DragDropEffects.None;e.Handled=true;
        if(e.Effects==DragDropEffects.None)return;
        var point=e.GetPosition(QueueList);var scroll=FindQueueScroll(QueueList);
        if(point.Y<24)scroll?.LineUp();else if(point.Y>QueueList.ActualHeight-24)scroll?.LineDown();
    }
    private static ScrollViewer? FindQueueScroll(DependencyObject node){
        if(node is ScrollViewer scroll)return scroll;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++){var result=FindQueueScroll(VisualTreeHelper.GetChild(node,i));if(result!=null)return result;}return null;
    }
    private void ImportDroppedFiles(string[] paths,DependencyObject? source){
        bool intoQueue=Within(source,QueuePanelCard)||view=="player";
        var playlist=view=="playlist"?selectedPlaylist:null;
        var files=paths.SelectMany(p=>Directory.Exists(p)?EnumerateFolder(p):new[]{p}).Where(p=>File.Exists(p)&&Extensions.Contains(Path.GetExtension(p))).Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        AddPaths(files);var lookup=tracks.ToDictionary(t=>t.Path,StringComparer.OrdinalIgnoreCase);var added=files.Where(lookup.ContainsKey).Select(p=>lookup[p]).ToArray();
        if(intoQueue){foreach(var track in added){explicitQueue.Add(track);if(!queue.Contains(track))queue.Add(track);}SyncQueue();}
        else if(playlist!=null){PlaylistOperations.Add(playlist,added);RefreshView();Save();}
    }
}
