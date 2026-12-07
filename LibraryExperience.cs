using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using VoidAudio.Models;
using VoidAudio.Services;
namespace VoidAudio;

public partial class MainWindow
{
    private bool recommendationsEnabled = true;
    private string? collectionFolder;
    private void RoundedPanel_SizeChanged(object sender,SizeChangedEventArgs e)
    {
        if(sender is FrameworkElement element) {double radius=sender is Border border?border.CornerRadius.TopLeft:14;element.Clip=new RectangleGeometry(new Rect(0,0,Math.Max(0,element.ActualWidth),Math.Max(0,element.ActualHeight)),radius,radius);}
    }
    private void Shell_MouseLeftButtonDown(object sender,System.Windows.Input.MouseButtonEventArgs e)
    {
        if(ReferenceEquals(e.OriginalSource,sender) && e.LeftButton==System.Windows.Input.MouseButtonState.Pressed) Title_MouseLeftButtonDown(sender,e);
    }
    private void UpdateFavoriteIcons()
    {
        bool saved=(current??presentedTrack)?.IsFavorite==true;string icon=saved?"\uEB52":"\uEB51";
        HeroFavoriteButton.Content=NowFavoriteButton.Content=icon;
        HeroFavoriteButton.ToolTip=NowFavoriteButton.ToolTip=saved?"Remove from favorites":"Add to favorites";
        HeroFavoriteButton.Foreground=NowFavoriteButton.Foreground=Ink((current??presentedTrack)?.IsFavorite==true?"#39DFED":"#AAC0DB");
    }
    private static readonly Dictionary<string,Brush> inkCache=new();
    private static Brush Ink(string hex){if(inkCache.TryGetValue(hex,out var cached))return cached;var brush=(Brush)new BrushConverter().ConvertFromString(hex)!;brush.Freeze();inkCache[hex]=brush;return brush;}
    private void ToggleNavigation_Click(object sender, RoutedEventArgs e)
    {
        ApplyNavigationState(!navigationExpanded);
        UpdateLayout(); UpdateNavigationDetails();
        HighlightNavigation(this);
    }
    private static ImageSource IdentityArt(string identity, string glyph)
    {
        uint hash=2166136261; foreach(char c in identity) hash=unchecked((hash^c)*16777619);
        var a=Color.FromRgb((byte)(35+hash%75),(byte)(35+(hash>>7)%65),(byte)(70+(hash>>14)%90));
        var b=Color.FromRgb((byte)(50+(hash>>5)%80),(byte)(95+(hash>>12)%100),(byte)(145+(hash>>19)%95));
        var drawing=new DrawingGroup { ClipGeometry = new RectangleGeometry(new Rect(0,0,240,150),12,12) };
        using(var dc=drawing.Open())
        {
            dc.DrawRoundedRectangle(new LinearGradientBrush(a,Color.FromRgb(9,18,29),45),null,new Rect(0,0,240,150),12,12);
            var pen=new Pen(new SolidColorBrush(b),1.5);
            int shape=(int)(hash%3);
            for(int i=0;i<4;i++)
            {
                if(shape==0) dc.DrawEllipse(null,pen,new Point(160,48),22+i*16,22+i*16);
                else if(shape==1) dc.DrawLine(pen,new Point(80+i*28,0),new Point(240,80+i*23));
                else dc.DrawRoundedRectangle(null,pen,new Rect(106+i*9,8+i*9,98-i*9,98-i*9),9,9);
            }
            var ft=new FormattedText(glyph,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),38,Brushes.White,1);
            dc.DrawText(ft,new Point(20,35));
        }
        var image=new DrawingImage(drawing); image.Freeze(); return image;
    }
    internal static ImageSource? TrackArt(Track t)=>CachedTrackArt(t);
    private static ImageSource? ReadTrackArt(Track t)
    {
        var embedded=EmbeddedArtwork.Read(t.Path);
        if(embedded!=null)return embedded;
        var paths=new[]{t.IsVideo ? VideoThumbnails.CachePath(t.Path) : "",System.IO.Path.ChangeExtension(t.Path,".jpg"),System.IO.Path.ChangeExtension(t.Path,".png")};
        foreach(var path in paths.Where(p=>p!=null && File.Exists(p)))
        {
            try { var b=new BitmapImage(); b.BeginInit(); b.CacheOption=BitmapCacheOption.OnLoad; b.DecodePixelWidth=500; b.UriSource=new Uri(path!); b.EndInit(); b.Freeze(); return b; } catch (Exception ex) when(ex is IOException or NotSupportedException or System.IO.FileFormatException) { }
        }
        return IdentityArt(t.Path,t.IsVideo ? "▶" : t.Title[..Math.Min(2,t.Title.Length)].ToUpperInvariant());
    }
    private static ImageSource CategoryArtwork(string artwork){
        var image=new BitmapImage();image.BeginInit();image.UriSource=AssetUri($"Categories/{artwork}.png");image.DecodePixelWidth=420;image.CacheOption=BitmapCacheOption.OnLoad;image.EndInit();image.Freeze();return image;
    }
    private Button CategoryCard(string title,string subtitle,string page,double width=double.NaN)
    {
        string artwork=page switch {"videos"=>"movies","all"=>"music","playlists"=>"playlists","favorites"=>"favorites",_=>"recent"};
        var grid=new Grid{Height=124};
        grid.Children.Add(new Image{Source=CategoryArtwork(artwork),Stretch=Stretch.UniformToFill});
        grid.Children.Add(new Border{Background=new LinearGradientBrush(new GradientStopCollection{new(Color.FromArgb(0,3,10,17),0),new(Color.FromArgb(80,3,10,17),.45),new(Color.FromArgb(240,3,10,17),1)},new Point(0,0),new Point(0,1)),IsHitTestVisible=false});
        var copy=new StackPanel{VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(13,0,10,12)};
        copy.Children.Add(new TextBlock{Text=title,FontSize=13,FontWeight=FontWeights.SemiBold,Foreground=Ink("#EDF5FF")});
        copy.Children.Add(new TextBlock{Text=subtitle,FontSize=10,Foreground=Ink("#A9C2D9"),Margin=new Thickness(0,5,0,0)});
        grid.Children.Add(copy);
        var frame=new Border{Child=grid,CornerRadius=new CornerRadius(12),ClipToBounds=true,BorderBrush=Ink("#294556"),BorderThickness=new Thickness(1)};frame.SizeChanged+=RoundedPanel_SizeChanged;
        var button=new Button{Content=frame,Width=width,Padding=new Thickness(0),Margin=new Thickness(0,0,10,10),BorderThickness=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Stretch,ToolTip=title};
        button.Click+=(_,_)=>SelectView(page); return button;
    }
    private void RefreshRecommendations()
    {
        AlbumCardsPanel.Children.Clear();
        var usedArtwork = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var recommended=recommendationsEnabled?RecommendationEngine.Recommend(tracks,current,5):tracks.OrderByDescending(t=>t.AddedUtc).Take(5).Select(t=>new RecommendationEngine.Suggestion(t,0,"Recently added")).ToArray();
        foreach(var r in recommended)
        {
            var tile=new StackPanel{Width=167};
            var artwork = TrackArt(r.Track);
            if (artwork is BitmapImage bitmap && bitmap.UriSource != null && !usedArtwork.Add(bitmap.UriSource.AbsoluteUri)) artwork = IdentityArt(r.Track.Path,r.Track.IsVideo ? "▶" : "♫");
            tile.Children.Add(new Image{Source=artwork,Height=88,Stretch=Stretch.Uniform});
            tile.Children.Add(new TextBlock{Text=r.Track.Title,FontWeight=FontWeights.SemiBold,FontSize=12,TextWrapping=TextWrapping.NoWrap,TextTrimming=TextTrimming.CharacterEllipsis,Margin=new Thickness(0,9,0,4)});
            tile.Children.Add(new TextBlock{Text=r.Reason,FontSize=10,Foreground=Ink("#85A4C1"),TextWrapping=TextWrapping.NoWrap,TextTrimming=TextTrimming.CharacterEllipsis});
            var b=new Button{Content=tile,Padding=new Thickness(0),BorderThickness=new Thickness(0),Margin=new Thickness(0,0,14,16),ToolTip=$"Play {r.Track.Title}\n{r.Reason}"};
            b.Click+=(_,_)=>{PlaySingle(r.Track);};
            AlbumCardsPanel.Children.Add(FavoriteCard(b,new[]{r.Track}));
        }
        if(recommended.Count==0)
        {
            var text=new StackPanel{Margin=new Thickness(16,15,16,20)};
            text.Children.Add(new TextBlock{Text="Your next favorite starts here.",FontSize=19});
            text.Children.Add(new TextBlock{Text="Import music or videos. Recommendations learn as you listen and watch.",Foreground=Ink("#839FB9"),Margin=new Thickness(0,8,0,12)});
            var add=new Button{Content="＋ Import media",Style=(Style)FindResource("PrimaryAction"),HorizontalAlignment=HorizontalAlignment.Left};add.Click+=AddFiles_Click;text.Children.Add(add);
            AlbumCardsPanel.Children.Add(text);
        }
    }
    private void PlaySelection_Click(object sender,RoutedEventArgs e)
    {
        if(displayed.Count==0)return;
        var chosen=TrackList.SelectedItem as Track ?? displayed[0]; PlaySingle(chosen);
    }
    private void QueueTab_Click(object sender,RoutedEventArgs e)=>ShowQueueTab(false);
    private void LyricsTab_Click(object sender,RoutedEventArgs e)=>ShowQueueTab(true);
    private void ShowQueueTab(bool lyrics)
    {
        LyricsPane.Visibility=lyrics?Visibility.Visible:Visibility.Collapsed;
        QueueList.Visibility=lyrics?Visibility.Collapsed:Visibility.Visible;
        QueueEmpty.Visibility=!lyrics&&queue.Count==0?Visibility.Visible:Visibility.Collapsed;
        QueueTab.Foreground=Ink(lyrics?"#7B94AF":"#40E0ED");LyricsTab.Foreground=Ink(lyrics?"#40E0ED":"#7B94AF");
        QueueTab.Tag=lyrics?null:"active";LyricsTab.Tag=lyrics?"active":null;
    }
    private void LoadLyrics(Track t)
    {
        LyricsText.Text="No lyrics found. Place a .lrc or .txt file beside this media file, with the same name.";
        foreach(var ext in new[]{".lrc",".txt"})
        {
            var p=System.IO.Path.ChangeExtension(t.Path,ext);if(!File.Exists(p))continue;
            try { if(new FileInfo(p).Length<=512000) LyricsText.Text=File.ReadAllText(p); } catch(IOException) { LyricsText.Text="Lyrics could not be read."; } catch(UnauthorizedAccessException) { LyricsText.Text="Lyrics access was denied."; }
            break;
        }
    }
    private void EditPlaylist_Click(object sender,RoutedEventArgs e)
    {
        if(selectedPlaylist==null)return;
        var details=PlaylistDialog.Edit(this,selectedPlaylist.Name,selectedPlaylist.Description);if(details==null)return;
        selectedPlaylist.Name=details.Value.Name;selectedPlaylist.Description=details.Value.Description;PlaylistList.Items.Refresh();RefreshView();Save();
    }
    private void PlaylistAddMedia_Click(object sender,RoutedEventArgs e)
    {
        if(selectedPlaylist==null)return;
        var selected=PlaylistDialog.Pick(this,tracks,selectedPlaylist.TrackPaths);
        if(selected==null)return;PlaylistOperations.Add(selectedPlaylist,selected);RefreshView();Save();
    }
    private void PlaylistImport_Click(object sender,RoutedEventArgs e)
    {
        if(selectedPlaylist==null)return;
        var dialog=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Filter=MediaFormats.Filter};
        if(dialog.ShowDialog(this)!=true)return;
        var target=selectedPlaylist;AddPaths(dialog.FileNames);
        var paths=dialog.FileNames.ToHashSet(StringComparer.OrdinalIgnoreCase);
        PlaylistOperations.Add(target,tracks.Where(t=>paths.Contains(t.Path)));RefreshView();Save();
    }
    private void PlaylistUp_Click(object sender,RoutedEventArgs e)=>MovePlaylist(-1);
    private void PlaylistDown_Click(object sender,RoutedEventArgs e)=>MovePlaylist(1);
    private void MovePlaylist(int step)
    {
        if(selectedPlaylist==null || TrackList.SelectedItem is not Track t)return;
        if(PlaylistOperations.Move(selectedPlaylist,t.Path,step)){RefreshView();TrackList.SelectedItem=t;Save();}
    }
}





