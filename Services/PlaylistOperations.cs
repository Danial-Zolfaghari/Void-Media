using VoidAudio.Models;
namespace VoidAudio.Services;
public static class PlaylistOperations
{
    public static int Add(MusicPlaylist playlist,IEnumerable<Track> tracks)
    {
        var existing=playlist.TrackPaths.ToHashSet(StringComparer.OrdinalIgnoreCase);
        int count=0;
        foreach(var t in tracks) if(existing.Add(t.Path)) { playlist.TrackPaths.Add(t.Path); count++; }
        return count;
    }
    public static bool Move(MusicPlaylist playlist,string path,int step)
    {
        int i=playlist.TrackPaths.FindIndex(p=>p.Equals(path,StringComparison.OrdinalIgnoreCase)), next=i+step;
        if(i<0 || next<0 || next>=playlist.TrackPaths.Count)return false;
        (playlist.TrackPaths[i],playlist.TrackPaths[next])=(playlist.TrackPaths[next],playlist.TrackPaths[i]); return true;
    }
}
