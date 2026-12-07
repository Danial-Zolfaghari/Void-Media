using System.IO;
using System.Text.Json;
using VoidAudio.Models;
namespace VoidAudio.Services;
public sealed class LibraryState
{
    public List<string> Tracks { get; set; } = [];
    public List<Track> TrackStats { get; set; } = [];
    public List<MusicPlaylist> Playlists { get; set; } = [];
    public double Volume { get; set; } = 0.65;
    public bool Shuffle { get; set; }
    public bool RecommendationsEnabled { get; set; } = true;
    public int RepeatMode { get; set; }
    public AppPreferences Preferences { get; set; } = new();
}
public sealed class AppPreferences
{
    public string DefaultPage { get; set; } = "dashboard";
    public bool ShowNavigation { get; set; }
    public bool StartMinimized { get; set; }
    public bool RememberVolume { get; set; } = true;
    public bool Animations { get; set; }
    public int ArtworkIntervalSeconds { get; set; } = 60;
    public List<string> CustomArtwork { get; set; } = [];
    public Dictionary<string,string> SectionImages { get; set; } = new();
    public bool ShowNowPlayingNotice { get; set; }
    public Dictionary<string,bool> ListViews { get; set; } = new();
    public int SeekSeconds { get; set; } = 5;
}
public static class LibraryStore
{
    public static string StorePath => Path.Combine(DataPaths.Root,"library.json");
    public static LibraryState Load()
    {
        DataPaths.MigrateLegacy();
        try { return JsonSerializer.Deserialize<LibraryState>(File.ReadAllText(StorePath)) ?? new(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return new(); }
    }
    public static void Save(LibraryState state)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(StorePath)!);
        string temp = StorePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, StorePath, true);
    }
}
