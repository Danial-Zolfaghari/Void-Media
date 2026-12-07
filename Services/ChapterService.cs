using VoidAudio.Models;
namespace VoidAudio.Services;
public static class ChapterService
{
    public static IReadOnlyList<MediaChapter> Get(Track track,double duration)
    {
        if(!double.IsFinite(duration) || duration<=0)return [];
        var saved=(track.Chapters??[]).Where(c=>double.IsFinite(c.Seconds)&&c.Seconds>=0&&c.Seconds<duration).OrderBy(c=>c.Seconds).DistinctBy(c=>Math.Round(c.Seconds,1)).ToList();
        if(saved.Count>0) { if(saved[0].Seconds>0)saved.Insert(0,new MediaChapter{Title="Start",Seconds=0});return saved; }
        return new[]{new MediaChapter{Title="Start",Seconds=0},new MediaChapter{Title="Part 2",Seconds=duration/3},new MediaChapter{Title="Part 3",Seconds=duration*2/3}};
    }
    public static void Add(Track track,string title,double seconds)
    {
        if(string.IsNullOrWhiteSpace(title)||!double.IsFinite(seconds)||seconds<0)return;
        track.Chapters??=[];
        var existing=track.Chapters.FirstOrDefault(c=>Math.Abs(c.Seconds-seconds)<.5);
        if(existing!=null)existing.Title=title.Trim(); else track.Chapters.Add(new MediaChapter{Title=title.Trim(),Seconds=seconds});
        track.Chapters=track.Chapters.OrderBy(c=>c.Seconds).ToList();
    }
}
