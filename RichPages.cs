using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using VoidAudio.Models;
namespace VoidAudio;
public partial class MainWindow
{
    private void BuildRichPage()
    {
        if(BuildReferencePage())return;
        InfoPanel.Children.Clear();
        void Heading(string title,string subtitle) {
            InfoPanel.Children.Add(new TextBlock{Text=title,FontSize=32,FontWeight=FontWeights.SemiBold});
            InfoPanel.Children.Add(new TextBlock{Text=subtitle,FontSize=13,Foreground=Ink("#8DA8C2"),Margin=new Thickness(0,10,0,28)});
        }
        Button Action(string text,RoutedEventHandler action,bool primary=false) {
            var b=new Button{Content=text,Style=(Style)FindResource(primary?"PrimaryAction":"TextAction"),HorizontalAlignment=HorizontalAlignment.Left};b.Click+=action;return b;
        }
        Border Card(string title,string detail,UIElement? action=null) {
            var content=new StackPanel();content.Children.Add(new TextBlock{Text=title,FontSize=18,FontWeight=FontWeights.SemiBold});
            content.Children.Add(new TextBlock{Text=detail,Foreground=Ink("#93AFC8"),FontSize=12,Margin=new Thickness(0,9,0,16),LineHeight=21});
            if(action!=null)content.Children.Add(action);
            return new Border{Style=(Style)FindResource("Panel"),Child=content,Margin=new Thickness(0,0,0,14),Padding=new Thickness(22)};
        }
        if(view=="playlists")
        {
            Heading("Your playlists","A soundtrack for every moment. Build it, rearrange it, make it yours.");
            InfoPanel.Children.Add(Action("＋ Create playlist",NewPlaylist_Click,true));
            var cards=new WrapPanel{Margin=new Thickness(0,20,0,0)};InfoPanel.Children.Add(cards);
            foreach(var p in playlists)
            {
                var body=new StackPanel{Width=218};body.Children.Add(new Image{Source=IdentityArt(p.Id,"☷"),Height=116,Stretch=Stretch.Fill});
                body.Children.Add(new TextBlock{Text=p.Name,FontSize=17,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,15,0,7),TextWrapping=TextWrapping.NoWrap,TextTrimming=TextTrimming.CharacterEllipsis});
                body.Children.Add(CountBadge($"{p.TrackPaths.Count} items"));
                body.Children.Add(new TextBlock{Text=string.IsNullOrWhiteSpace(p.Description)?"Your collection, your order.":p.Description,Foreground=Ink("#91ACC5"),Height=42,Margin=new Thickness(0,9,0,6),TextTrimming=TextTrimming.CharacterEllipsis});
                var actions=new WrapPanel();
                actions.Children.Add(Action("Open →",(_,_)=>{PlaylistList.SelectedItem=p;selectedPlaylist=p;view="playlist";RefreshView();},true));
                actions.Children.Add(Action("Edit",(_,_)=>{PlaylistList.SelectedItem=p;EditPlaylist_Click(this,new RoutedEventArgs());}));
                actions.Children.Add(Action("Delete",(_,_)=>{PlaylistList.SelectedItem=p;DeletePlaylist_Click(this,new RoutedEventArgs());}));
                body.Children.Add(actions);
                cards.Children.Add(new Border{Style=(Style)FindResource("Panel"),Child=body,Margin=new Thickness(0,0,14,14)});
            }
            if(playlists.Count==0)InfoPanel.Children.Add(Card("Start your first collection","Create a playlist, then add music or videos from your library. You can change the name, description and order at any time."));
        }
        else if(view=="categories")
        {
            Heading("Explore your library",$"{tracks.Count} media items, all in one place.");var grid=new WrapPanel();InfoPanel.Children.Add(grid);
            foreach(var c in new[]{("Music",$"{tracks.Count(t=>!t.IsVideo)} tracks","all"),("Videos",$"{tracks.Count(t=>t.IsVideo)} videos","videos"),("Playlists",$"{playlists.Count} collections","playlists"),("Favorites",$"{tracks.Count(t=>t.IsFavorite)} saved items","favorites"),("Recently added","Your latest discoveries","recent")})grid.Children.Add(CategoryCard(c.Item1,c.Item2,c.Item3,235));
        }
        else if(view=="albums")
        {
            Heading("Collections","Browse the folders in your media library.");var grid=new WrapPanel();InfoPanel.Children.Add(grid);
            foreach(var group in tracks.GroupBy(t=>t.Folder,StringComparer.OrdinalIgnoreCase).OrderBy(g=>g.Key))
            {
                var first=group.First();var stack=new StackPanel{Width=190};stack.Children.Add(new Image{Source=TrackArt(first),Height=125,Stretch=Stretch.UniformToFill});
                stack.Children.Add(new TextBlock{Text=first.Collection,FontSize=16,Margin=new Thickness(0,12,0,7)});stack.Children.Add(CountBadge($"{group.Count()} items"));
                var b=new Button{Content=stack,Padding=new Thickness(12),Margin=new Thickness(0,0,14,14)};var folder=group.Key;
                b.Click+=(_,_)=>{collectionFolder=folder;SelectView("collection");PageTitle.Text=first.Collection;PageSubtitle.Text="Media in this collection";};grid.Children.Add(FavoriteCard(b,group));
            }
            if(tracks.Count==0)InfoPanel.Children.Add(Card("No collections yet","Import a media folder to browse your collection here.",Action("Import folder",AddFolder_Click,true)));
        }
        else if(view=="formats")
        {
            Heading("Playback formats","Local playback, with the decoders available on your Windows device.");
            foreach(var f in new[]{("MP3 · WAV · WMA","Audio","Import your tracks and keep playback in original quality."),("MP4 · M4V · WMV","Video","Playback availability depends on the audio and video codecs inside each file.")})
                InfoPanel.Children.Add(Card(f.Item1,f.Item2+"\n"+f.Item3,Action("＋ Import media",AddFiles_Click,true)));
            InfoPanel.Children.Add(Card("Other formats","FLAC, MKV, AVI and OGG imports are not enabled. This app does not convert or transcode files."));
        }
        else if(view=="settings")
        {
            Heading("Settings","Make VOID feel like your space.");
            var toggle=new CheckBox{Content="Personalize my recommendations",IsChecked=recommendationsEnabled};
            toggle.Checked+=(_,_)=>{recommendationsEnabled=true;RefreshRecommendations();Save();};toggle.Unchecked+=(_,_)=>{recommendationsEnabled=false;RefreshRecommendations();Save();};
            InfoPanel.Children.Add(Card("Discovery","Suggestions use listening and viewing time, completed plays, early skips, favorites and collection preferences. Everything stays on this computer. Turn this off to see recently added media instead.",toggle));
            var stats=new StackPanel();
            stats.Children.Add(new TextBlock{Text=$"{tracks.Count(t=>!t.IsVideo)} audio tracks   ·   {tracks.Count(t=>t.IsVideo)} videos   ·   {playlists.Count} playlists",Foreground=Ink("#4ADCE9"),FontSize=14});
            stats.Children.Add(new TextBlock{Text=$"{TimeSpan.FromSeconds(tracks.Sum(t=>t.PlayedSeconds)).TotalHours:F1} hours enjoyed   ·   {tracks.Sum(t=>t.CompletionCount)} completed plays",Foreground=Ink("#91ACC5"),Margin=new Thickness(0,10,0,12)});
            stats.Children.Add(Action("＋ Import a folder",AddFolder_Click,true));InfoPanel.Children.Add(Card("Your library","Your files stay in their original locations.",stats));
            var controls=new WrapPanel();controls.Children.Add(Action(shuffle?"Shuffle: on":"Shuffle: off",(_,_)=>{Shuffle_Click(this,new RoutedEventArgs());BuildRichPage();}));
            controls.Children.Add(Action($"Repeat: {(repeatMode==0?"off":repeatMode==1?"queue":"one")}",(_,_)=>{Repeat_Click(this,new RoutedEventArgs());BuildRichPage();}));
            InfoPanel.Children.Add(Card("Playback","Volume, shuffle, repeat and discovery preferences are saved automatically.",controls));
            InfoPanel.Children.Add(Card("Navigation & shortcuts","☰ opens the navigation. Scroll with your mouse wheel or touchpad; scrollbars stay out of sight.\nSpace: play / pause   ·   ← →: seek 5 seconds\nDouble-click media to play. Drop files or folders into VOID to import."));
        }
    }
}

