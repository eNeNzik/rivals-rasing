using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.Diagnostics;

// Absolute deadlines prevent lengthening every tick by the operating system's
// timer quantum. The waitable timer is private to this thread and process.
sealed class TickWait:IDisposable {
 [DllImport("kernel32.dll",EntryPoint="CreateWaitableTimerExW",SetLastError=true)]
 static extern SafeWaitHandle CreateTimer(IntPtr attributes,IntPtr name,uint flags,uint access);
 [DllImport("kernel32.dll",EntryPoint="SetWaitableTimer",SetLastError=true)]
 static extern bool SetTimer(SafeWaitHandle timer,ref long due,int repeat,IntPtr callback,IntPtr argument,bool resume);
 readonly EventWaitHandle timer;
 public TickWait(){
  if(!OperatingSystem.IsWindows())return;
  var handle=CreateTimer(IntPtr.Zero,IntPtr.Zero,2,0x100002);
  if(handle.IsInvalid){handle.Dispose();return;}
  timer=new EventWaitHandle(false,EventResetMode.AutoReset){SafeWaitHandle=handle};
 }
 public void Until(Stopwatch clock,double target){
  for(;;){
   double remaining=target-clock.Elapsed.TotalSeconds;
   if(remaining<=0)return;
   if(timer!=null&&remaining>.00015){
    long due=-(long)((remaining-.00008)*10000000);
    if(SetTimer(timer.SafeWaitHandle,ref due,0,IntPtr.Zero,IntPtr.Zero,false)){
     timer.WaitOne();continue;
    }
   }
   if(remaining>=.001)Thread.Sleep((int)(remaining*1000));
   else if(remaining>.0002)Thread.Yield();
   else Thread.SpinWait(32);
  }
 }
 public void Dispose()=>timer?.Dispose();
}

sealed partial class Host {
 public Task Run(){
  _=Task.Run(async()=>{
   while(!stop)try{
    var c=await server.AcceptTcpClientAsync();
    _=Task.Run(()=>Connect(c));
   }catch(Exception e)when(stop&&(e is System.Net.Sockets.SocketException or ObjectDisposedException or OperationCanceledException)){break;}
  });
  return Task.Factory.StartNew(Simulate,CancellationToken.None,TaskCreationOptions.LongRunning,TaskScheduler.Default);
 }
 void Simulate(){
  using var sleeper=new TickWait();
  double step=1d/cfg.tickRate;
  // Send snapshots at most 20 times per second and use a fractional phase
  // accumulator so a 30 Hz server doesn't accidentally send only 15 Hz.
  double snapshot=1d/Math.Min(cfg.tickRate,20);
  double prev=Now,next=prev,nextFrame=prev,save=prev+cfg.autosaveSeconds,backup=prev+cfg.backupMinutes*60;
  while(!stop){
   sleeper.Until(clock,next);
   lock(gate){
    if(stop)break;
    double t=Now;
    if(peers.Count>0){
     leaving.Clear();
     foreach(var p in peers.Values)if(p.leaveBy>0&&p.leaveBy<=t)leaving.Add(p);
     foreach(var p in leaving){Leave(p);p.link.Dispose();}
    }
    var startTick=Stopwatch.GetTimestamp();
    // Keep contact substeps small even when a real stall has delayed this tick.
    Tick((float)Math.Min(.25,t-prev),t);prev=t;
    if(next+1e-6>=nextFrame){
     if(peers.Count>0)Frames(t);
     do nextFrame+=snapshot;while(nextFrame<=next+1e-6);
    }
    if(t>=save){SaveAll();save=t+Math.Max(5,cfg.autosaveSeconds);}
    if(t>=backup){store.Backup();backup=t+Math.Max(1,cfg.backupMinutes)*60;}
    probe?.Step(t,Stopwatch.GetElapsedTime(startTick).TotalMilliseconds);
    next+=step;
    // A delayed tick integrated the time it missed. Do not simulate it twice.
    if(next<=t)next+=step*(1+Math.Floor((t-next)/step));
   }
  }
 }
 readonly List<Peer> leaving=new();
}
