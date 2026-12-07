using System.IO;
using System.Windows.Media;
using VoidAudio.Models;
using VoidAudio.Services;
namespace VoidAudio;
public partial class MainWindow
{
    private static Uri AssetUri(string relative){
        string location=typeof(MainWindow).Assembly.Location;
        string root=string.IsNullOrEmpty(location)?AppContext.BaseDirectory:Path.GetDirectoryName(location)!;
        return new Uri(Path.Combine(root,"Assets",relative));
    }
    private System.Windows.UIElement PagedContent(System.Windows.UIElement content,int count,int pageSize,string key,int page){
        if(count<=pageSize)return content;
        var panel=new System.Windows.Controls.StackPanel();panel.Children.Add(content);
        var navigation=new System.Windows.Controls.StackPanel{Orientation=System.Windows.Controls.Orientation.Horizontal,HorizontalAlignment=System.Windows.HorizontalAlignment.Center,Margin=new System.Windows.Thickness(0,8,0,12)};
        var previous=Act("← Previous",()=>{tablePages[key]=page-1;BuildRichPage();});previous.IsEnabled=page>0;navigation.Children.Add(previous);
        navigation.Children.Add(Label($"{page*pageSize+1}–{Math.Min(count,(page+1)*pageSize)} of {count}",11));
        var next=Act("Next →",()=>{tablePages[key]=page+1;BuildRichPage();});next.IsEnabled=(page+1)*pageSize<count;navigation.Children.Add(next);panel.Children.Add(navigation);return panel;
    }
    private bool metadataRefreshing;
    private async Task RefreshMetadataAsync(){
        if(metadataRefreshing||windowClosing)return;metadataRefreshing=true;
        try{
            bool changed = false;
            Track[] pending;
            while (!windowClosing && (pending = tracks.Where(t => !t.MetadataLoaded).ToArray()).Length > 0)
            {
                foreach (var batch in pending.Chunk(32))
                {
                    if (windowClosing) return;
                    var copies = await Task.Run(() => batch.Select(target =>
                    {
                        var copy = new Track { Path = target.Path };
                        MediaTags.Read(copy);
                        return copy;
                    }).ToArray());
                    if (windowClosing) return;
                    for (int index = 0; index < batch.Length; index++)
                    {
                        var target = batch[index];
                        var read = copies[index];
                        target.TaggedTitle = read.TaggedTitle;
                        target.Artist = read.Artist;
                        target.Album = read.Album;
                        target.Genre = read.Genre;
                        if (read.DurationSeconds > 0) target.DurationSeconds = read.DurationSeconds;
                        if (read.SampleRateHz > 0) target.SampleRateHz = read.SampleRateHz;
                        if (read.Channels > 0) target.Channels = read.Channels;
                        if (read.BitDepth > 0) target.BitDepth = read.BitDepth;
                        target.MetadataLoaded = true;
                    }
                    changed = true;
                }
            }
            if (changed && !windowClosing) { Save(); if (IsVisible) RefreshView(); }
        }finally{metadataRefreshing=false;}
    }
    private static readonly SemaphoreSlim tableArtworkWorker = new(2);

    private static System.Windows.Controls.Image CreateTableArtwork(Track track)
    {
        var image = new System.Windows.Controls.Image { Stretch = Stretch.Uniform };
        image.Loaded += LoadArtwork;
        return image;

        async void LoadArtwork(object sender, System.Windows.RoutedEventArgs args)
        {
            image.Loaded -= LoadArtwork;
            await tableArtworkWorker.WaitAsync();
            try
            {
                if (image.IsLoaded)
                    image.Source = await Task.Run(() => CachedTrackArt(track));
            }
            finally
            {
                tableArtworkWorker.Release();
            }
        }
    }

    private static readonly Dictionary<string,(string stamp,ImageSource? image)> trackArtworkCache=new(StringComparer.OrdinalIgnoreCase);
    private static string ArtworkStamp(string path){try{var f=new FileInfo(path);return f.Exists?$"{f.Length}:{f.LastWriteTimeUtc.Ticks}":"-";}catch(IOException){return "-";}catch(UnauthorizedAccessException){return "-";}}
    private static ImageSource? CachedTrackArt(Track track){
        string stamp=ArtworkStamp(track.Path)+"|"+ArtworkStamp(Path.ChangeExtension(track.Path,".jpg"))+"|"+ArtworkStamp(Path.ChangeExtension(track.Path,".png"));
        if(track.IsVideo)stamp+="|"+ArtworkStamp(VideoThumbnails.CachePath(track.Path));
        lock (trackArtworkCache)
            if (trackArtworkCache.TryGetValue(track.Path, out var entry) && entry.stamp == stamp)
                return entry.image;

        var image = ReadTrackArt(track);
        lock (trackArtworkCache)
        {
            if (trackArtworkCache.Count >= 512)
                trackArtworkCache.Remove(trackArtworkCache.Keys.First());
            trackArtworkCache[track.Path] = (stamp, image);
        }
        return image;
    }
    private void RefreshAnimationTimer(){
        bool animate=visualizerEnabled&&playing&&IsVisible&&WindowState!=System.Windows.WindowState.Minimized;
        if(animate)spectrumTimer.Start();else {spectrumTimer.Stop();if(WaveCanvas!=null)TickPresentation(0);}
        if(IsVisible&&preferences.ArtworkIntervalSeconds>0)dashboardArtworkTimer.Start();else dashboardArtworkTimer.Stop();
    }
}
