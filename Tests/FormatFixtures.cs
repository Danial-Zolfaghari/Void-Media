using LibVLCSharp.Shared;
using VoidAudio.Services;
using System.IO;

static class FormatFixtures
{
    public static string Convert(string input,string output,string encoding,string mux)
    {
        if(File.Exists(output)&&new FileInfo(output).Length>100)return output;
        using var media=new Media(MediaEngine.SharedContext,new Uri(input));
        string destination=output.Replace('\\','/');
        media.AddOption($":sout=#{encoding}std{{access=file,mux={mux},dst='{destination}'}}");
        media.AddOption(":no-sout-all");media.AddOption(":sout-keep");
        using var player=new MediaPlayer(MediaEngine.SharedContext);
        using var ended=new ManualResetEventSlim();
        player.EndReached+=(_,_)=>ended.Set();player.EncounteredError+=(_,_)=>ended.Set();
        player.Play(media);bool done=ended.Wait(TimeSpan.FromSeconds(25));player.Stop();
        if(!done||!File.Exists(output)||new FileInfo(output).Length<100)throw new Exception("Fixture encoding failed: "+output);
        return output;
    }
}
