using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using VoidAudio.Models;
namespace VoidAudio;
public partial class MainWindow
{
    private bool IsVideo => current != null && IsVideoTrack(current);
    private static bool IsVideoTrack(Track t) => t.IsVideo;
    private void SetPosition(TimeSpan value)
    {
        if (!durationKnown) return;
        value = TimeSpan.FromSeconds(Math.Clamp(value.TotalSeconds, 0, SeekSlider.Maximum));
        if (IsVideo) VideoSurface.Position = value; else player.Position = value;
        playPositionLast = value;
    }
    private void Video_Opened(object sender, RoutedEventArgs e)
    {
        durationKnown = VideoSurface.NaturalDuration.HasTimeSpan;
        SeekSlider.Maximum = durationKnown ? Math.Max(1, VideoSurface.NaturalDuration.TimeSpan.TotalSeconds) : 1;
        DurationText.Text = durationKnown ? Format(VideoSurface.NaturalDuration.TimeSpan) : "00:00"; if(current != null && durationKnown) current.DurationSeconds = VideoSurface.NaturalDuration.TimeSpan.TotalSeconds;
        VideoSurface.Volume = VolumeSlider.Value;
        UpdateVideoSize();
        MediaPresentationOpened();
    }
    private void Video_Ended(object sender, RoutedEventArgs e) => OnEnded();
    private void Video_Failed(object sender, VoidAudio.Services.PlaybackErrorEventArgs e)
    {
        ExitVideoFullscreen();
        mediaFailed = true; playing = false; UpdatePlayIcon();
        MessageBox.Show(this, "" + e.ErrorException.Message, "Playback failed");
    }
    private void Navigate_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && b.Tag is string page) SelectView(page);
    }
    private void FavoriteCurrent_Click(object sender, RoutedEventArgs e)
    {
        var track=current??presentedTrack;if(track==null)return;
        track.IsFavorite = !track.IsFavorite; RefreshView(); Save();
    }
    private Button ArtCard(string title,string subtitle,string page,double width=double.NaN) => CategoryCard(title,subtitle,page,width);
    private void BuildDashboard()
    {
        var sidebar=new BitmapImage();sidebar.BeginInit();sidebar.UriSource=AssetUri("sidebar-background.png");sidebar.DecodePixelWidth=480;sidebar.CacheOption=BitmapCacheOption.OnLoad;sidebar.EndInit();sidebar.Freeze();
        NavigationPanel.Background=new ImageBrush(sidebar){Stretch=Stretch.UniformToFill,AlignmentX=AlignmentX.Center,AlignmentY=AlignmentY.Bottom,Opacity=.65};
        InitializeDashboardArtwork();
        foreach (var card in new[] { ("Movies", "Local videos", "videos"), ("Music", "Your collection", "all"), ("Playlists", "Made by you", "playlists"), ("Favorites", "Your saved tracks", "favorites"), ("Recent", "New discoveries", "recent") })
            CategoryCards.Children.Add(ArtCard(card.Item1, card.Item2, card.Item3));
        foreach(var canvas in new[]{WaveCanvas}){
            var initial=SpectrumCanvas();foreach(var child in initial.Children.OfType<Rectangle>().ToArray()){initial.Children.Remove(child);canvas.Children.Add(child);}
            canvas.ToolTip="Live spectrum of the current media";
        }
        SearchBox.SetValue(System.Windows.Automation.AutomationProperties.NameProperty, "Search media");
    }
    private void UpdatePageVisibility()
    {
        UpdateTabBackground();
        if(view!="player")RestoreVideoCard();
        HeroPlaybackModes.Visibility=Visibility.Visible;
        SearchHeader.Visibility=view=="player"?Visibility.Collapsed:Visibility.Visible;
        VideoPageHeader.Visibility=view=="player"?Visibility.Visible:Visibility.Collapsed;
        HighlightNavigation(this);
        bool info = view is "foryou" or "recent" or "watchlater" or "favorites" || (view is "formats" or "settings" or "playlists" or "categories" or "albums" or "all" or "videos" or "playlist" or "player") && string.IsNullOrWhiteSpace(SearchBox.Text);
        bool dashboard = view == "dashboard" && string.IsNullOrWhiteSpace(SearchBox.Text);
        DashboardPanel.Visibility = dashboard ? Visibility.Visible : Visibility.Collapsed;
        LibraryPanel.Visibility = !dashboard && !info ? Visibility.Visible : Visibility.Collapsed;
        InfoPanel.Visibility = info ? Visibility.Visible : Visibility.Collapsed;
        if (view == "videos") { PageTitle.Text = "Videos"; PageSubtitle.Text = "Your cinema, close to home. Double-click to play."; ListHeader.Text = "LOCAL VIDEOS"; }
        if (view == "recent") PageTitle.Text = "Recently Added";
        if (info) BuildInfoPage();
        if(!info || view is "formats" or "categories" or "albums") UpdateContextRail();
    }
    private void HighlightNavigation(DependencyObject parent)
    {
        foreach(var b in navigationButtons){
            bool active=b.Tag as string==view||(view=="player"&&b.Tag as string=="videos")||(view=="playlist"&&b.Tag as string=="playlists");
            b.Background=active?Ink("#73204153"):Brushes.Transparent;b.Foreground=Ink(active?"#32E7F4":"#AAC0DB");
            b.BorderThickness=new Thickness(active?1:0);b.BorderBrush=Ink("#573DD6E6");
        }
    }

    private void BuildInfoPage() => BuildRichPage();
}




