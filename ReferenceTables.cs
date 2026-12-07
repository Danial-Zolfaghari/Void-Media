using System.Windows;
using System.Windows.Controls;
using Track = VoidAudio.Models.Track;
using System.Windows.Media;
using System.Windows.Shapes;
using VoidAudio.Models;
namespace VoidAudio;
public partial class MainWindow
{
    private readonly List<Canvas> tableSpectrumIndicators=[];
    private readonly List<Border> playbackTableRows=[];
    private readonly List<Canvas> detachedSpectra=[];
    private static readonly Color[] SpectrumPalette=[Color.FromRgb(91,86,239),Color.FromRgb(37,185,239),Color.FromRgb(37,226,190),Color.FromRgb(182,92,255),Color.FromRgb(255,91,160)];
    private Button FavoriteButton(IEnumerable<Track> source)
    {
        var items=source.ToList();bool saved=items.Count>0&&items.All(t=>t.IsFavorite);
        var heart=HeroAction(saved?"\uEB52":"\uEB51","",()=>{
            bool value=!items.All(t=>t.IsFavorite);foreach(var t in items)t.IsFavorite=value;Save();RefreshView();UpdateFavoriteIcons();RefreshRecommendations();
        },height:30);
        heart.Width=30;heart.Padding=new Thickness(0);heart.Margin=new Thickness(0);heart.Foreground=Ink(saved?"#00DFEC":"#AAC8DF");
        heart.Background=Ink("#D008151F");heart.BorderThickness=new Thickness(0);heart.ToolTip=saved?"Remove from favorites":"Add to favorites";heart.Tag="FavoriteToggle";heart.IsEnabled=items.Count>0;
        System.Windows.Automation.AutomationProperties.SetName(heart,(saved?"Remove from favorites: ":"Add to favorites: ")+(items.Count==1?items[0].DisplayTitle:"collection"));
        return heart;
    }
    private UIElement FavoriteCard(UIElement content,IEnumerable<Track> source)
    {
        var wrapper=new Grid();wrapper.Children.Add(content);var heart=FavoriteButton(source);heart.HorizontalAlignment=HorizontalAlignment.Right;heart.VerticalAlignment=VerticalAlignment.Top;heart.Margin=new Thickness(0,7,17,0);wrapper.Children.Add(heart);return wrapper;
    }
    private Canvas SpectrumCanvas(double width=420,double height=40,int bars=70)
    {
        var canvas=new Canvas{Width=width,Height=height,ToolTip="Live spectrum of the current media"};
        for(int i=0;i<bars;i++){var bar=new Rectangle{Width=Math.Max(1,width/bars*.45),Height=2,RadiusX=1,RadiusY=1,Fill=new SolidColorBrush(SpectrumColor(i/(double)Math.Max(1,bars-1),0))};Canvas.SetLeft(bar,i*width/bars);Canvas.SetTop(bar,(height-2)/2);canvas.Children.Add(bar);}return canvas;
    }
    private static void PaintSpectrum(Canvas canvas,float[] bands,bool active,double scale=1)
    {
        for(int i=0;i<canvas.Children.Count;i++)if(canvas.Children[i] is Rectangle bar){
            int bin=Math.Min(bands.Length-1,i*bands.Length/Math.Max(1,canvas.Children.Count));
            double target=active?Math.Max(2,bands[bin]*(canvas.Height-2)*scale):2;
            bar.Height=active?bar.Height*.35+target*.65:2;Canvas.SetTop(bar,(canvas.Height-bar.Height)/2);
            if(bar.Fill is SolidColorBrush brush){double level=Math.Clamp((bar.Height-2)/Math.Max(1,canvas.Height-2),0,1);brush.Color=SpectrumColor(i/(double)Math.Max(1,canvas.Children.Count-1),active?level:0);}
        }
    }
    private static Color SpectrumColor(double position,double level)
    {
        double scaled=Math.Clamp(position,0,1)*(SpectrumPalette.Length-1);int index=Math.Min(SpectrumPalette.Length-2,(int)scaled);double blend=scaled-index;
        Color baseColor=Mix(SpectrumPalette[index],SpectrumPalette[index+1],blend);
        // Louder bands shift from the cool spectrum palette toward bright amber, so both
        // bar height and hue respond to the live signal without allocating brushes per frame.
        Color peak=Color.FromRgb(255,196,91);double heat=Math.Pow(Math.Clamp(level,0,1),1.35)*.78;
        return Mix(baseColor,peak,heat);
    }
    private static Color Mix(Color a,Color b,double amount)=>Color.FromRgb(
        (byte)Math.Clamp(a.R+(b.R-a.R)*amount,0,255),
        (byte)Math.Clamp(a.G+(b.G-a.G)*amount,0,255),
        (byte)Math.Clamp(a.B+(b.B-a.B)*amount,0,255));
    private void UpdatePlaybackTableRows() {
        foreach(var row in playbackTableRows)row.Background=ReferenceEquals(row.Tag,current)?Ink("#80213B4E"):Brushes.Transparent;
    }
    private void FavoriteTrack_Click(object sender,RoutedEventArgs e) {
        if(sender is Button b&&b.DataContext is Track t){t.IsFavorite=!t.IsFavorite;Save();RefreshView();UpdateFavoriteIcons();RefreshRecommendations();e.Handled=true;}
    }
    private void TrackActions_Click(object sender,RoutedEventArgs e) {
        if(sender is Button b&&b.DataContext is Track t){var proxy=MediaMenuButton(t,false,b);proxy.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));e.Handled=true;}
    }
    private readonly Dictionary<string,int> tablePages=new();
    private UIElement BuildReferenceTable(IEnumerable<Track> source,bool playlist)
    {
        var items=source.ToList();var body=new StackPanel();
        Grid Row(){var row=new Grid();foreach(var width in new[]{32d,3,1.5,1.5,52d,26d,32d,32d})row.ColumnDefinitions.Add(new ColumnDefinition{Width=width<=3?new GridLength(width,GridUnitType.Star):new GridLength(width)});return row;}
        var header=Row();var labels=new[]{"#","TITLE","ARTIST","ALBUM","\uE121","","",""};
        for(int i=0;i<labels.Length;i++){var label=Label(labels[i],10,"#7EABC5");if(i==4){label.FontFamily=new FontFamily("Segoe MDL2 Assets");label.FontSize=17;}Grid.SetColumn(label,i);header.Children.Add(label);}
        header.Margin=new Thickness(8,0,8,8);body.Children.Add(header);
        string pageKey=view+":"+(selectedPlaylist?.Id??"")+":"+musicTab+":"+musicGroup;
        const int pageSize=50;int page=Math.Clamp(tablePages.GetValueOrDefault(pageKey),0,Math.Max(0,(items.Count-1)/pageSize));
        int number=page*pageSize;foreach(var track in items.Skip(number).Take(pageSize)){
            int index=++number;var row=Row();row.Height=42;
            var choose=Act(index.ToString(),()=>PlaySet(items,track));choose.Padding=new Thickness(0);choose.Margin=new Thickness(0);choose.HorizontalContentAlignment=HorizontalAlignment.Left;choose.Foreground=Ink(ReferenceEquals(track,current)?"#02DDEB":"#9ABCD3");row.Children.Add(choose);
            var name=new Grid();name.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(42)});name.ColumnDefinitions.Add(new ColumnDefinition());
            var artFrame=new Border{CornerRadius=new CornerRadius(5),Width=34,Height=34,HorizontalAlignment=HorizontalAlignment.Left,ClipToBounds=true,Child=track.IsVideo ? Art(TrackArt(track),34) : CreateTableArtwork(track)};artFrame.SizeChanged+=RoundedPanel_SizeChanged;name.Children.Add(artFrame);
            var title=Label(track.DisplayTitle,12,"#DFEDF7");title.FontWeight=FontWeights.SemiBold;title.TextWrapping=TextWrapping.NoWrap;title.ToolTip=track.DisplayTitle;Grid.SetColumn(title,1);name.Children.Add(title);Grid.SetColumn(name,1);row.Children.Add(name);
            foreach(var pair in new[]{(track.ArtistLabel,2),(track.AlbumLabel,3),(track.LengthLabel,4)}){var text=Label(pair.Item1,12,"#AAC9DE");text.TextWrapping=TextWrapping.NoWrap;text.Margin=new Thickness(0,0,8,0);text.ToolTip=pair.Item1;Grid.SetColumn(text,pair.Item2);row.Children.Add(text);}
            var indicator=SpectrumCanvas(20,18,4);indicator.Tag=track;indicator.Visibility=ReferenceEquals(track,current)&&playing?Visibility.Visible:Visibility.Hidden;indicator.HorizontalAlignment=HorizontalAlignment.Left;indicator.VerticalAlignment=VerticalAlignment.Center;Grid.SetColumn(indicator,5);row.Children.Add(indicator);tableSpectrumIndicators.Add(indicator);
            var heart=FavoriteButton(new[]{track});heart.Background=Brushes.Transparent;Grid.SetColumn(heart,6);row.Children.Add(heart);
            var menu=MediaMenuButton(track,playlist);menu.Foreground=Ink("#B2D0E5");menu.Margin=new Thickness(0);Grid.SetColumn(menu,7);row.Children.Add(menu);
            // Retain keyboard/test-accessible ordering controls; the visible menu exposes the same operations.
            if(playlist&&selectedPlaylist is {} owner)foreach(int direction in new[]{-1,1}){
                var move=Act(direction<0?"↑":"↓",()=>{if(VoidAudio.Services.PlaylistOperations.Move(owner,track.Path,direction)){Save();RefreshView();}});
                move.ToolTip=direction<0?"Move up":"Move down";move.IsEnabled=direction<0?index>1:index<items.Count;move.Visibility=Visibility.Collapsed;row.Children.Add(move);
            }
            row.MouseLeftButtonDown+=(_,e)=>{if(e.ClickCount==2)PlaySet(items,track);};
            var rowFrame=new Border{Tag=track,Child=row,CornerRadius=new CornerRadius(8),Background=ReferenceEquals(track,current)?Ink("#80213B4E"):Brushes.Transparent,BorderBrush=Ink("#193443"),BorderThickness=new Thickness(0,0,0,1),Padding=new Thickness(8,0,8,0)};
            rowFrame.MouseEnter+=(_,_)=>{if(!ReferenceEquals(rowFrame.Tag,current))rowFrame.Background=Ink("#A01A3E50");rowFrame.BorderBrush=Ink("#467A8D");};
            rowFrame.MouseLeave+=(_,_)=>{rowFrame.Background=ReferenceEquals(rowFrame.Tag,current)?Ink("#80213B4E"):Brushes.Transparent;rowFrame.BorderBrush=Ink("#193443");};
            playbackTableRows.Add(rowFrame);body.Children.Add(rowFrame);
        }
        if(items.Count>pageSize){
            var navigation=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,12,0,0)};
            var previous=Act("← Previous",()=>{tablePages[pageKey]=page-1;BuildRichPage();});previous.IsEnabled=page>0;navigation.Children.Add(previous);
            navigation.Children.Add(Label($"{page*pageSize+1}–{Math.Min(items.Count,(page+1)*pageSize)} of {items.Count}",11));
            var next=Act("Next →",()=>{tablePages[pageKey]=page+1;BuildRichPage();});next.IsEnabled=(page+1)*pageSize<items.Count;navigation.Children.Add(next);body.Children.Add(navigation);
        }
        if(items.Count==0)body.Children.Add(Label("No media here yet.",13,"#7C9AB5"));
        var frame=Box(body);frame.Padding=new Thickness(10,12,10,8);frame.Background=(Brush)FindResource("GlassSurfaceBrush");frame.BorderBrush=(Brush)FindResource("GlassBorderBrush");return frame;
    }
}




