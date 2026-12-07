using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using VoidAudio.Services;
using VoidAudio.Models;
using Track = VoidAudio.Models.Track;
using System.Windows.Media;
namespace VoidAudio;
public partial class MainWindow
{
    private string libraryMediaTab = "All";
    private bool extractingArtwork;
    private Task RefreshVideoArtworkAsync() => Dispatcher.InvokeAsync(RefreshVideoArtworkCoreAsync).Task.Unwrap();
    private async Task RefreshVideoArtworkCoreAsync()
    {
        if(extractingArtwork) return;
        extractingArtwork=true;
        try {
            var attempted=new HashSet<string>();
            var pendingRefresh=false;
            while(tracks.FirstOrDefault(t=>t.IsVideo&&!attempted.Contains(t.Path)) is {} track) {
                attempted.Add(track.Path);
                if(System.IO.File.Exists(VideoThumbnails.CachePath(track.Path)))continue;
                bool ready=await VideoThumbnails.EnsureAsync(track.Path);
                if(!IsLoaded) break;
                if (!ready) continue;
                pendingRefresh = true;
                if (current == track) UpdateVisualCover(track);
                if (view == "videos" && IsVisible && attempted.Count % 12 == 0)
                {
                    RefreshView();
                    pendingRefresh = false;
                }
            }
            if (pendingRefresh && !windowClosing && IsVisible && view is "videos" or "playlist" or "foryou" or "favorites" or "recent" or "watchlater")
                RefreshView();
        } finally { extractingArtwork=false; }
    }
    private void BuildLibraryCards()
    {
        var hero=BuildLibraryArtwork(view,view=="foryou"?"For You":view=="favorites"?"Favorites":view=="recent"?"Recently Added":"Watch Recently",view=="foryou"?"A personal selection shaped by your listening habits.":view=="favorites"?"Your favorite music and videos.":view=="recent"?"The newest additions to your universe.":"Your recently played music and videos.");
        InfoPanel.Children.Add(hero);
        InfoPanel.Children.Add(PageTabs(new[]{"All","Music","Videos"},libraryMediaTab,tab=>{libraryMediaTab=tab;BuildRichPage();}));
        var items=displayed.Where(t=>libraryMediaTab=="All"||t.IsVideo==(libraryMediaTab=="Videos")).ToList();
        var heroGrid=(Grid)((Border)hero).Child;
        var heroCopy=heroGrid.Children.OfType<StackPanel>().First();
        var heroActions=new WrapPanel { Margin=new Thickness(0,18,0,0) };
        heroActions.Children.Add(HeroAction("\uE768","Play all",()=>PlaySet(items),true,38));
        heroActions.Children.Add(HeroAction("\uE898","Add files",()=>AddFiles_Click(this,new()),false,38));
        heroActions.Children.Add(HeroAction("\uE8B7","Add folder",()=>AddFolder_Click(this,new()),false,38));
        heroCopy.Children.Add(heroActions);
        var modes=DisplayModeControl(view);((FrameworkElement)modes).Margin=new Thickness(0,10,0,10);InfoPanel.Children.Add(modes);
        InfoPanel.Children.Add(CountBadge($"{items.Count} items"));
        InfoPanel.Children.Add(IsListMode(view)?MediaTable(items,false):MediaCards(items));
        if(items.Count==0)InfoPanel.Children.Add(Box(Label(view=="recent"?"No media in this tab yet. Import files to get started.":view=="favorites"?"No favorites in this tab yet.":view=="foryou"?"Import music or videos to discover recommendations.":"Nothing played here yet. Play music or a video to see it here.",13,"#8FAFC8")));
    }

    private bool IsListMode(string page) => preferences.ListViews.TryGetValue(page,out bool list)?list:page=="playlist";
    private void SetListMode(string page,bool list) { preferences.ListViews[page]=list; Save(); }
    private UIElement DisplayModeControl(string page)
    {
        var row=new StackPanel { Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right };
        foreach(var (name,list,glyph) in new[]{("Grid view",false,"\uE80A"),("List view",true,"\uE8FD")}) {
            var button=Act("",()=>{SetListMode(page,list);BuildRichPage();});
            button.ToolTip=name;button.Tag=name;button.Width=38;button.Height=38;button.Padding=new Thickness(6);button.BorderThickness=new Thickness(1);
            button.Content=new TextBlock{Text=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=17};
            button.Background=IsListMode(page)==list?Ink("#153747"):Brushes.Transparent;
            System.Windows.Automation.AutomationProperties.SetName(button,name);row.Children.Add(button);
        }
        return row;
    }
    private UIElement MediaCards(IEnumerable<Track> source,bool playlist=false)
    {
        var items=source.ToList();
        var grid=new WrapPanel { Margin=new Thickness(0,12,0,0) };
        string key="cards:"+view+":"+(selectedPlaylist?.Id??"")+":"+libraryMediaTab;
        int page=Math.Clamp(tablePages.GetValueOrDefault(key),0,Math.Max(0,(items.Count-1)/24));
        foreach(var t in items.Skip(page*24).Take(24)) {
            var artwork=TrackArt(t);double ratio=artwork!=null&&artwork.Height>0?artwork.Width/artwork.Height:1;
            var content=new StackPanel{Width=Math.Clamp(180*ratio,150,320)};
            var play=Act("",()=>PlaySet(items,t));play.Content=Art(artwork,180);play.Padding=new Thickness(0);play.Margin=new Thickness(0);play.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            content.Children.Add(play);
            var row=new DockPanel { Margin=new Thickness(8,8,4,4) };
            var menu=MediaMenuButton(t,playlist);DockPanel.SetDock(menu,Dock.Right);row.Children.Add(menu);
            var title=Label(t.DisplayTitle,12);title.TextWrapping=TextWrapping.NoWrap;title.ToolTip=t.DisplayTitle;row.Children.Add(title);content.Children.Add(row);
            var meta=Label($"{t.Format} · {t.LengthLabel} · {t.ArtistLabel}",10,"#8FAFC8");meta.Margin=new Thickness(8,0,8,10);content.Children.Add(meta);
            var card=Box(content);card.Padding=new Thickness(0);card.Margin=new Thickness(0,0,12,12);grid.Children.Add(FavoriteCard(card,new[]{t}));
        }
        return PagedContent(grid,items.Count,24,key,page);
    }
}

