using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using VoidAudio.Models;
using VoidAudio.Services;
namespace VoidAudio;

public partial class MainWindow : Window
{
    private static readonly HashSet<string> Extensions = MediaFormats.All;
    private readonly ObservableCollection<Track> tracks = [];
    private readonly ObservableCollection<MusicPlaylist> playlists = [];
    private readonly MediaEngine player = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private readonly Random rng = new();
    private List<Track> queue = [];
    private readonly HashSet<Track> explicitQueue=new();
    private void Enqueue(Track t) { explicitQueue.Add(t);if(!queue.Contains(t)){queue.Add(t);SyncQueue();} }
    private void PlaySingle(Track t) { var pending=queue.Where(x=>explicitQueue.Contains(x)&&!ReferenceEquals(x,t)).ToList();explicitQueue.Remove(t);queue=[t,..pending];SyncQueue();PlayTrack(t); }
    private void PlayAllMusic()
    {
        var allMusic=tracks.Where(t=>!IsVideoTrack(t)).OrderByDescending(t=>t.AddedUtc).ThenBy(t=>t.DisplayTitle,StringComparer.OrdinalIgnoreCase).ToList();
        if(allMusic.Count==0)return;
        shuffle=false;UpdateModes();
        explicitQueue.Clear();queue=allMusic;SyncQueue();PlayTrack(queue[0]);
    }
    private void PlayLastMusic()
    {
        if(current is { IsVideo: false })
        {
            if(!playing){player.Play();playing=true;UpdatePlayIcon();}
            return;
        }

        var lastMusic=playbackHistory.FirstOrDefault(t=>!IsVideoTrack(t))
            ?? tracks.Where(t=>!IsVideoTrack(t)&&t.LastPlayedUtc!=default).OrderByDescending(t=>t.LastPlayedUtc).FirstOrDefault();
        if(lastMusic!=null)PlayTrack(lastMusic,false);
    }
    private List<Track> displayed = [];
    private readonly ObservableCollection<Track> queueItems = [];
    private MusicPlaylist? selectedPlaylist;
    private string view = "dashboard";
    private Track? current;
    private bool playing, shuffle, seeking, durationKnown, mediaFailed, completedOrSkipped;
    private float playbackRate=1f;
    private int repeatMode; // 0 off, 1 queue, 2 track
    private TimeSpan playPositionLast;
    private double listenedThisSession;
    private readonly Stack<Track> playbackHistory = new();

