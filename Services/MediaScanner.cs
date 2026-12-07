using System.IO;
namespace VoidAudio.Services;
public static class MediaScanner
{
    public static IEnumerable<string> Find(IEnumerable<string> roots,bool music,bool videos,CancellationToken token)
    {
        var visited=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var pending=new Stack<string>(roots);
        while(pending.Count>0){
            token.ThrowIfCancellationRequested();var folder=pending.Pop();if(!visited.Add(Path.GetFullPath(folder)))continue;
            string[] files;try{files=Directory.GetFiles(folder);}catch(Exception e) when(e is IOException or UnauthorizedAccessException){continue;}
            foreach(var file in files){token.ThrowIfCancellationRequested();string ext=Path.GetExtension(file);if((music&&MediaFormats.All.Contains(ext)&&!MediaFormats.Video.Contains(ext))||(videos&&MediaFormats.Video.Contains(ext)))yield return file;}
            try{foreach(var sub in Directory.GetDirectories(folder)){token.ThrowIfCancellationRequested();if((File.GetAttributes(sub)&FileAttributes.ReparsePoint)==0)pending.Push(sub);}}catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        }
    }
}
