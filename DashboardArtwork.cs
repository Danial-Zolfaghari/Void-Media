using System.Windows;
using System.Windows.Media;
using System.Windows.Data;
using System.ComponentModel;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace VoidAudio;
public partial class MainWindow
{
    private const int ArtworkCount=30;
    private static readonly string[] ArtworkSections={"dashboard","music","videos","recent","watchlater","favorites","playlists","settings","foryou"};
    private readonly Dictionary<string,ArtworkRotation> sectionArtwork=new();
    private readonly DispatcherTimer dashboardArtworkTimer=new(){Interval=TimeSpan.FromMinutes(1)};
    private readonly int[] artworkSequence=Enumerable.Range(1,ArtworkCount).ToArray();
    private int artworkPhase;
    private void InitializeDashboardArtwork()
    {
        for(int i=artworkSequence.Length-1;i>0;i--){int j=rng.Next(i+1);(artworkSequence[i],artworkSequence[j])=(artworkSequence[j],artworkSequence[i]);}
        foreach(string section in ArtworkSections)sectionArtwork[section]=new ArtworkRotation();
        UpdateAllArtwork();BindArtwork(HeroBackdrop,System.Windows.Controls.Image.SourceProperty,"dashboard");
        dashboardArtworkTimer.Tick+=(_,_)=>AdvanceDashboardArtwork();
        Loaded+=(_,_)=>ConfigureArtworkRotation();Closed+=(_,_)=>dashboardArtworkTimer.Stop();
    }
    private void AdvanceDashboardArtwork(){artworkPhase=(artworkPhase+1)%Math.Max(ArtworkCount,ArtworkCount+preferences.CustomArtwork.Count);UpdateAllArtwork();}
    private void UpdateAllArtwork(){
        var choices=artworkSequence.Select(i=>"builtin:"+i).Concat(preferences.CustomArtwork).ToArray();
        for(int i=0;i<ArtworkSections.Length;i++){
            string section=ArtworkSections[i];
            string chosen=preferences.SectionImages.GetValueOrDefault(section,"");
            if(string.IsNullOrEmpty(chosen))chosen=choices[(artworkPhase+i)%choices.Length];
            sectionArtwork[section].SetChoice(chosen,i);
        }
    }
    private static ImageSource DecodeArtwork(int index){var image=new BitmapImage();image.BeginInit();image.UriSource=AssetUri($"Dashboard/scene-{index:00}.png");image.DecodePixelWidth=1600;image.CacheOption=BitmapCacheOption.OnLoad;image.EndInit();image.Freeze();return image;}
    private static readonly Dictionary<int,ImageSource> artworkCache=new();
    private static ImageSource LoadArtwork(int index){
        if(artworkCache.TryGetValue(index,out var cached))return cached;
        var image=DecodeArtwork(index);if(artworkCache.Count>=12)artworkCache.Remove(artworkCache.Keys.First());artworkCache[index]=image;return image;
    }
    private ArtworkRotation SectionArtwork(string key)=>sectionArtwork[key.StartsWith("playlist:",StringComparison.Ordinal)?"playlists":key];
    private void BindArtwork(DependencyObject target,DependencyProperty property,string key)=>BindingOperations.SetBinding(target,property,new Binding(nameof(ArtworkRotation.Source)){Source=SectionArtwork(key)});
    private sealed class ArtworkRotation:INotifyPropertyChanged
    {
        private string choice="builtin:1";private int fallback;private ImageSource? source;
        public ImageSource Source=>source??=LoadChosenArtwork(choice,fallback);
        public event PropertyChangedEventHandler? PropertyChanged;
        public void SetChoice(string value,int index){if(value==choice&&source!=null)return;choice=value;fallback=index;source=null;PropertyChanged?.Invoke(this,new(nameof(Source)));}
    }
    private FrameworkElement BuildLibraryArtwork(string section,string title,string description)
    {
        var image=new System.Windows.Controls.Image{Stretch=Stretch.UniformToFill};BindArtwork(image,System.Windows.Controls.Image.SourceProperty,section);
        var grid=new System.Windows.Controls.Grid{Height=210};grid.Children.Add(image);
        grid.Children.Add(new System.Windows.Controls.Border{Background=new LinearGradientBrush(Color.FromArgb(230,3,10,15),Color.FromArgb(20,3,10,15),0)});
        var copy=new System.Windows.Controls.StackPanel{Margin=new Thickness(22),VerticalAlignment=VerticalAlignment.Center};
        var heading=Label(title,30,"#F5F7FE");heading.FontWeight=FontWeights.Bold;copy.Children.Add(heading);
        var detail=Label(description,13,"#B8D4E8");detail.Margin=new Thickness(0,12,0,0);copy.Children.Add(detail);grid.Children.Add(copy);
        var frame=Box(grid);frame.Tag="RotatingSectionHero";frame.Padding=new Thickness(0);frame.CornerRadius=new CornerRadius(16);frame.ClipToBounds=true;frame.SizeChanged+=RoundedPanel_SizeChanged;return frame;
    }
}