    public MainWindow()
    {
        var startupWatch=System.Diagnostics.Stopwatch.StartNew();
        void MarkStartup(string stage){if(Environment.GetEnvironmentVariable("VOID_PROFILE")=="1")Console.WriteLine($"STARTUP {stage}: {startupWatch.Elapsed.TotalMilliseconds:0.0} ms");startupWatch.Restart();}
        InitializeComponent();MarkStartup("XAML");
        var state = LibraryStore.Load();MarkStartup("library load");
        var stats = (state.TrackStats ?? []).GroupBy(t => t.Path, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        foreach (var path in (state.Tracks ?? []).Concat(stats.Keys).Distinct(StringComparer.OrdinalIgnoreCase))
            if (Extensions.Contains(Path.GetExtension(path))) tracks.Add(stats.TryGetValue(path, out var t) ? t : new Track { Path = path });
        foreach (var p in state.Playlists ?? []) playlists.Add(p);
        MarkStartup("library objects");PlaylistList.ItemsSource = playlists;
        QueueList.ItemsSource = queueItems;
        recommendationsEnabled = state.RecommendationsEnabled; shuffle = state.Shuffle;
        repeatMode = Math.Clamp(state.RepeatMode, 0, 2);
        VolumeSlider.Value = Math.Clamp(state.Volume, 0, 1);
        player.Volume = VolumeSlider.Value;
        player.MediaOpened += (_, _) => Dispatcher.Invoke(() =>
        {
            durationKnown = player.NaturalDuration.HasTimeSpan;
            SeekSlider.Maximum = durationKnown ? Math.Max(1, player.NaturalDuration.TimeSpan.TotalSeconds) : 1;
            DurationText.Text = durationKnown ? Format(player.NaturalDuration.TimeSpan) : "00:00";
            if (current != null && durationKnown) current.DurationSeconds = player.NaturalDuration.TimeSpan.TotalSeconds;
            ApplyGlobalVolume(); MediaPresentationOpened();
        });
        player.MediaEnded += (_, _) => Dispatcher.Invoke(OnEnded);
        player.MediaFailed += (_, e) => Dispatcher.Invoke(() =>
        {
            mediaFailed = true; playing = false; UpdatePlayIcon();
            MessageBox.Show(this, e.ErrorException?.Message ?? "Unsupported audio file", "Playback failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        });
        timer.Tick += (_, _) =>
        {
            if (current == null) return;
            var p = IsVideo ? VideoSurface.Position : player.Position;
            if (playing && !seeking && p > playPositionLast && (p - playPositionLast).TotalSeconds < 2.0)
            {
                double delta = (p - playPositionLast).TotalSeconds;
                listenedThisSession += delta;
                current.PlayedSeconds += delta;
            }
            playPositionLast = p;
            if (!seeking) { SeekSlider.Value = Math.Clamp(p.TotalSeconds, 0, SeekSlider.Maximum); PositionText.Text = Format(p); }
            soundSpectrum.Synchronize(p.TotalSeconds,playing&&visualizerEnabled);
        };
        timer.Start();
        MarkStartup("wire events");BuildDashboard();MarkStartup("dashboard"); UpdateModes(); RefreshView();MarkStartup("refresh view"); ShowQueueTab(false); Loaded += (_, _) => HighlightNavigation(this);
        InitializePlayerPanels();MarkStartup("player panels"); InitializeShell();MarkStartup("shell"); InitializeSliderFeedback(); InitializePagePreferences(state);MarkStartup("preferences"); InitializeSmoothSpectrum(); InitializeTray();
        Loaded += async (_, _) => await RefreshVideoArtworkAsync();
        Closing += (_, _) => { Save(); timer.Stop(); soundSpectrum.Dispose(); player.Dispose(); VideoSurface.Dispose(); };
    }
    internal void OpenMediaArguments(IEnumerable<string> arguments)
    {
        var paths=arguments.Where(p=>File.Exists(p)&&Extensions.Contains(Path.GetExtension(p))).Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if(paths.Length==0)return;
        AddPaths(paths);
        PlaySet(paths.Select(p=>tracks.First(t=>string.Equals(t.Path,p,StringComparison.OrdinalIgnoreCase))));
    }
    private static string Format(TimeSpan t) => t.TotalHours >= 1 ? t.ToString(@"hh\:mm\:ss") : t.ToString(@"mm\:ss");
    private void Save()
    {
        try { LibraryStore.Save(new LibraryState { Tracks = tracks.Select(t => t.Path).ToList(), TrackStats = tracks.ToList(), Playlists = playlists.ToList(), Volume = VolumeSlider.Value, Shuffle = shuffle, RepeatMode = repeatMode, RecommendationsEnabled = recommendationsEnabled, Preferences = preferences }); }
        catch (Exception ex) { MessageBox.Show(this, "Could not save library: " + ex.Message, "VOID Audio", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
    private static IEnumerable<string> EnumerateFolder(string folder)
    {
        var stack = new Stack<string>(); stack.Push(folder);
        while (stack.Count > 0)
        {
            string dir = stack.Pop();
            string[] files;
            try { files = Directory.GetFiles(dir); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            foreach (var f in files) if (Extensions.Contains(Path.GetExtension(f))) yield return f;
            try { foreach (var sub in Directory.GetDirectories(dir)) if ((File.GetAttributes(sub) & FileAttributes.ReparsePoint) == 0) stack.Push(sub); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
    private void AddPaths(IEnumerable<string> paths)
    {
        var existing = tracks.Select(t => t.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var path in paths)
        {
            if (!File.Exists(path) || !Extensions.Contains(Path.GetExtension(path))) continue;
            string full = Path.GetFullPath(path);
            if (existing.Add(full)) { var imported=new Track { Path=full }; tracks.Add(imported); }
        }
        RefreshView(); Save(); _ = RefreshMetadataAsync(); _ = RefreshVideoArtworkAsync();
    }
    private List<Track> ResolveView() => view switch
    {
        "playlist" when selectedPlaylist != null => selectedPlaylist.TrackPaths.Select(path => tracks.FirstOrDefault(t => t.Path.Equals(path, StringComparison.OrdinalIgnoreCase))).OfType<Track>().ToList(),
        "foryou" => recommendationsEnabled ? RecommendationEngine.Rank(tracks, current).ToList() : tracks.OrderByDescending(t => t.AddedUtc).ToList(),
        "favorites" => tracks.Where(t => t.IsFavorite).ToList(),
        "watchlater" => tracks.Where(t=>t.LastPlayedUtc != default).OrderByDescending(t=>t.LastPlayedUtc).Take(30).ToList(),
        "downloaded" => tracks.Where(t=>File.Exists(t.Path)).ToList(),
        "albums" => tracks.OrderBy(t => t.Folder).ThenBy(t => t.Title).ToList(),
        "collection" when collectionFolder != null => tracks.Where(t=>t.Folder.Equals(collectionFolder,StringComparison.OrdinalIgnoreCase)).ToList(),
        "recent" => tracks.OrderByDescending(t => t.AddedUtc).Take(30).ToList(),
        "videos" => tracks.Where(IsVideoTrack).ToList(),
        "all" => tracks.Where(t => !IsVideoTrack(t)).ToList(),
        _ => tracks.ToList()
    };
    private void RefreshView()
    {
        UpdateNavigationDetails();
        var list = ResolveView();
        foreach (var t in tracks) t.RecommendationReason = "";
        if (view == "foryou" && recommendationsEnabled)
            foreach (var r in RecommendationEngine.Recommend(tracks,current)) r.Track.RecommendationReason = r.Reason;
        var text = SearchBox.Text?.Trim() ?? "";
        displayed = list.Where(t => text.Length == 0 || t.Title.Contains(text, StringComparison.OrdinalIgnoreCase) || t.Folder.Contains(text, StringComparison.OrdinalIgnoreCase)).ToList();
        TrackList.ItemsSource = null; TrackList.ItemsSource = displayed;
        (PageTitle.Text, PageSubtitle.Text, ListHeader.Text) = view switch
        {
            "playlist" when selectedPlaylist != null => (selectedPlaylist.Name, string.IsNullOrEmpty(selectedPlaylist.Description) ? "Your playlist. Your order." : selectedPlaylist.Description, "PLAYLIST TRACKS"),
            "foryou" => ("For You", "A personal selection shaped by your listening habits.", "RECOMMENDED"),
            "watchlater" => ("Watch Recently", "Your recently played music and videos.", "PLAYBACK HISTORY"),
            "downloaded" => ("Downloaded", "Imported media available on this device.", "LOCAL FILES"),
            "recent" => ("Recently Added", "The newest additions to your universe.", "NEW IN YOUR LIBRARY"),
            "favorites" => ("Favorites", "All your favorite tracks, together.", "LIKED TRACKS"),
            "albums" => ("Albums", "Browse your music organized by folder.", "ALBUM TRACKS"),
            _ => ("Your library", "Everything you love, all in one place.", "ALL TRACKS")
        };
        UpdatePageVisibility(); EmptyText.Visibility = displayed.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        CountText.Text = $"{displayed.Count} items"; PlaylistToolbar.Visibility = view == "playlist" ? Visibility.Visible : Visibility.Collapsed;
        RefreshAlbumCards();
        AddToPlaylistButton.Visibility = view == "playlist" ? Visibility.Collapsed : Visibility.Visible;
        RemoveButton.Content = view == "playlist" ? "−  Remove from playlist" : "−  Remove from library";
        UpdateFavoriteIcons();
    }
    private void RefreshAlbumCards() => RefreshRecommendations();
    private static string? FindCover(string folder)
    {
        foreach (var filename in new[] { "cover.jpg", "folder.jpg", "front.jpg", "cover.png", "folder.png" })
        {
            var path = System.IO.Path.Combine(folder, filename);
            if (File.Exists(path)) return path;
        }
        return null;
    }
    private void UpdateVisualCover(Track t)
    {
        UpdateNowPlayingImage(t);
        NowCoverPlaceholder.Visibility = Visibility.Collapsed;
    }
    private void SelectView(string page)
    {
        if(view!=page && page is "foryou" or "favorites" or "recent" or "watchlater") libraryMediaTab="All";
        if(view!=page && page is "playlists" or "playlist") playlistMediaTab="All";
        view = page;
        SearchBox.Clear();
        if (page != "playlist") { selectedPlaylist = null; PlaylistList.SelectedItem = null; }
        RefreshView(); MainScroll.ScrollToTop();
    }
    private void Albums_Click(object sender, RoutedEventArgs e) => SelectView("albums");
    private void Favorites_Click(object sender, RoutedEventArgs e) => SelectView("favorites");
    private void ToggleFavorite_Click(object sender, RoutedEventArgs e)
    {
        foreach (var t in TrackList.SelectedItems.OfType<Track>()) t.IsFavorite = !t.IsFavorite;
        RefreshView(); Save();
    }
    private void Settings_Click(object sender, RoutedEventArgs e) => SelectView("settings");
    private void AllMusic_Click(object sender, RoutedEventArgs e) => SelectView("all");
    private void ForYou_Click(object sender, RoutedEventArgs e) => SelectView("foryou");
    private void Recent_Click(object sender, RoutedEventArgs e) => SelectView("recent");
    private void PlaylistList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PlaylistList.SelectedItem is MusicPlaylist p) { if(!ReferenceEquals(selectedPlaylist,p))playlistMediaTab="All";selectedPlaylist = p; view = "playlist"; SearchBox.Clear(); RefreshView(); MainScroll.ScrollToTop(); }
    }
    private void NewPlaylist_Click(object sender, RoutedEventArgs e)
    {
        var details = PlaylistDialog.Edit(this); if (details == null) return;
        var p = new MusicPlaylist { Name = details.Value.Name, Description = details.Value.Description }; playlists.Add(p); PlaylistList.SelectedItem = p; Save();
    }
    private void RenamePlaylist_Click(object sender, RoutedEventArgs e) => EditPlaylist_Click(sender,e);
    private void DeletePlaylist_Click(object sender, RoutedEventArgs e)
    {
        if (PlaylistList.SelectedItem is not MusicPlaylist p) return;
        if (MessageBox.Show(this, $"Delete playlist '{p.Name}'? Songs stay in your library.", "Delete playlist", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        playlists.Remove(p); selectedPlaylist = null; view = "playlists"; RefreshView(); Save();
    }
    private void AddSelected_Click(object sender, RoutedEventArgs e)
    {
        var songs = TrackList.SelectedItems.OfType<Track>().ToArray();
        if (songs.Length == 0) { MessageBox.Show(this, "Select one or more songs first."); return; }
        if (playlists.Count == 0) { var details = PlaylistDialog.Edit(this); if(details == null) return; var fresh = new MusicPlaylist { Name = details.Value.Name, Description = details.Value.Description }; PlaylistOperations.Add(fresh,songs); playlists.Add(fresh); PlaylistList.SelectedItem = fresh; Save(); return; }
        var chooser = CreateMediaMenu(AddToPlaylistButton);
        foreach (var p in playlists)
        {
            var item = new MenuItem { Header = p.Name };
            item.Click += (_, _) => { PlaylistOperations.Add(p,songs); Save(); if (ReferenceEquals(selectedPlaylist, p)) RefreshView(); };
            chooser.Items.Add(item);
        }
        chooser.Items.Add(new Separator());
        var create = new MenuItem { Header = "＋ New playlist from selection" };
        create.Click += (_, _) => {
            var details = PlaylistDialog.Edit(this); if (details == null) return;
            var p = new MusicPlaylist { Name = details.Value.Name, Description = details.Value.Description };
            PlaylistOperations.Add(p,songs); playlists.Add(p); PlaylistList.SelectedItem=p; Save();
        };
        chooser.Items.Add(create);
        chooser.IsOpen = true;
    }
    private void RemoveSelected_Click(object sender, RoutedEventArgs e)
    {
        var selected = TrackList.SelectedItems.OfType<Track>().ToArray(); if (selected.Length == 0) return;
        if (view == "playlist" && selectedPlaylist != null)
            selectedPlaylist.TrackPaths.RemoveAll(path => selected.Any(t => t.Path.Equals(path, StringComparison.OrdinalIgnoreCase)));
        else
        {
            if (MessageBox.Show(this, $"Remove {selected.Length} song(s) from library? Original files will not be deleted.", "Remove songs", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            foreach (var t in selected) { tracks.Remove(t); foreach (var p in playlists) p.TrackPaths.RemoveAll(path => path.Equals(t.Path, StringComparison.OrdinalIgnoreCase)); }
            explicitQueue.RemoveWhere(t=>selected.Contains(t));queue.RemoveAll(t => selected.Contains(t)); SyncQueue();
        }
        RefreshView(); Save();
    }
    private void PlayTrack(Track t, bool rememberPrevious = true)
    {
        explicitQueue.Remove(t);
        if (!File.Exists(t.Path)) { MessageBox.Show(this, "Audio file is missing: " + t.Path); return; }
        if (rememberPrevious && current != null && !ReferenceEquals(current, t)) playbackHistory.Push(current);
        if (current != null && !ReferenceEquals(current, t) && !completedOrSkipped && listenedThisSession > 1 && listenedThisSession < Math.Min(30, Math.Max(8, current.DurationSeconds * .2))) current.SkipCount++;
        completedOrSkipped = false; listenedThisSession = 0; playPositionLast = TimeSpan.Zero;
        
        current = t; t.PlayCount++; t.LastPlayedUtc = DateTime.UtcNow;
        player.Close(); VideoSurface.Stop(); VideoSurface.Source = null; VideoSurface.Visibility = Visibility.Collapsed; durationKnown = false; mediaFailed = false;
        SeekSlider.Maximum = 1; SeekSlider.Value = 0; DurationText.Text = "00:00"; PositionText.Text = "00:00";
        try
        {
            if (IsVideoTrack(t)) { VideoSurface.Visibility = Visibility.Visible; VideoSurface.Source = new Uri(t.Path); VideoSurface.Play(); SelectView("player"); } else { player.Open(new Uri(t.Path, UriKind.Absolute)); player.Play(); if(view=="player")SelectView("all"); } ApplyGlobalVolume(); playing = true;if(visualizerEnabled)soundSpectrum.Open(t.Path);
            HeroTitle.Text = FooterTitle.Text = t.Title;
            HeroBackdrop.Visibility = IsVideo ? Visibility.Collapsed : Visibility.Visible; UpdateVideoSize();
            PresentTrack(t); RefreshDetachedContent();ShowTrackNotice(t.DisplayTitle); RefreshRecommendations();
            QueueList.SelectedItem = t;
            FooterSubtitle.Text = t.Collection;
            UpdatePlayIcon(); TrackList.SelectedItem = t; UpdateNavigationDetails(); if(view=="watchlater")RefreshView(); Save();
        }
        catch (Exception ex) { playing = false; UpdatePlayIcon(); MessageBox.Show(this, ex.Message, "Playback failed"); }
    }
    private void PrepareQueue(bool personalized = false)
    {
        explicitQueue.Clear();
        queue = personalized ? RecommendationEngine.Rank(tracks, current, tracks.Count).ToList() : displayed.ToList();
        
        SyncQueue();
    }
    private void SyncQueue()
    {
        var selected = QueueList.SelectedItem as Track;
        queueItems.Clear();
        foreach (var t in queue) queueItems.Add(t);
        QueueCountText.Text = $"{queue.Count} items"; QueueEmpty.Visibility = queue.Count == 0 && LyricsPane.Visibility != Visibility.Visible ? Visibility.Visible : Visibility.Collapsed; UpdateTaskbarToolbar();
        if (selected != null && queueItems.Contains(selected)) QueueList.SelectedItem = selected;
        UpdateQueueMarkers();ScheduleDurationProbe();if(view=="player")UpdateContextRail();
    }
    private void QueueList_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (QueueList.SelectedItem is Track t) PlayTrack(t);
    }
    private void QueueUp_Click(object sender, RoutedEventArgs e) => MoveQueue(-1);
    private void QueueDown_Click(object sender, RoutedEventArgs e) => MoveQueue(1);
    private void MoveQueue(int step)
    {
        if (QueueList.SelectedItem is not Track t) return;
        int i = queue.IndexOf(t), dest = i + step;
        if (i < 0 || dest < 0 || dest >= queue.Count) return;
        (queue[i], queue[dest]) = (queue[dest], queue[i]);
        SyncQueue(); QueueList.SelectedItem = t;
    }
    private void QueueRemove_Click(object sender, RoutedEventArgs e)
    {
        if (QueueList.SelectedItem is not Track t) return;
        explicitQueue.Remove(t);queue.Remove(t); SyncQueue();
    }
    private void SmartMix_Click(object sender, RoutedEventArgs e)
    {
        PrepareQueue(true); if (queue.Count > 0) PlayTrack(queue[0]);
        SelectView("foryou");
    }
    private void TrackList_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(TrackList, source) is not ListBoxItem) return;
        if (TrackList.SelectedItem is Track t) PlaySingle(t);
    }
    private void PlayPause_Click(object sender, RoutedEventArgs e)
    {
        if (current == null) { var chosen=QueueList.SelectedItem as Track ?? TrackList.SelectedItem as Track ?? queue.FirstOrDefault() ?? presentedTrack; if(chosen!=null) { if(queue.Count>0)PlayTrack(chosen);else PlaySingle(chosen); } return; }
        if (mediaFailed) { PlayTrack(current,false); return; }
        if (IsVideo) { if(playing) VideoSurface.Pause(); else VideoSurface.Play(); } else { if (playing) player.Pause(); else player.Play(); }
        playing = !playing; playPositionLast = IsVideo ? VideoSurface.Position : player.Position; UpdatePlayIcon();
    }
    private void UpdatePlayIcon() { UpdateTrayPlaybackButton(); RefreshAnimationTimer(); PlayButton.Content = HeroPlayButton.Content = playing ? "\uE769" : "\uE768"; UpdateFavoriteIcons();UpdateQueueMarkers();UpdatePlaybackTableRows(); }
    private void PlayNext(bool backwards = false, bool auto = false)
    {
        if (backwards && playbackHistory.Count > 0) { var prior = playbackHistory.Pop(); completedOrSkipped = true; PlayTrack(prior, false); return; }
        
        if (queue.Count == 0) return;
        var index = current == null ? -1 : queue.FindIndex(t => t.Path.Equals(current.Path, StringComparison.OrdinalIgnoreCase));
        int next;
        if (shuffle && !backwards)
        {
            if (queue.Count == 1) { if (auto && repeatMode == 0) { StopAtEnd(); return; } next = 0; }
            else
            {
                var pool = queue.Where(t => current == null || !t.Path.Equals(current.Path, StringComparison.OrdinalIgnoreCase)).ToArray();
                next = queue.IndexOf(pool[rng.Next(pool.Length)]);
            }
        }
        else
        {
            next = backwards ? (index <= 0 ? queue.Count - 1 : index - 1) : index + 1;
            if (next >= queue.Count) { if (auto && repeatMode == 0) { StopAtEnd(); return; } next = 0; }
        }
        completedOrSkipped = auto;
        PlayTrack(queue[next]);
    }
    private void StopAtEnd() { player.Stop(); VideoSurface.Stop(); playing = false; UpdatePlayIcon(); }
    private void OnEnded()
    {
        if (mediaFailed || current == null) return;
        completedOrSkipped = true;
        if (current.DurationSeconds > 0 && listenedThisSession >= current.DurationSeconds * .8) current.CompletionCount++;
        Save();
        if (repeatMode == 2) { SetPosition(TimeSpan.Zero); playPositionLast = TimeSpan.Zero; listenedThisSession = 0; current.PlayCount++; current.LastPlayedUtc = DateTime.UtcNow; if (IsVideo) VideoSurface.Play(); else player.Play(); Save(); return; }
        PlayNext(auto: true);
    }
    private void Previous_Click(object sender, RoutedEventArgs e)
    {
        if (current != null && (IsVideo ? VideoSurface.Position : player.Position).TotalSeconds > 3) { SetPosition(TimeSpan.Zero); playPositionLast = TimeSpan.Zero; }
        else PlayNext(backwards: true);
    }
    private void Next_Click(object sender, RoutedEventArgs e) => PlayNext();
    private void Shuffle_Click(object sender, RoutedEventArgs e) { shuffle = !shuffle; UpdateModes(); Save(); }
    private void Repeat_Click(object sender, RoutedEventArgs e) { repeatMode = (repeatMode + 1) % 3; UpdateModes(); Save(); }
    private void UpdateModes()
    {
        var accent = (Brush)new BrushConverter().ConvertFromString("#28E4F3")!;
        ShuffleButton.Foreground = shuffle ? accent : Brushes.White;
        RepeatButton.Content = repeatMode == 2 ? "\uE8ED" : "\uE8EE";
        RepeatButton.Foreground = repeatMode > 0 ? accent : Brushes.White;
        RepeatButton.ToolTip = repeatMode switch { 1 => "Repeat queue", 2 => "Repeat one", _ => "Repeat off" };
    }
    private void AddFiles_Click(object sender, RoutedEventArgs e)
    {
        var d = new OpenFileDialog { Multiselect = true, Filter = MediaFormats.Filter };
        if (d.ShowDialog(this) == true) AddPaths(d.FileNames);
    }
    private void AddFolder_Click(object sender, RoutedEventArgs e)
    {
        var d = new OpenFolderDialog { Title = "Choose music folder" };
        if (d.ShowDialog(this) == true) AddPaths(EnumerateFolder(d.FolderName));
    }
    private void Window_Drop(object sender, DragEventArgs e)
    {
        if(e.Data.GetData("VOID.QueueTrack") is Track moved){
            if(Within(e.OriginalSource as DependencyObject,QueueList)){
                var row=ItemsControl.ContainerFromElement(QueueList,e.OriginalSource as DependencyObject) as ListBoxItem;
                int destination=row?.DataContext is Track target?queue.IndexOf(target):queue.Count-1;
                MoveQueueTo(moved,destination);
            }
            e.Handled=true;return;
        }
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths) return;
        ImportDroppedFiles(paths,e.OriginalSource as DependencyObject);e.Handled=true;
    }
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) { if (TrackList != null && CountText != null) RefreshView(); }
    private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) { if (player != null) player.Volume = e.NewValue; if (VideoSurface != null) VideoSurface.Volume = e.NewValue; UpdateVolumeLabel(); }
    private void SeekSlider_MouseDown(object sender, MouseButtonEventArgs e) => seeking = true;
    private void SeekSlider_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (seeking && current != null && durationKnown) SetPosition(TimeSpan.FromSeconds(SeekSlider.Value));
        playPositionLast = IsVideo ? VideoSurface.Position : player.Position; seeking = false;
    }
    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if(e.Key==Key.Escape&&miniPlayerWindow!=null){miniPlayerWindow.Close();e.Handled=true;return;}
        if (e.Key == Key.Escape && fullscreenVideoWindow != null) { ExitVideoFullscreen(); e.Handled=true; return; }
        if (Keyboard.FocusedElement is TextBox or ComboBox or MenuItem) return;
        if (HandlePlaybackArrow(e.Key)) { e.Handled=true; return; }
        if (e.Key == Key.F11) { VideoFullscreen_Click(this,new RoutedEventArgs()); e.Handled=true; return; }
        if (e.Key == Key.Space) { PlayPause_Click(this, new RoutedEventArgs()); e.Handled = true; }
    }
    private bool HandlePlaybackArrow(Key key)
    {
        if(key is Key.Up or Key.Down) {
            VolumeSlider.Value=Math.Clamp(Math.Round(VolumeSlider.Value+(key==Key.Up?.05:-.05),4),0,1);
            return true;
        }
        if(key is not (Key.Left or Key.Right) || current==null || !durationKnown) return false;
        SetPosition((IsVideo?VideoSurface.Position:player.Position)+TimeSpan.FromSeconds(key==Key.Right?5:-5));
        playPositionLast=IsVideo?VideoSurface.Position:player.Position;
        SeekSlider.Value=playPositionLast.TotalSeconds;
        return true;
    }
    private void Title_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) { if (e.ClickCount == 2) Maximize_Click(sender, new RoutedEventArgs()); else if(e.LeftButton == MouseButtonState.Pressed) DragMove(); }
    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}










