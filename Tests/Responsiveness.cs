using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using VoidAudio;
using VoidAudio.Models;
using VoidAudio.Services;
static class Responsiveness
{
 public static void Verify(MainWindow win){
  object? Field(string name)=>typeof(MainWindow).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(win);
  object? Call(string name,params object[] args)=>typeof(MainWindow).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(win,args);
  var current=(Track)Field("current")!;
  var engine=current.IsVideo?(MediaEngine)typeof(VlcSurface).GetField("engine",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(win.FindName("VideoSurface"))!:(MediaEngine)Field("player")!;
  var commands=typeof(MediaEngine).GetField("commands",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(engine)!;
  using var entered=new ManualResetEventSlim();using var release=new ManualResetEventSlim();
  commands.GetType().GetMethod("Enqueue")!.Invoke(commands,new object[]{(Action)(()=>{entered.Set();release.Wait(TimeSpan.FromSeconds(5));})});
  void Pump(int ms){var frame=new DispatcherFrame();var timer=new DispatcherTimer(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(ms)};timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
  try{
   var timeout=Stopwatch.StartNew();while(!entered.IsSet&&timeout.ElapsedMilliseconds<2000)Pump(10);
   if(!entered.IsSet)throw new Exception("Media worker did not start");
   var watch=Stopwatch.StartNew();Call("ToggleTrayPlayback");Call("ToggleTrayPlayback");Call("ShowTrayMenu");((Window)Field("trayMenu")!).Close();
   if(watch.ElapsedMilliseconds>250)throw new Exception("Slow decoder blocked tray input: "+watch.ElapsedMilliseconds+" ms");
   int ticks=0;var heartbeat=new DispatcherTimer(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(20)};heartbeat.Tick+=(_,_)=>ticks++;heartbeat.Start();Pump(250);heartbeat.Stop();
   if(ticks<5)throw new Exception("Dispatcher stopped responding during a delayed media command");
   Console.WriteLine($"PASS: Delayed decoder keeps tray responsive ({watch.ElapsedMilliseconds-250} ms including menu, {ticks} heartbeat ticks)");
  }finally{release.Set();}
  var drain=engine.DrainAsync();while(!drain.IsCompleted)Pump(10);drain.GetAwaiter().GetResult();
 }
}
