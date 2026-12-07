using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using VoidAudio.Models;
using VoidAudio.Services;
using Track = VoidAudio.Models.Track;
namespace VoidAudio;
public partial class MainWindow
{
    private string musicTab="Songs", videoFilter="All Videos", mediaSort="Recently Added", playlistMediaTab="All";
    private string? musicGroup;
    private Border? contextualRail;
    private Border? relatedRail;
    private StackPanel? detailVideoParent;
    private TextBlock Label(string text,double size=13,string color="#DCEBFA") => new() { Text=text,FontSize=size,Foreground=Ink(color),VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis };
    private Border CountBadge(string text) => new(){Background=Ink("#172F3C"),BorderBrush=Ink("#32687A"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(9),Padding=new Thickness(10,4,10,4),Margin=new Thickness(0,6,0,6),HorizontalAlignment=HorizontalAlignment.Left,Child=new TextBlock{Text=text,FontSize=11,FontWeight=FontWeights.SemiBold,Foreground=Ink("#69DDE9"),VerticalAlignment=VerticalAlignment.Center}};
    private Button Act(string text,Action action,bool primary=false) {
        var b=new Button { Content=text,Style=(Style)FindResource(primary?"PrimaryAction":"TextAction"),HorizontalContentAlignment=HorizontalAlignment.Center };
        if(primary){b.Background=Ink("#13D3E4");b.Foreground=Ink("#03101A");b.FontWeight=FontWeights.SemiBold;}
        b.Click+=(_,e)=>{if(ReferenceEquals(e.Source,b))action();};return b;
    }
    private Border Box(UIElement content,Thickness? margin=null) => new() { Style=(Style)FindResource("Panel"),Child=content,Margin=margin??new Thickness(0,0,0,12),Padding=new Thickness(14) };
    private UIElement SectionTitle(string text,Action? all=null) {
        var row=new DockPanel { Margin=new Thickness(0,18,0,12) };
        if(all!=null){var b=Act("View all  →",all);DockPanel.SetDock(b,Dock.Right);row.Children.Add(b);}
        var title=Label("▏ "+text,17);title.FontWeight=FontWeights.SemiBold;row.Children.Add(title);return row;
    }
    private UIElement PageTabs(IEnumerable<string> tabs,string selected,Action<string> select) {
        var row=new WrapPanel();foreach(string tab in tabs){var b=Act(tab,()=>select(tab));b.Style=(Style)FindResource("PlayerTab");b.Tag=tab==selected?"active":null;
            string? glyph=tab switch {"All"=>"\uE80A","Music"=>"\uE8D6","Videos" or "All Videos"=>"\uE714","Movies"=>"\uE8B2","TV Shows"=>"\uE7F4","Clips"=>"\uE768","Other"=>"\uE8EC","Songs"=>"\uE8D6","Albums"=>"\uE93C","Artists"=>"\uE77B","Genres"=>"\uE8EC","Folders"=>"\uE8B7",_=>null};
            if(glyph!=null) {
                var panel=new FrameworkElementFactory(typeof(StackPanel));panel.SetValue(StackPanel.OrientationProperty,Orientation.Horizontal);
                var icon=new FrameworkElementFactory(typeof(TextBlock));icon.SetValue(TextBlock.TextProperty,glyph);icon.SetValue(TextBlock.FontFamilyProperty,new FontFamily("Segoe MDL2 Assets"));icon.SetValue(TextBlock.FontSizeProperty,19d);icon.SetValue(FrameworkElement.WidthProperty,20d);icon.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);icon.SetValue(FrameworkElement.MarginProperty,new Thickness(0,0,12,0));panel.AppendChild(icon);
                var caption=new FrameworkElementFactory(typeof(TextBlock));caption.SetValue(TextBlock.TextProperty,tab);caption.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);panel.AppendChild(caption);
                b.ContentTemplate=new DataTemplate { VisualTree=panel };b.Padding=new Thickness(16,14,16,14);
            }
            row.Children.Add(b);}
        return new Border { BorderBrush=Ink("#1D3545"),BorderThickness=new Thickness(0,0,0,1),Child=row,Margin=new Thickness(0,8,0,5) };
    }
    private Image Art(ImageSource? source,double height) => new() { Source=source,Height=height,Stretch=Stretch.Uniform };
    private void PlaySet(IEnumerable<Track> source,Track? selected=null,bool random=false) {
        if(selected!=null){PlaySingle(selected);return;}
        var items=source.ToList();if(items.Count==0)return;explicitQueue.Clear();queue=items;SyncQueue();if(random){shuffle=true;UpdateModes();}
        PlayTrack(selected??(random?items[rng.Next(items.Count)]:items[0]));
    }
    private IEnumerable<Track> Sorted(IEnumerable<Track> list)=>mediaSort switch {"Title"=>list.OrderBy(t=>t.DisplayTitle),"Duration"=>list.OrderByDescending(t=>t.DurationSeconds),_=>list.OrderByDescending(t=>t.AddedUtc)};
    private ComboBox Choices(IEnumerable<string> values,string selected,Action<string> change,double width=145) {
        var c=new ComboBox{ItemsSource=values.ToArray(),SelectedItem=selected,Width=width,Margin=new Thickness(5),Padding=new Thickness(8),Foreground=Ink("#C2D8EB"),Background=Ink("#101F2A")};
        c.SelectionChanged+=(_,_)=>{if(c.SelectedItem is string value)change(value);};return c;
    }
    private void RestoreVideoCard()
    {
        if(detailVideoParent==null)return;
        detailVideoParent.Children.Remove(VideoCard);DashboardPanel.Children.Insert(0,VideoCard);detailVideoParent=null;
    }
    private bool BuildReferencePage()
    {
        if(view is not ("foryou" or "favorites" or "recent" or "watchlater" or "all" or "videos" or "playlist" or "playlists" or "player" or "settings"))return false;
        RestoreVideoCard();tableSpectrumIndicators.Clear();playbackTableRows.Clear();InfoPanel.Children.Clear();InfoPanel.Margin=new Thickness(0);
        if(view is "foryou" or "favorites" or "recent" or "watchlater")BuildLibraryCards();else if(view=="all")BuildMusicPage();else if(view=="videos")BuildVideosPage();
        else if(view is "playlists" or "playlist")BuildPlaylistWorkspace();
        else if(view=="player")BuildVideoDetail();else BuildSettingsWorkspace();
        UpdateContextRail();return true;
    }
    private UIElement Featured(Track? t,bool video) => BuildFeaturedHero(t,video);
    private void BuildMusicPage()
    {
        var audio=tracks.Where(t=>!t.IsVideo).ToList();
        InfoPanel.Children.Add(Featured(audio.OrderByDescending(t=>t.LastPlayedUtc).FirstOrDefault(),false));
        InfoPanel.Children.Add(PageTabs(new[]{"Songs","Albums","Artists","Genres","Folders"},musicTab,s=>{musicTab=s;musicGroup=null;BuildRichPage();}));
        if(musicTab=="Songs") {
            InfoPanel.Children.Add(SectionTitle("Albums",()=>{musicTab="Albums";BuildRichPage();}));
            InfoPanel.Children.Add(CollectionGrid(audio.GroupBy(t=>t.AlbumLabel).Take(5),"Albums",5));
            var header=new DockPanel();var sort=Choices(new[]{"Recently Added","Title","Duration"},mediaSort,s=>{mediaSort=s;BuildRichPage();});DockPanel.SetDock(sort,Dock.Right);header.Children.Add(sort);header.Children.Add(SectionTitle("Songs"));InfoPanel.Children.Add(header);
            InfoPanel.Children.Add(MediaTable(Sorted(audio),false));
        }else {
            string Key(Track t)=>musicTab switch {"Artists"=>t.ArtistLabel,"Genres"=>string.IsNullOrEmpty(t.Genre)?"Unspecified genre":t.Genre,"Folders"=>t.Collection,_=>t.AlbumLabel};
            if(musicGroup==null){InfoPanel.Children.Add(SectionTitle(musicTab));InfoPanel.Children.Add(CollectionGrid(audio.GroupBy(Key),musicTab,4));}
            else {InfoPanel.Children.Add(Act("← All "+musicTab,()=>{musicGroup=null;BuildRichPage();}));InfoPanel.Children.Add(SectionTitle(musicGroup));InfoPanel.Children.Add(MediaTable(Sorted(audio.Where(t=>Key(t)==musicGroup)),false));}
        }
        if(audio.Count==0)InfoPanel.Children.Add(Box(Label("No music imported yet. Use + Import to add your files.",14,"#8FAFC8")));
    }
    private UIElement CollectionGrid(IEnumerable<IGrouping<string,Track>> groups,string tab,int columns)
    {
        var grid=new UniformGrid { Columns=columns };var usedArt=new HashSet<string>();
        var items = groups.ToList();
        string key = "collections:" + tab;
        const int pageSize = 24;
        int page = Math.Clamp(tablePages.GetValueOrDefault(key), 0, Math.Max(0, (items.Count - 1) / pageSize));
        foreach(var group in items.Skip(page * pageSize).Take(pageSize)) {
            var image=TrackArt(group.First());if(image is BitmapImage bitmap&&bitmap.UriSource!=null&&!usedArt.Add(bitmap.UriSource.ToString()))image=IdentityArt(group.Key,"♫");
            var content=new StackPanel();content.Children.Add(Art(image,132));
            var title=Label(group.Key,12);title.TextWrapping=TextWrapping.NoWrap;title.Margin=new Thickness(6,8,6,5);content.Children.Add(title);
            var artistLabel=Label(group.First().ArtistLabel,11,"#8BADC8");artistLabel.Margin=new Thickness(6,0,6,5);artistLabel.TextWrapping=TextWrapping.NoWrap;content.Children.Add(artistLabel);
            var meta=Label($"{group.Count()} tracks  ·  {Format(TimeSpan.FromSeconds(group.Sum(t=>t.DurationSeconds)))}",10,"#8BADC8");meta.Margin=new Thickness(6,0,6,8);content.Children.Add(meta);
            var b=new Button{Content=content,Padding=new Thickness(0),Margin=new Thickness(0,0,10,10),HorizontalContentAlignment=HorizontalAlignment.Stretch,BorderThickness=new Thickness(1)};
            b.Click+=(_,_)=>{musicTab=tab;musicGroup=group.Key;BuildRichPage();};grid.Children.Add(FavoriteCard(b,group));
        }
        return PagedContent(grid, items.Count, pageSize, key, page);
    }
    private void BuildVideosPage()
    {
        var videos=tracks.Where(t=>t.IsVideo).ToList();InfoPanel.Children.Add(Featured(videos.OrderByDescending(t=>t.AddedUtc).FirstOrDefault(),true));
        InfoPanel.Children.Add(PageTabs(new[]{"All Videos","Movies","TV Shows","Clips","Other"},videoFilter,s=>{videoFilter=s;BuildRichPage();}));
        var toolbar=new DockPanel();var mode=DisplayModeControl("videos");DockPanel.SetDock(mode,Dock.Right);toolbar.Children.Add(mode);
        var sort=Choices(new[]{"Recently Added","Title","Duration"},mediaSort,s=>{mediaSort=s;BuildRichPage();});DockPanel.SetDock(sort,Dock.Right);toolbar.Children.Add(sort);toolbar.Children.Add(Label("YOUR VIDEO LIBRARY",10,"#7FA6C2"));InfoPanel.Children.Add(toolbar);
        var filtered=Sorted(videos.Where(t=>videoFilter=="All Videos"||t.VideoCategory==videoFilter)).ToList();
        if(IsListMode("videos"))InfoPanel.Children.Add(MediaTable(filtered,false));
        else if(videoFilter!="All Videos"){InfoPanel.Children.Add(SectionTitle(videoFilter));InfoPanel.Children.Add(VideoGrid(filtered));}
        else {
            var recent=filtered.Take(4).ToHashSet();
            InfoPanel.Children.Add(SectionTitle("Recently Added",()=>{SetListMode("videos",true);BuildRichPage();}));InfoPanel.Children.Add(VideoGrid(recent));
            foreach(string category in new[]{"Movies","TV Shows","Clips","Other"}) {
                var items=filtered.Where(t=>t.VideoCategory==category&&!recent.Contains(t)).ToList();if(items.Count==0)continue;
                InfoPanel.Children.Add(SectionTitle(category,()=>{videoFilter=category;BuildRichPage();}));InfoPanel.Children.Add(VideoGrid(items.Take(4)));
            }
        }
        if(filtered.Count==0)InfoPanel.Children.Add(Box(Label("No videos in this category. Import a file or choose a category from its ••• menu.",14,"#91ADC5")));
    }
    private UIElement VideoGrid(IEnumerable<Track> source)
    {
        var items=source.ToList();string key="videos:"+videoFilter;
        int page=Math.Clamp(tablePages.GetValueOrDefault(key),0,Math.Max(0,(items.Count-1)/24));
        var grid=new WrapPanel();foreach(var t in items.Skip(page*24).Take(24)) {
            var artwork=TrackArt(t);double ratio=artwork!=null&&artwork.Height>0?artwork.Width/artwork.Height:16d/9;
            double cardWidth=Math.Clamp(180*ratio,150,320);
            var content=new StackPanel{Width=cardWidth};var picture=new Grid{Height=180};picture.Children.Add(Art(artwork,180));
            var duration=new Border{Background=Ink("#DD07101A"),CornerRadius=new CornerRadius(4),Padding=new Thickness(5,2,5,2),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(5),Child=Label(t.LengthLabel,10)};picture.Children.Add(duration);
            var play=Act("",()=>PlaySet(tracks.Where(x=>x.IsVideo),t));play.Content=picture;play.Padding=new Thickness(0);play.Margin=new Thickness(0);content.Children.Add(play);
            var row=new DockPanel();var heart=FavoriteButton(new[]{t});DockPanel.SetDock(heart,Dock.Right);row.Children.Add(heart);var menu=MediaMenuButton(t);DockPanel.SetDock(menu,Dock.Right);row.Children.Add(menu);var title=Label(t.DisplayTitle,12);title.TextWrapping=TextWrapping.NoWrap;row.Children.Add(title);content.Children.Add(row);content.Children.Add(Label($"{t.Format}  ·  {t.VideoCategory}",10,"#82A7C8"));
            grid.Children.Add(new Border{Child=content,Margin=new Thickness(0,0,10,12)});
        }return PagedContent(grid,items.Count,24,key,page);
    }
    private UIElement MediaTable(IEnumerable<Track> source,bool playlist) => BuildReferenceTable(source,playlist);
    private Button MediaMenuButton(Track t,bool playlist=false,UIElement? placementTarget=null)
    {
        var button=Act("•••",()=>{});button.Style=(Style)FindResource("MediaMoreAction");button.ToolTip="Media options";button.Width=30;button.Height=30;button.Padding=new Thickness(0);button.VerticalAlignment=VerticalAlignment.Center;button.Click+=(_,_)=>{
            var menu=CreateMediaMenu(placementTarget??button);AddMenu(menu,t.IsVideo?"Play":"Play last music",()=>{if(t.IsVideo)PlaySet(tracks.Where(x=>x.IsVideo),t);else PlayLastMusic();});
            AddMenu(menu,t.IsFavorite?"Remove from favorites":"Add to favorites",()=>{t.IsFavorite=!t.IsFavorite;Save();RefreshView();});
            AddMenu(menu,"Add to queue",()=>{Enqueue(t);});
            var add=new MenuItem{Header="Add to playlist",Icon=MenuGlyph("\uE8F1")};foreach(var p in playlists){var item=new MenuItem{Header=p.Name,Icon=MenuGlyph("\uE8F1")};item.Click+=(_,_)=>{PlaylistOperations.Add(p,new[]{t});Save();RefreshView();};add.Items.Add(item);}menu.Items.Add(add);
            AddMenu(menu,"New playlist with this media",()=>{var result=PlaylistDialog.Edit(this);if(result==null)return;var p=new MusicPlaylist{Name=result.Value.Name,Description=result.Value.Description};PlaylistOperations.Add(p,new[]{t});playlists.Add(p);Save();OpenPlaylist(p);});
            if(t.IsVideo){var category=new MenuItem{Header="Category",Icon=MenuGlyph("\uE8EC")};foreach(string value in new[]{"Movies","TV Shows","Clips","Other"}){var item=new MenuItem{Header=value,IsCheckable=true,IsChecked=t.VideoCategory==value};item.Click+=(_,_)=>{t.VideoCategory=value;Save();RefreshView();};category.Items.Add(item);}menu.Items.Add(category);}
            if(playlist&&selectedPlaylist!=null){var p=selectedPlaylist;AddMenu(menu,"Move up",()=>{PlaylistOperations.Move(p,t.Path,-1);Save();RefreshView();});AddMenu(menu,"Move down",()=>{PlaylistOperations.Move(p,t.Path,1);Save();RefreshView();});AddMenu(menu,"Remove from playlist",()=>{p.TrackPaths.RemoveAll(path=>path==t.Path);Save();RefreshView();});}
            menu.IsOpen=true;
        };return button;
    }
    private void OpenPlaylist(MusicPlaylist p){if(!ReferenceEquals(selectedPlaylist,p))playlistMediaTab="All";selectedPlaylist=p;PlaylistList.SelectedItem=p;view="playlist";RefreshView();}
    private void BuildPlaylistWorkspace()
    {
        selectedPlaylist??=playlists.FirstOrDefault();var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(180)});grid.ColumnDefinitions.Add(new ColumnDefinition());
        var side=new StackPanel();var headingRow=new DockPanel{Margin=new Thickness(3,3,3,12)};var headingIcon=Label("⇥",13,"#77ACC5");DockPanel.SetDock(headingIcon,Dock.Right);headingRow.Children.Add(headingIcon);var heading=Label("My Playlists",15);heading.FontWeight=FontWeights.SemiBold;headingRow.Children.Add(heading);side.Children.Add(headingRow);
        var create=Act("＋ New Playlist",()=>NewPlaylist_Click(this,new()));create.BorderThickness=new Thickness(1);create.BorderBrush=Ink("#1FCBDF");create.Height=30;create.Padding=new Thickness(0);create.Margin=new Thickness(2,0,2,14);create.HorizontalContentAlignment=HorizontalAlignment.Center;side.Children.Add(create);
        foreach(var p in playlists) {
            bool active=ReferenceEquals(p,selectedPlaylist);
            var row=new Grid();row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(24)});
            var first=p.TrackPaths.Select(path=>tracks.FirstOrDefault(t=>t.Path.Equals(path,StringComparison.OrdinalIgnoreCase))).FirstOrDefault(t=>t!=null);
            var inner=new DockPanel();var picture=new Border{Width=47,Height=51,CornerRadius=new CornerRadius(7),BorderThickness=new Thickness(1),BorderBrush=Ink(active?"#29DCEB":"#345066"),Margin=new Thickness(0,0,9,0),Child=new Image{Source=PlaylistArt(p,first),Stretch=first!=null&&TrackArt(first) is BitmapSource?Stretch.Uniform:Stretch.UniformToFill}};picture.ClipToBounds=true;picture.SizeChanged+=RoundedPanel_SizeChanged;if(first==null||TrackArt(first) is not BitmapSource)BindArtwork(picture.Child,Image.SourceProperty,"playlist:"+p.Id);inner.Children.Add(picture);
            var copy=new StackPanel{VerticalAlignment=VerticalAlignment.Center};var name=Label(p.Name,11);name.TextWrapping=TextWrapping.NoWrap;copy.Children.Add(name);var count=Label($"{p.TrackPaths.Count} tracks",10,"#81A6C1");count.Margin=new Thickness(0,6,0,0);copy.Children.Add(count);inner.Children.Add(copy);
            var choose=Act("",()=>OpenPlaylist(p));choose.Content=inner;choose.ToolTip=p.Name;choose.Padding=new Thickness(5,4,0,4);choose.Margin=new Thickness(0);choose.HorizontalContentAlignment=HorizontalAlignment.Stretch;row.Children.Add(choose);
            var more=Act(active?"•":"•••",()=>{});more.Padding=new Thickness(0);more.Margin=new Thickness(0);more.ToolTip="Playlist actions";more.Click+=(_,_)=>{var menu=CreateMediaMenu(more);AddMenu(menu,"Play playlist",()=>{OpenPlaylist(p);PlaySet(p.TrackPaths.Select(path=>tracks.FirstOrDefault(t=>t.Path.Equals(path,StringComparison.OrdinalIgnoreCase))).OfType<Track>());});AddMenu(menu,"Edit playlist",()=>{OpenPlaylist(p);EditPlaylist_Click(this,new());});AddMenu(menu,"Add media",()=>{OpenPlaylist(p);PlaylistAddMedia_Click(this,new());});menu.IsOpen=true;};Grid.SetColumn(more,1);row.Children.Add(more);
            side.Children.Add(new Border{Child=row,CornerRadius=new CornerRadius(9),Background=active?Ink("#112534"):Brushes.Transparent,BorderBrush=Ink("#26DDEA"),BorderThickness=new Thickness(active?2:0,0,0,0),Margin=new Thickness(0,0,0,8)});
        }
        var left=Box(side,new Thickness(0,0,12,0));left.Padding=new Thickness(9);left.Background=new LinearGradientBrush(Color.FromRgb(5,15,23),Color.FromRgb(8,20,30),90);left.MinHeight=710;grid.Children.Add(left);
        var content=new StackPanel();Grid.SetColumn(content,1);grid.Children.Add(content);InfoPanel.Children.Add(grid);
        if(selectedPlaylist==null){content.Children.Add(BuildLibraryArtwork("playlists","My Playlists","Create your first playlist, then add music and videos from your library."));return;}
        var selected=selectedPlaylist;var items=selected.TrackPaths.Select(path=>tracks.FirstOrDefault(t=>t.Path.Equals(path,StringComparison.OrdinalIgnoreCase))).OfType<Track>().ToList();
        content.Children.Add(BuildPlaylistHero(selected,items));
        content.Children.Add(PageTabs(new[]{"All","Music","Videos"},playlistMediaTab,tab=>{playlistMediaTab=tab;BuildRichPage();}));
        var filtered=items.Where(t=>playlistMediaTab=="All"||t.IsVideo==(playlistMediaTab=="Videos")).ToList();
        var toolbar=new DockPanel{Margin=new Thickness(0,8,0,8)};var modes=DisplayModeControl("playlist");DockPanel.SetDock(modes,Dock.Right);toolbar.Children.Add(modes);toolbar.Children.Add(CountBadge($"{filtered.Count} items"));content.Children.Add(toolbar);
        content.Children.Add(IsListMode("playlist")?MediaTable(filtered,true):MediaCards(filtered,true));
    }
    private void BuildVideoDetail()
    {
        var t=current??presentedTrack;
        DashboardPanel.Children.Remove(VideoCard);detailVideoParent=new StackPanel();detailVideoParent.Children.Add(VideoCard);InfoPanel.Children.Add(detailVideoParent);UpdateVideoSize();
        if(t==null)return;
        var summary=new Grid();summary.ColumnDefinitions.Add(new ColumnDefinition());summary.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        var information=new StackPanel{Margin=new Thickness(0,0,18,0)};
        var title=Label(t.DisplayTitle,22,"#EEF5FC");title.FontWeight=FontWeights.SemiBold;title.TextWrapping=TextWrapping.NoWrap;title.ToolTip=t.DisplayTitle;information.Children.Add(title);
        var badges=new WrapPanel{Margin=new Thickness(0,12,0,0)};
        foreach(string value in new[]{t.Format,t.LengthLabel,$"{VideoSurface.NaturalVideoWidth} × {VideoSurface.NaturalVideoHeight}"}){
            var badge=new Border{Background=Ink("#60223B50"),BorderBrush=Ink("#4050768A"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(6),Padding=new Thickness(9,4,9,4),Margin=new Thickness(0,0,8,0),Child=Label(value,11,"#A8C8DF")};badges.Children.Add(badge);
        }
        information.Children.Add(badges);summary.Children.Add(information);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(actions,1);
        var favorite=HeroAction(t.IsFavorite?"\uEB52":"\uEB51",t.IsFavorite?"Saved":"Favorite",()=>{t.IsFavorite=!t.IsFavorite;Save();RefreshView();UpdateFavoriteIcons();RefreshRecommendations();},height:40);
        favorite.ToolTip=t.IsFavorite?"Remove from favorites":"Add to favorites";favorite.Foreground=Ink(t.IsFavorite?"#36E2EB":"#BED6E7");favorite.Background=Ink(t.IsFavorite?"#90203E4F":"#700D202D");actions.Children.Add(favorite);
        var more=MediaMenuButton(t);more.Width=40;more.Height=40;more.Background=Ink("#700D202D");more.Margin=new Thickness(0);actions.Children.Add(more);summary.Children.Add(actions);
        var summaryCard=Box(summary,new Thickness(0,14,0,0));summaryCard.Padding=new Thickness(18);InfoPanel.Children.Add(summaryCard);
        var location=new Grid();location.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(42)});location.ColumnDefinitions.Add(new ColumnDefinition());
        location.Children.Add(new TextBlock{Text="\uE8B7",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=24,Foreground=Ink("#6DC8DD"),VerticalAlignment=VerticalAlignment.Center});
        var description=new StackPanel();Grid.SetColumn(description,1);description.Children.Add(Label(t.Collection,14,"#D1E3F1"));var file=Label(t.FileName,12,"#93B3CD");file.Margin=new Thickness(0,5,0,0);file.TextWrapping=TextWrapping.NoWrap;file.ToolTip=t.FileName;description.Children.Add(file);var path=Label(t.Folder,11,"#698DA9");path.Margin=new Thickness(0,9,0,0);path.TextWrapping=TextWrapping.NoWrap;path.ToolTip=t.Folder;description.Children.Add(path);location.Children.Add(description);InfoPanel.Children.Add(Box(location,new Thickness(0,10,0,0)));

    }
    private void UpdateContextRail()
    {
        detailQueueRows.Clear();
        if(contextualRail!=null){RightPanels.Children.Remove(contextualRail);contextualRail=null;}
        if(relatedRail!=null){RightPanels.Children.Remove(relatedRail);relatedRail=null;}
        bool detail=view=="player";QueuePanelCard.Visibility=NowPanelCard.Visibility=detail?Visibility.Collapsed:Visibility.Visible;
        FormatsPanelCard.Visibility=Visibility.Collapsed;
        if(view is not ("all" or "player")){UpdateRightPanelHeights();return;}
        var stack=new StackPanel();
        if(detail&&current!=null){
            stack.Children.Add(SectionTitle("Queue"));
            foreach(var track in queue){
                var row=new DockPanel();var status=Label("",10,"#38DFE9");status.Margin=new Thickness(8,0,0,0);DockPanel.SetDock(status,Dock.Right);row.Children.Add(status);
                var art=Art(TrackArt(track),42);art.Width=48;art.Margin=new Thickness(0,0,10,0);row.Children.Add(art);
                var title=Label(track.DisplayTitle,12);title.TextWrapping=TextWrapping.NoWrap;title.ToolTip=track.DisplayTitle;row.Children.Add(title);
                var b=Act("",()=>PlayTrack(track));b.Content=row;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Padding=new Thickness(10,8,10,8);b.Margin=new Thickness(0,0,0,6);b.BorderThickness=new Thickness(1);b.Tag=track;
                detailQueueRows.Add((track,b,status));stack.Children.Add(b);
            }
            UpdateDetailQueueMarkers();
            contextualRail=Box(stack);contextualRail.MinHeight=465;RightPanels.Children.Add(contextualRail);stack=new StackPanel();
        }
        stack.Children.Add(SectionTitle(detail?"Related Videos":"Related Tracks",()=>SelectView(detail?"videos":"foryou")));
        var source=tracks.Where(t=>t.IsVideo==detail&&!ReferenceEquals(t,current));
        foreach(var t in RecommendationEngine.Rank(source,current,4)){var row=new DockPanel();var plus=Act("＋",()=>{Enqueue(t);});DockPanel.SetDock(plus,Dock.Right);row.Children.Add(plus);var image=Art(TrackArt(t),40);image.Width=48;image.Margin=new Thickness(0,0,8,0);row.Children.Add(image);var title=Label(t.DisplayTitle,11);title.TextWrapping=TextWrapping.NoWrap;row.Children.Add(title);var b=Act("",()=>PlaySet(source,t));b.Content=row;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Padding=new Thickness(3,8,3,8);stack.Children.Add(b);}
        relatedRail=Box(stack,new Thickness(0,9,0,0));RightPanels.Children.Add(relatedRail);UpdateRightPanelHeights();
    }
    private void BackToVideos_Click(object sender,RoutedEventArgs e)=>SelectView("videos");
}











