using VoidAudio.Models;
namespace VoidAudio.Services;
// Local preference model: normalized viewing time, completion, favorites and early skips.
public static class RecommendationEngine
{
 public sealed record Suggestion(Track Track,double Score,string Reason);
 public static IReadOnlyList<Track> Rank(IEnumerable<Track> source,Track? current=null,int count=30)=>Recommend(source,current,count).Select(x=>x.Track).ToArray();
 public static IReadOnlyList<Suggestion> Recommend(IEnumerable<Track> source,Track? current=null,int count=30)
 {
  var all=source.DistinctBy(t=>t.Path,StringComparer.OrdinalIgnoreCase).ToArray(); var now=DateTime.UtcNow;
  double Engagement(Track t) {
   double equivalent=t.PlayedSeconds/Math.Max(30,t.DurationSeconds>0?t.DurationSeconds:t.IsVideo?1800:210);
   double decay=t.LastPlayedUtc==default?1:.4+.6*Math.Exp(-Math.Max(0,(now-t.LastPlayedUtc).TotalDays)/30);
   return Math.Max(0,(3*Math.Log(1+Math.Max(0,equivalent))+2*Math.Log(1+Math.Max(0,t.CompletionCount))+(t.IsFavorite?4:0)-2*Math.Log(1+Math.Max(0,t.SkipCount)))*decay);
  }
  var folders=all.GroupBy(t=>t.Folder,StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,g=>g.Average(Engagement),StringComparer.OrdinalIgnoreCase);
  var kinds=all.GroupBy(t=>t.Kind).ToDictionary(g=>g.Key,g=>g.Average(Engagement));
  var candidates=all.Where(t=>current==null || !t.Path.Equals(current.Path,StringComparison.OrdinalIgnoreCase)).Select(t=>{
   double score=Engagement(t)+.7*folders[t.Folder]+.5*kinds[t.Kind]+(t.PlayCount==0?1.6:0)-3*Math.Min(1,(double)t.SkipCount/Math.Max(1,t.PlayCount));
   if(t.LastPlayedUtc!=default && (now-t.LastPlayedUtc).TotalHours<6)score-=1.5;
   string reason=t.IsFavorite?"One of your favorites":t.CompletionCount>0?"You stayed until the end":t.PlayedSeconds>60?"You spend time with this":folders[t.Folder]>1?"From a collection you enjoy":kinds[t.Kind]>1?$"More {t.Kind.ToLowerInvariant()} for you":"Something to discover";
   return new Suggestion(t,score,reason);
  }).OrderByDescending(x=>x.Score).ThenBy(x=>x.Track.Title,StringComparer.OrdinalIgnoreCase).ToList();
  var result=new List<Suggestion>();
  while(candidates.Count>0 && result.Count<Math.Max(0,count)) {
   var next=candidates.OrderByDescending(x=>x.Score-1.1*result.Count(r=>r.Track.Folder.Equals(x.Track.Folder,StringComparison.OrdinalIgnoreCase))-(result.Count>=2&&result.TakeLast(2).All(r=>r.Track.Kind==x.Track.Kind)?.7:0)).First();
   result.Add(next);candidates.Remove(next);
  }
  return result;
 }
}
