using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace VoidAudio;

public partial class MainWindow
{
    private Window? fullscreenVideoWindow;
    private Grid? fullscreenVideoHost;
    private readonly Dictionary<string, TextBlock> navigationCounts = new();

    private void InitializeShell()
    {
        InitializeWindowBounds();InitializeMediaKeys();BuildNavigation(NavigationPanel);
        Loaded += (_, _) => { UpdateNavigationDetails(); HighlightNavigation(this); };
        UpdateNavigationDetails();
        HighlightNavigation(this);
        VideoSurface.MouseLeftButtonDown += (_, e) => {
            if (e.ClickCount == 2) { VideoFullscreen_Click(this, new RoutedEventArgs()); e.Handled = true; }
        };
        Closing += (_, _) => {ExitVideoFullscreen();miniPlayerWindow?.Close();};
    }

    private void VideoCard_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RoundedPanel_SizeChanged(sender, e);
        if (e.WidthChanged) UpdateVideoSize();
    }

    private void UpdateVideoSize()
    {
        if (VideoCard == null || VideoSurface == null) return;
        double aspect = IsVideo && VideoSurface.NaturalVideoWidth > 0 && VideoSurface.NaturalVideoHeight > 0
            ? (double)VideoSurface.NaturalVideoWidth / VideoSurface.NaturalVideoHeight : 16d / 9;
        // Bound tall/portrait videos to a comfortable viewport; Uniform preserves the entire frame.
        VideoCard.Height = IsVideo ? Math.Clamp(Math.Max(1, VideoCard.ActualWidth - 2) / aspect, 240, 520) + 62 : 310;
    }

    private void VideoFullscreen_Click(object sender, RoutedEventArgs e)
    {
        if (fullscreenVideoWindow != null) { ExitVideoFullscreen(); return; }
        if(current==null)return;
        EnterVideoFullscreen();
    }

    private void EnterVideoFullscreen() => OpenDetachedPlayer(true);

    private void ExitVideoFullscreen() => fullscreenVideoWindow?.Close();

    private bool navigationExpanded;
    private readonly List<Button> navigationButtons = new();
    private void ApplyNavigationState(bool expanded)
    {
        navigationExpanded = expanded;
        NavigationPanel.Visibility = Visibility.Visible;
        NavColumn.Width = new GridLength(expanded ? 245 : 76);
        NavigationPanel.Padding = new Thickness(expanded ? 14 : 7);
        NavigationBrand.Margin = new Thickness(0,10,0,26);
        foreach(var element in new FrameworkElement[]{NavigationBrandText,NavigationLibraryLabel})
            element.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
        foreach(var b in navigationButtons) {
            b.Padding = expanded ? new Thickness(16,0,12,0) : new Thickness(0);
            if(b.Content is Grid row) {
                row.ColumnDefinitions[0].Width=expanded?new GridLength(32):new GridLength(1,GridUnitType.Star);
                row.ColumnDefinitions[1].Width=expanded?new GridLength(1,GridUnitType.Star):new GridLength(0);
                row.ColumnDefinitions[2].Width=expanded?GridLength.Auto:new GridLength(0);
                foreach(FrameworkElement item in row.Children) {
                    if(Grid.GetColumn(item)>0)item.Visibility=expanded?Visibility.Visible:Visibility.Collapsed;
                    else item.HorizontalAlignment=expanded?HorizontalAlignment.Left:HorizontalAlignment.Center;
                }
            }
        }
    }

    private void BuildNavigation(DependencyObject parent)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>()) {
            if (child is Button b && b.Style == FindResource("Nav")) {
                navigationButtons.Add(b);
                string page = b.Tag as string ?? "";
                (string label, string icon) = page switch {
                    "dashboard" => ("Dashboard", "\uE80F"), "videos" => ("Videos", "\uE714"),
                    "all" => ("Music", "\uE8D6"), "playlists" => ("Playlists", "\uE8F1"),
                    "formats" => ("Formats", "\uE7B8"), "settings" => ("Settings", "\uE713"),
                    "foryou" => ("For You", "\uE734"), "recent" => ("Recently Added", "\uE8F1"), "favorites" => ("Favorites", "\uEB51"),
                    "watchlater" => ("Watch Recently", "\uE81C"), "downloaded" => ("Downloaded", "\uE896"),
                    _ => (b.Content?.ToString() ?? "", "\uE8B7")
                };
                
                b.Height = 49; b.Padding = new Thickness(16, 0, 12, 0);
                b.Margin = new Thickness(0, 1, 0, 1); b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                var row = new Grid(); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
                row.ColumnDefinitions.Add(new ColumnDefinition()); row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.Children.Add(new TextBlock { Text = icon, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 21, VerticalAlignment = VerticalAlignment.Center });
                var name = new TextBlock { Text = label, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.NoWrap };
                Grid.SetColumn(name, 1); row.Children.Add(name);
                var count = new TextBlock { FontSize = 10, VerticalAlignment = VerticalAlignment.Center, Foreground = Ink("#819BB6"), Margin = new Thickness(6, 0, 0, 0) };
                Grid.SetColumn(count, 2); row.Children.Add(count); navigationCounts[page] = count;
                b.Content = row; b.ToolTip ??= label;
            }
            else BuildNavigation(child);
        }
    }

    private void UpdateNavigationDetails()
    {
        foreach (var (page, count) in navigationCounts) {
            count.Text = page switch {
                "foryou" => tracks.Count.ToString(), "recent" => Math.Min(30,tracks.Count).ToString(), "favorites" => tracks.Count(t => t.IsFavorite).ToString(),
                "watchlater" => Math.Min(30,tracks.Count(t => t.LastPlayedUtc != default)).ToString(), "downloaded" => tracks.Count.ToString(),
                _ => page == view ? "●" : ""
            };
            count.Foreground = Ink(page == view ? "#2CE4F2" : "#819BB6");
        }

    }
}





