using System.Diagnostics;
using System.Numerics;
using System.Text.Json;

// Diagnostics are off on public servers. All laboratory entry points
// create a new working directory and bind to loopback on a system port.
sealed class TickMeter {
 public List<double> cpu=new(5000),intervals=new(5000);
 public long bytes,frames,frameBytes;
 public int biggest;
 double last;
 public void Step(double time,double elapsedMs){
  if(last>0)intervals.Add((time-last)*1000);
  last=time;cpu.Add(elapsedMs);
 }
 public void Sent(string op,int count){
  bytes+=count;if(op!="frame")return;
  frames++;frameBytes+=count;biggest=Math.Max(biggest,count);
 }
 public void Clear(){last=0;cpu.Clear();intervals.Clear();bytes=frames=frameBytes=biggest=0;}
 public static double Quantile(IEnumerable<double> values,double q){
  var a=values.Order().ToArray();
  return a.Length==0?0:a[Math.Clamp((int)Math.Ceiling(q*a.Length)-1,0,a.Length-1)];
 }
 public object Summary(){
  return new{ticks=cpu.Count,tickHz=intervals.Count==0?0:1000/intervals.Average(),
   meanStepMs=cpu.Count==0?0:cpu.Average(),p95StepMs=Quantile(cpu,.95),p99StepMs=Quantile(cpu,.99),maxStepMs=Quantile(cpu,1),
   p95IntervalMs=Quantile(intervals,.95),maxIntervalMs=Quantile(intervals,1),frames,bytes,
   averageFrameBytes=frameBytes/(double)Math.Max(1,frames),peakFrameBytes=biggest};
 }
}
sealed class Usage:IDisposable {
 readonly Process proc=Process.GetCurrentProcess();
 readonly Stopwatch wall=Stopwatch.StartNew();
 readonly int[] counts=Enumerable.Range(0,3).Select(GC.CollectionCount).ToArray();
 readonly long alloc=GC.GetTotalAllocatedBytes(true);
 readonly TimeSpan paused=GC.GetTotalPauseDuration();
 readonly TimeSpan cpu;
 readonly long ram;
 public Usage(){cpu=proc.TotalProcessorTime;ram=proc.WorkingSet64;}
 public object Snapshot(){
  proc.Refresh();
  return new{seconds=wall.Elapsed.TotalSeconds,workingStart=ram,workingEnd=proc.WorkingSet64,privateBytes=proc.PrivateMemorySize64,
   managedBytes=GC.GetTotalMemory(false),allocated=GC.GetTotalAllocatedBytes(false)-alloc,
   gcPauseMs=(GC.GetTotalPauseDuration()-paused).TotalMilliseconds,
   gc=Enumerable.Range(0,3).Select(i=>GC.CollectionCount(i)-counts[i]).ToArray(),
   cpuSeconds=(proc.TotalProcessorTime-cpu).TotalSeconds};
 }
 public void Dispose()=>proc.Dispose();
}
sealed partial class Host {
 internal TickMeter probe;
 public void SeedTraffic(int seed){
  lock(gate){random=new Random(seed);ai.Clear();stored.Clear();storedCount=0;nextStorage=0;serial=0;Spawn();}
 }
 public void MeasureCPU(int seed){
  SeedTraffic(seed);
  const int steps=1800;
  double[] times=new double[steps];
  for(int k=0;k<180;k++)Tick(1f/30,(k+1)/30d);
  GC.Collect();GC.WaitForPendingFinalizers();
  using var usage=new Usage();
  for(int k=0;k<steps;k++){
   long started=Stopwatch.GetTimestamp();
   Tick(1f/30,(181+k)/30d);
   times[k]=Stopwatch.GetElapsedTime(started).TotalMilliseconds;
  }
  var resources=usage.Snapshot();
  if(ai.Any(b=>!float.IsFinite(b.car.x+b.car.z+b.car.yaw+b.car.speed)))throw new Exception("Invalid pose");
  NetChecks.Metric("physics",new{seed,steps,tickRate=30,civilians=cfg.civilians,racers=cfg.racers,
   meanStepMs=times.Average(),p95StepMs=TickMeter.Quantile(times,.95),p99StepMs=TickMeter.Quantile(times,.99),
   stopped=ai.Count(b=>b.car.speed<.1f)+storedCount,wrecks=ai.Count(b=>b.car.hp<=0)+storedCount,objects=broken.Count,resources});
 }
 public void BeginMeasurement(){lock(gate)probe.Clear();}
 public object ReadMeasurement(){lock(gate)return probe.Summary();}
 public void Observe(int id,int index){
  lock(gate){
   var a=peers[id];var road=world.roads[0];
   int point=10+index*4%(road.x.Length-12);
   var at=Point(road,point);a.shield=0;
   Jump(a,at.X,at.Y,Yaw(Point(road,point+1)-at),"observe");
  }
 }
}
static partial class NetChecks {
 static void Sandbox(string label){
  string path=Path.Combine(Path.GetTempPath(),"Valdoria-"+label+"-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(path);Directory.SetCurrentDirectory(path);
 }
 public static void Metric(string name,object values)=>Console.WriteLine("METRIC "+JsonSerializer.Serialize(new{name,version=Wire.Version,values},Wire.Json));
 static int Argument(string[] args,string key,int fallback,int low,int high){
  int i=Array.IndexOf(args,key);
  if(i<0)return fallback;
  if(i+1>=args.Length||!int.TryParse(args[i+1],out int n)||n<low||n>high)throw new ArgumentException(key);
  return n;
 }
 public static async Task Benchmark(string[] args){
  Sandbox("Bench");
  int seed=Argument(args,"--seed",93021,0,int.MaxValue);
  if(!args.Contains("--live-only")){
   foreach(int n in new[]{0,70,300}){
    using var host=new Host(new Options{port=0,bind="127.0.0.1",civilians=n==70?50:n==300?200:0,
     racers=n==70?20:n==300?100:0,emptyServer="always"});
    host.MeasureCPU(seed);
   }
  }
  if(!args.Contains("--physics-only")){
   int n=Argument(args,"--clients",10,1,200);
   int seconds=Argument(args,"--seconds",12,2,180);
   int tick=Argument(args,"--tick",30,10,90);
   int civ=Argument(args,"--civil",100,0,int.MaxValue),racers=Argument(args,"--racers",40,0,int.MaxValue);
   await LiveBench(n,seconds,tick,civ,racers,seed);
  }
  Console.WriteLine("BENCH_PASS");
 }
 static async Task LiveBench(int n,int seconds,int tick,int civ,int racers,int seed){
  var opt=new Options{port=0,bind="127.0.0.1",maxPlayers=0,blockProtection=true,blockingSeconds=.1f,
    tickRate=tick,civilians=civ,racers=racers};
  using var host=new Host(opt){probe=new TickMeter()};
  host.SeedTraffic(seed);
  var server=host.Run();
  var clients=new List<Link>();var readers=new List<Task>();
  using var stop=new CancellationTokenSource();
  int[] received=new int[n];
  async Task Listen(Link link,int i){
   try{
    var timer=Stopwatch.StartNew();
    while(!stop.IsCancellationRequested){
     var packet=await link.Receive(stop.Token,2097152);
     if(packet.op=="frame"){
      received[i]++;
      if(timer.ElapsedMilliseconds>=2000){timer.Restart();await link.Write(new(){op="ping"});}
     }
    }
   }catch(OperationCanceledException)when(stop.IsCancellationRequested){}
  }
  try{
   for(int i=0;i<n;i++){
    var (c,w)=await Join(host,new(),i);
    clients.Add(c);
    if(w.op!="welcome")throw new Exception("lab admission "+w.op);
    await Drive(c);host.Observe(w.id,i);readers.Add(Listen(c,i));
   }
   await Task.Delay(1500);
   var warm=(int[])received.Clone();
   using var resources=new Usage();
   host.BeginMeasurement();await Task.Delay(seconds*1000);
   var result=host.ReadMeasurement();var usage=resources.Snapshot();
   int min=received.Select((v,i)=>v-warm[i]).Min();
   Metric("live",new{seed,clients=n,tick,civ,racers,seconds,slowestFrames=min,server=result,combinedProcess=usage});
   if(min==0)throw new Exception("stalled client");
  }finally{
   stop.Cancel();try{await Task.WhenAll(readers);}finally{foreach(var c in clients)c.Dispose();host.Stop();await server;}
  }
 }
}
