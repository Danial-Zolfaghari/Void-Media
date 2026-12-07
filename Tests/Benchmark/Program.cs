using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using VoidAudio;
using VoidAudio.Models;
using VoidAudio.Services;
class Bench {
 static Dictionary<string,object> results=new();static MainWindow win=null!;static Stopwatch clock=Stopwatch.StartNew();static List<double> gaps=new();static string phase="startup";static Dictionary<string,double> worst=new();
 static T Field<T>(string name)=>(T)typeof(MainWindow).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(win)!;
 static object? Call(string name,params object[] args)=>typeof(MainWindow).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(win,args);
 static void Measure(string name,Action action){phase=name;var watch=Stopwatch.StartNew();action();results[name]=Math.Round(watch.Elapsed.TotalMilliseconds,2);Console.WriteLine(name+": "+results[name]);}
 static async Task Wait(Func<bool> predicate){var watch=Stopwatch.StartNew();while(!predicate()){if(watch.Elapsed.TotalSeconds>20)throw new Exception("Timed out in "+phase);await Task.Delay(20);}}
 [STAThread]static void Main(string[] args){
  string output=args.Length>0?Path.GetFullPath(args[0]):Path.Combine(AppContext.BaseDirectory,"benchmark.json"),mode=args.Length>1?args[1]:"real";
  var input=LibraryStore.Load();var root=Path.Combine(AppContext.BaseDirectory,"runs",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);Environment.SetEnvironmentVariable("VOID_DATA_DIR",root);
  if(mode!="real"&&mode!="quit"){
   int count=int.Parse(mode);input=new();
   string wav=Path.Combine(root,"signal.wav");using(var w=new BinaryWriter(File.Create(wav))){int n=44100*20;w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+n*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(44100);w.Write(88200);w.Write((short)2);w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(n*2);for(int i=0;i<n;i++)w.Write((short)(500*Math.Sin(2*Math.PI*220*i/44100)));}
   for(int i=0;i<count;i++){string file=Path.Combine(root,$"track-{i:0000}.wav");File.Copy(wav,file);input.Tracks.Add(file);input.TrackStats.Add(new Track{Path=file,DurationSeconds=20,SampleRateHz=44100,Channels=1,BitDepth=16});}
  }
  input.Volume=0;input.Preferences.StartMinimized=false;input.Preferences.Animations=true;LibraryStore.Save(input);results["track_count"]=input.Tracks.Count;
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};app.Startup+=async(_,_)=>{
   try{
    var heartbeat=new DispatcherTimer(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(16)};double last=clock.Elapsed.TotalMilliseconds;
    heartbeat.Tick+=(_,_)=>{double now=clock.Elapsed.TotalMilliseconds,gap=now-last;last=now;gaps.Add(gap);worst[phase]=Math.Max(worst.GetValueOrDefault(phase),gap);};heartbeat.Start();
    var watch=Stopwatch.StartNew();await Task.Run(()=>MediaEngine.SharedContext);results["vlc_initialization_ms"]=watch.Elapsed.TotalMilliseconds;
    Measure("window_construct_ms",()=>win=new MainWindow());Measure("window_show_ms",()=>{win.Show();win.UpdateLayout();});
    phase="startup_background";await Task.Delay(2500);
    foreach(string page in new[]{"all","videos","playlists","settings","dashboard"}){Measure("navigate_"+page+"_ms",()=>{Call("SelectView",page);win.UpdateLayout();});await Task.Delay(100);}
    Measure("rotate_artwork_ms",()=>Call("AdvanceDashboardArtwork"));await Task.Delay(100);
    var tracks=Field<System.Collections.ObjectModel.ObservableCollection<Track>>("tracks");var audio=tracks.First(t=>!t.IsVideo);var engine=Field<MediaEngine>("player");
    Measure("play_audio_command_ms",()=>Call("PlaySingle",audio));phase="audio_ready";watch.Restart();await Wait(()=>engine.Native.IsPlaying&&engine.Position.TotalMilliseconds>100);results["audio_ready_ms"]=watch.Elapsed.TotalMilliseconds;
    Measure("hide_to_tray_ms",()=>win.Close());await Task.Delay(100);
    var pauses=new List<double>();var resumes=new List<double>();var stopAcknowledgements=new List<double>();var resumeAcknowledgements=new List<double>();
    for(int i=0;i<10;i++){
     phase="tray_stop";watch.Restart();Call("ToggleTrayPlayback");pauses.Add(watch.Elapsed.TotalMilliseconds);await Wait(()=>!engine.Native.IsPlaying);stopAcknowledgements.Add(watch.Elapsed.TotalMilliseconds);await Task.Delay(100);
     phase="tray_resume";watch.Restart();Call("ToggleTrayPlayback");resumes.Add(watch.Elapsed.TotalMilliseconds);await Wait(()=>engine.Native.IsPlaying);resumeAcknowledgements.Add(watch.Elapsed.TotalMilliseconds);await Task.Delay(100);
    }
    results["tray_stop_ack_max_ms"]=stopAcknowledgements.Max();results["tray_resume_ack_max_ms"]=resumeAcknowledgements.Max();results["tray_stop_max_ms"]=pauses.Max();results["tray_resume_max_ms"]=resumes.Max();
    Measure("tray_menu_ms",()=>{Call("ShowTrayMenu");Field<Window>("trayMenu").UpdateLayout();Field<Window>("trayMenu").Close();});
    Measure("restore_ms",()=>Call("RestoreFromTray"));
    var video=tracks.FirstOrDefault(t=>t.IsVideo);
    if(video!=null){Measure("play_video_command_ms",()=>Call("PlaySingle",video));phase="video_ready";await Task.Delay(1500);Measure("video_stop_ms",()=>Call("PlayPause_Click",win,new RoutedEventArgs()));Measure("video_resume_ms",()=>Call("PlayPause_Click",win,new RoutedEventArgs()));}
    Measure("save_library_ms",()=>Call("Save"));
    if(video==null){
     phase="seek";watch.Restart();Call("SetPosition",TimeSpan.FromSeconds(5));await Wait(()=>Math.Abs(engine.Native.Time-5000)<1000);results["seek_ack_ms"]=watch.Elapsed.TotalMilliseconds;
    }
    Measure("settings_appearance_ms",()=>{Call("SelectView","settings");typeof(MainWindow).GetField("settingsSection",BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(win,"Appearance");Call("BuildRichPage");win.UpdateLayout();});
    Measure("search_ms",()=>{((System.Windows.Controls.TextBox)win.FindName("SearchBox")).Text="track-00";win.UpdateLayout();});
    ((System.Windows.Controls.TextBox)win.FindName("SearchBox")).Clear();
    Measure("enqueue_batch_ms",()=>{typeof(MainWindow).GetField("queue",BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(win,tracks.ToList());Call("SyncQueue");});
    Measure("queue_reorder_ms",()=>Call("MoveQueueTo",tracks[0],tracks.Count-1));
    Measure("next_command_ms",()=>Call("PlayNext",false,false));await Task.Delay(200);
    Measure("previous_command_ms",()=>Call("PlayNext",true,false));await Task.Delay(200);
    results["dispatcher_max_gap_ms"]=gaps.Max();results["dispatcher_p95_gap_ms"]=gaps.Order().ElementAt((int)(gaps.Count*.95));results["worst_gap_by_phase_ms"]=worst;results["working_set_mb"]=Process.GetCurrentProcess().WorkingSet64/1024d/1024;
    if(mode=="quit"){
     watch.Restart();app.Exit+=(_,_)=>{MediaEngine.ShutdownContext();results["quit_complete_ms"]=watch.Elapsed.TotalMilliseconds;File.WriteAllText(output,JsonSerializer.Serialize(results,new JsonSerializerOptions{WriteIndented=true}));};
     Call("QuitFromTray");results["quit_handler_ms"]=watch.Elapsed.TotalMilliseconds;return;
    }
    typeof(MainWindow).GetField("allowTrayExit",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(win,true);
    Measure("close_dispose_ms",()=>win.Close());Measure("vlc_shutdown_ms",()=>MediaEngine.ShutdownContext());heartbeat.Stop();
    results["dispatcher_max_gap_ms"]=gaps.Max();results["dispatcher_p95_gap_ms"]=gaps.Order().ElementAt((int)(gaps.Count*.95));results["worst_gap_by_phase_ms"]=worst;results["working_set_mb"]=Process.GetCurrentProcess().WorkingSet64/1024d/1024;
   }catch(Exception e){results["error"]=e.ToString();Console.WriteLine(e);}
   File.WriteAllText(output,JsonSerializer.Serialize(results,new JsonSerializerOptions{WriteIndented=true}));app.Shutdown();
  };app.Run();
 }
}
