using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
using VoidAudio.Models;
namespace VoidAudio;

public partial class MainWindow
{
    private int musicFeatureIndex, videoFeatureIndex;
    private static ImageSource Scene(string name) => new BitmapImage(AssetUri($"{name}.png"));
    private Button HeroAction(string glyph, string caption, Action action, bool primary=false, double height=44)
    {
        var button=Act(caption,action,primary);System.Windows.Automation.AutomationProperties.SetName(button,caption);
        var content=new StackPanel { Orientation=Orientation.Horizontal, VerticalAlignment=VerticalAlignment.Center };
        content.Children.Add(new TextBlock { Text=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=16,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,string.IsNullOrEmpty(caption)?0:12,0) });
        if(!string.IsNullOrEmpty(caption))content.Children.Add(new TextBlock {Text=caption,FontSize=13,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.NoWrap});
        button.Content=content;button.Height=height;button.Padding=new Thickness(primary?20:14,0,primary?20:14,0);button.Margin=new Thickness(0,0,10,0);
        button.BorderThickness=new Thickness(1);button.BorderBrush=Ink(primary?"#24E8F5":"#234353");
        button.Background=Ink(primary?"#08D9ED":"#70051018");button.Foreground=Ink(primary?"#03121A":"#B7D5EA");
        if(primary)button.Effect=new DropShadowEffect{Color=Color.FromRgb(0,218,235),BlurRadius=18,ShadowDepth=0,Opacity=.22};
        System.Windows.Automation.AutomationProperties.SetName(button,string.IsNullOrEmpty(caption)?glyph:caption);
        return button;
    }
    private UIElement BuildFeaturedHero(Track? initial,bool video)
    {
        var candidates=(video?tracks.Where(t=>t.IsVideo).OrderByDescending(t=>t.AddedUtc):tracks.Where(t=>!t.IsVideo).OrderByDescending(t=>t.LastPlayedUtc)).Take(4).ToList();
        int index=video?videoFeatureIndex:musicFeatureIndex;
        index=candidates.Count==0?0:Math.Clamp(index,0,candidates.Count-1);
        var track=candidates.Count==0?initial:candidates[index];
        void Select(int value) { if(video)videoFeatureIndex=value;else musicFeatureIndex=value;BuildRichPage(); }
        var grid=new Grid {Height=268};
        var backdrop=new ImageBrush{Stretch=Stretch.UniformToFill,AlignmentX=AlignmentX.Right,AlignmentY=AlignmentY.Center};BindArtwork(backdrop,ImageBrush.ImageSourceProperty,video?"videos":"music");grid.Background=backdrop;
        grid.Children.Add(new Border {Background=new LinearGradientBrush(new GradientStopCollection {
            new(Color.FromArgb(248,3,10,15),0),new(Color.FromArgb(230,4,12,19),.34),
            new(Color.FromArgb(105,4,12,19),.57),new(Color.FromArgb(0,3,10,15),.8)},new Point(0,0),new Point(1,0))});
        grid.Children.Add(new Border {Background=new LinearGradientBrush(new GradientStopCollection {
            new(Color.FromArgb(0,3,10,15),.6),new(Color.FromArgb(190,3,10,15),1)},new Point(0,0),new Point(0,1)),IsHitTestVisible=false});
        var copy=new StackPanel {HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(20,0,20,18)};
        copy.Children.Add(Label(video?"F E A T U R E D  V I D E O":"F E A T U R E D  A R T I S T",10,"#6C9FBF"));
        string name=track==null?(video?"Your cinema starts here":"Find your next favorite"):!video&&!string.IsNullOrWhiteSpace(track.Artist)?track.Artist:track.DisplayTitle;
        var title=Label(name,30,"#F5F7FE");title.FontWeight=FontWeights.Bold;title.Margin=new Thickness(0,9,0,9);title.ToolTip=name;copy.Children.Add(title);
        var meta=new StackPanel {Orientation=Orientation.Horizontal};
        meta.Children.Add(Label(track==null?"Import your collection to get started":video?$"{track.LengthLabel}   •   {track.VideoCategory}":string.IsNullOrWhiteSpace(track.Genre)?track.AlbumLabel:track.Genre,12,"#A4C6DF"));
        if(video&&track!=null)meta.Children.Add(new Border {CornerRadius=new CornerRadius(4),BorderBrush=Ink("#497087"),BorderThickness=new Thickness(1),Margin=new Thickness(10,0,0,0),Padding=new Thickness(7,2,7,2),Child=Label(track.Format,10)});
        copy.Children.Add(meta);
        var detail=Label(track==null?"Music, films and collections. All together in your space.":video?"Explore your local cinema collection.\nPlay a favorite or add it to your queue.":"Immersive soundscapes from your own collection.\nExplore your favorite albums and more.",13,"#B8D4E8");
        detail.TextWrapping=TextWrapping.Wrap;detail.Margin=new Thickness(0,12,0,20);copy.Children.Add(detail);
        var actions=new WrapPanel {Orientation=Orientation.Horizontal};
        actions.Children.Add(HeroAction(track==null?"\uE710":"\uE768",track==null?"Import media":video?"Play Now":"Play",()=>{if(track==null)AddFiles_Click(this,new());else if(video)PlaySet(candidates,track);else PlayAllMusic();},true,38));
        if(track!=null){
            actions.Children.Add(HeroAction("\uE710",video?"Add to Queue":track.IsFavorite?"Saved":"Favorite",()=>{if(video)Enqueue(track);else {track.IsFavorite=!track.IsFavorite;Save();RefreshView();}},height:38));
            if(video){var heart=HeroAction(track.IsFavorite?"\uEB52":"\uEB51","",()=>{track.IsFavorite=!track.IsFavorite;Save();RefreshView();},height:38);heart.ToolTip="Favorite";actions.Children.Add(heart);}
            else {var more=MediaMenuButton(track);more.Height=38;more.Width=40;more.BorderThickness=new Thickness(1);more.BorderBrush=Ink("#234353");more.Margin=new Thickness(0);actions.Children.Add(more);}
        }
        copy.Children.Add(actions);grid.Children.Add(copy);
        if(video){

            if(track!=null)grid.Children.Add(new Border{CornerRadius=new CornerRadius(5),Background=Ink("#CC04111B"),BorderBrush=Ink("#3A566B"),BorderThickness=new Thickness(1),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(16),Padding=new Thickness(6,2,6,2),Child=Label(track.LengthLabel,11)});
        }else if(candidates.Count>1){
            var arrows=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,16,16)};
            foreach(int step in new[]{-1,1}){int offset=step;var arrow=HeroAction(step<0?"\uE76B":"\uE76C","",()=>Select((index+offset+candidates.Count)%candidates.Count),height:36);arrow.Width=36;arrow.Padding=new Thickness(0);arrow.Margin=new Thickness(4,0,0,0);arrow.ToolTip=step<0?"Previous artist":"Next artist";arrows.Children.Add(arrow);}grid.Children.Add(arrows);
        }
        grid.SizeChanged+=(_,_)=>{double width=grid.ActualWidth;copy.MaxWidth=Math.Max(220,width<560?width-48:Math.Max(400,width*.65));title.FontSize=width<500?26:30;detail.MaxWidth=Math.Min(copy.MaxWidth,320);};
        var frame=Box(grid);frame.Padding=new Thickness(0);frame.CornerRadius=new CornerRadius(16);frame.BorderBrush=Ink("#284D60");frame.ClipToBounds=true;frame.SizeChanged+=RoundedPanel_SizeChanged;return frame;
    }
    private ImageSource PlaylistArt(MusicPlaylist playlist,Track? first)
    {
        var art=first==null?null:TrackArt(first);
        if(art is BitmapSource)return art;
        return SectionArtwork("playlist:"+playlist.Id).Source;
    }
    private UIElement BuildPlaylistHero(MusicPlaylist selected,List<Track> items)
    {
        var hero=new Grid {MinHeight=236};hero.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});hero.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        var artColumn=new ColumnDefinition{Width=new GridLength(204)};hero.ColumnDefinitions.Add(artColumn);hero.ColumnDefinitions.Add(new ColumnDefinition());
        var source=PlaylistArt(selected,items.FirstOrDefault());
        var original=items.Count==0?null:TrackArt(items[0]);
        var cover=new Border{CornerRadius=new CornerRadius(13),Height=228,Margin=new Thickness(0,0,20,0),ClipToBounds=true,Background=Ink("#07121C"),Child=new Image{Source=source,Stretch=original is BitmapSource?Stretch.Uniform:Stretch.UniformToFill}};
        if(original is not BitmapSource)BindArtwork(cover.Child,Image.SourceProperty,"playlist:"+selected.Id);
        cover.SizeChanged+=RoundedPanel_SizeChanged;hero.Children.Add(cover);
        var details=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,36,0,0)};
        details.Children.Add(Label("P L A Y L I S T",9,"#00D9E8"));
        var title=Label(selected.Name,28,"#F4F8FF");title.FontWeight=FontWeights.Bold;title.Margin=new Thickness(0,7,0,8);title.ToolTip=selected.Name;details.Children.Add(title);
        details.Children.Add(Label($"{items.Count} tracks  ·  {PlaylistDuration(items.Sum(t=>t.DurationSeconds))}",11,"#8BB3D0"));
        var desc=Label(string.IsNullOrWhiteSpace(selected.Description)?"Your favorite sounds, collected in one place.":selected.Description,12,"#94BDD9");desc.TextWrapping=TextWrapping.Wrap;desc.MaxHeight=48;desc.Margin=new Thickness(0,16,0,20);details.Children.Add(desc);
        var actions=new WrapPanel{Orientation=Orientation.Horizontal};
        var play=HeroAction("\uE768","Play",()=>PlaySet(items),true,38);play.IsEnabled=items.Count>0;actions.Children.Add(play);
        var shuffleButton=HeroAction("\uE8B1","Shuffle",()=>PlaySet(items,random:true),height:38);shuffleButton.IsEnabled=items.Count>0;actions.Children.Add(shuffleButton);
        var more=HeroAction("\uE712","",()=>{},height:38);more.Width=40;more.Padding=new Thickness(0);more.Margin=new Thickness(0);more.ToolTip="Playlist actions";more.Click+=(_,_)=>{var menu=CreateMediaMenu(more);AddMenu(menu,"Add media",()=>PlaylistAddMedia_Click(this,new()));AddMenu(menu,"Import files",()=>PlaylistImport_Click(this,new()));AddMenu(menu,"Edit playlist",()=>EditPlaylist_Click(this,new()));AddMenu(menu,"Delete playlist",()=>{PlaylistList.SelectedItem=selected;DeletePlaylist_Click(this,new());},"\uE74D");menu.IsOpen=true;};actions.Children.Add(more);
        actions.Children.Add(FavoriteButton(items));details.Children.Add(actions);Grid.SetColumn(details,1);hero.Children.Add(details);
        var edit=HeroAction("\uE70F","Edit Playlist",()=>EditPlaylist_Click(this,new()),height:34);edit.FontSize=11;edit.HorizontalAlignment=HorizontalAlignment.Right;edit.VerticalAlignment=VerticalAlignment.Top;edit.Margin=new Thickness(0);Grid.SetColumn(edit,1);hero.Children.Add(edit);
        hero.SizeChanged+=(_,_)=>{bool stacked=hero.ActualWidth<400;bool compact=hero.ActualWidth<520;Grid.SetColumnSpan(cover,stacked?2:1);Grid.SetColumn(details,stacked?0:1);Grid.SetColumnSpan(details,stacked?2:1);Grid.SetRow(details,stacked?1:0);cover.Height=stacked?180:228;cover.Width=stacked?144:double.NaN;cover.HorizontalAlignment=stacked?HorizontalAlignment.Left:HorizontalAlignment.Stretch;details.Margin=new Thickness(0,stacked?18:36,0,0);artColumn.Width=new GridLength(compact?Math.Max(100,hero.ActualWidth*.32):204);cover.Margin=new Thickness(0,0,compact?14:20,0);title.FontSize=compact?24:28;play.Padding=shuffleButton.Padding=new Thickness(compact?10:16,0,compact?10:16,0);play.Margin=shuffleButton.Margin=new Thickness(0,0,compact?6:10,0);};
        var background=new ImageBrush{Stretch=Stretch.UniformToFill,AlignmentX=AlignmentX.Right};BindArtwork(background,ImageBrush.ImageSourceProperty,"playlists");
        var backdrop=new Grid{Background=background};backdrop.Children.Add(new Border{Background=new LinearGradientBrush(new GradientStopCollection{new(Color.FromArgb(245,5,16,24),0),new(Color.FromArgb(225,5,16,24),.45),new(Color.FromArgb(110,5,16,24),1)},new Point(0,0),new Point(1,0))});hero.Margin=new Thickness(16);backdrop.Children.Add(hero);
        var frame=Box(backdrop);frame.Tag="RotatingSectionHero";frame.Padding=new Thickness(0);frame.CornerRadius=new CornerRadius(16);frame.ClipToBounds=true;frame.SizeChanged+=RoundedPanel_SizeChanged;frame.BorderBrush=Ink("#21495C");return frame;
    }
    private static string PlaylistDuration(double seconds)
    {
        var time=TimeSpan.FromSeconds(seconds);
        return time.TotalHours>=1?$"{(int)time.TotalHours}h {time.Minutes}m":$"{(int)time.TotalMinutes}m";
    }
}





