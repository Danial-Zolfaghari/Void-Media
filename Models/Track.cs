using System.IO;
namespace VoidAudio.Models;
public sealed class Track : System.ComponentModel.INotifyPropertyChanged
{
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    private void Changed(string name) => PropertyChanged?.Invoke(this,new System.ComponentModel.PropertyChangedEventArgs(name));
    public string Path { get; set; } = "";
    public bool MetadataLoaded { get; set; }
    public string Artist { get; set; } = "";
    public string Album { get; set; } = "";
    public string Genre { get; set; } = "";
    public string TaggedTitle { get; set; } = "";
    public string VideoCategory { get; set; } = "Other";
    public string DisplayTitle => string.IsNullOrWhiteSpace(TaggedTitle) ? Title : TaggedTitle;
    public string ArtistLabel => string.IsNullOrWhiteSpace(Artist) ? "Unknown artist" : Artist;
    public string AlbumLabel => string.IsNullOrWhiteSpace(Album) ? Collection : Album;
    public string Title => System.IO.Path.GetFileNameWithoutExtension(Path);
    public string Format => System.IO.Path.GetExtension(Path).TrimStart('.').ToUpperInvariant();
    public string Folder => System.IO.Path.GetDirectoryName(Path) ?? "";
    public string FileName => System.IO.Path.GetFileName(Path);
    private bool isFavorite;
    public bool IsFavorite {get=>isFavorite;set{if(isFavorite==value)return;isFavorite=value;Changed(nameof(IsFavorite));Changed(nameof(FavoriteLabel));}}
    public bool IsWatchLater { get; set; }
    public int PlayCount { get; set; }
    public int SkipCount { get; set; }
    public int CompletionCount { get; set; }
    private double durationSeconds;
    public double DurationSeconds { get => durationSeconds; set { durationSeconds=value; Changed(nameof(DurationSeconds)); Changed(nameof(LengthLabel)); } }
    public int SampleRateHz { get; set; }
    public int BitDepth { get; set; }
    public int Channels { get; set; }
    public List<MediaChapter> Chapters { get; set; } = [];
    public string LengthLabel => DurationSeconds > 0 ? TimeSpan.FromSeconds(DurationSeconds).ToString(DurationSeconds>=3600 ? @"h\:mm\:ss" : @"m\:ss") : "—:—";
    private int queueNumber;
    private bool isCurrent, isPlaying;
    [System.Text.Json.Serialization.JsonIgnore] public int QueueNumber { get=>queueNumber; set {queueNumber=value;Changed(nameof(QueueNumber));Changed(nameof(QueueMarker));} }
    [System.Text.Json.Serialization.JsonIgnore] public bool IsCurrent { get=>isCurrent; set {isCurrent=value;Changed(nameof(IsCurrent));Changed(nameof(QueueMarker));} }
    [System.Text.Json.Serialization.JsonIgnore] public bool IsPlaying { get=>isPlaying; set {isPlaying=value;Changed(nameof(IsPlaying));Changed(nameof(QueueMarker));} }
    [System.Text.Json.Serialization.JsonIgnore] public string QueueMarker => IsCurrent ? IsPlaying ? "▶" : "Ⅱ" : QueueNumber.ToString();
    public bool IsVideo => VoidAudio.Services.MediaFormats.Video.Contains(System.IO.Path.GetExtension(Path));
    public string Kind => IsVideo ? "Video" : "Music";
    public string Collection => System.IO.Path.GetFileName(Folder);
    [System.Text.Json.Serialization.JsonIgnore] public string RecommendationReason { get; set; } = "";
    public string Detail => string.IsNullOrEmpty(RecommendationReason) ? $"{Kind} · {Format} · {Collection}" : RecommendationReason;
    public string MediaGlyph => IsVideo ? "▶" : "♫";
    public string FavoriteLabel => IsFavorite ? "♥" : "";
    public double PlayedSeconds { get; set; }
    public DateTime LastPlayedUtc { get; set; }
    public DateTime AddedUtc { get; set; } = DateTime.UtcNow;
    public override string ToString() => Title;
}
public sealed class MediaChapter
{
    public string Title { get; set; } = "Chapter";
    public double Seconds { get; set; }
}
public sealed class MusicPlaylist
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "New playlist";
    public string Description { get; set; } = "";
    public List<string> TrackPaths { get; set; } = [];
    public override string ToString() => Name;
}


