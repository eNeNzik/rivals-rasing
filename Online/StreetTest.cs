using static System.MathF;
using V=System.Numerics.Vector2;

// Deterministic accelerated tests. The host runs its real clock step,
// including contacts, world objects and all competing decisions at once.
sealed partial class Host {
 sealed class Witness {
  public V origin,prior;
  public float yaw,sum,metres,idle,peak,unexplained;
  public bool dead,reported;
  public bool jam,passing;
  public RRPath road;
  public float[] angles;
  public Witness(Bot b,int hz){
   origin=prior=Pos(b.car);road=b.road;yaw=b.car.yaw;angles=new float[6*hz];
  }
 }
 internal void CheckEarlyCrossing(int seed){
  SeedTraffic(seed);
  for(int i=0;i<cfg.tickRate*12;i++)Tick(1f/cfg.tickRate,(i+1d)/cfg.tickRate);
  int lost=ai.Count(b=>b.car.hp<=0)+storedCount;
  Console.WriteLine($"CROSSING_START seed={seed} count={ai.Count+storedCount} wrecks={lost}");
  if(lost!=0)throw new Exception("Crash at the start of a clear-road traffic replay");
 }
 internal void FocusTest(){
  ai.Clear();serial=0;
  bool success=MixedQueue(false)&MixedQueue(true);
  foreach(int kind in new[]{1,2})success&=CheckQueue(kind,false)&CheckQueue(kind,true);
  success&=CheckQueue(2,false,true);
  if(!success)throw new Exception("Blocked queue");
 }
 // Record the actual right of way together with a driver's longitudinal
 // controller. A stationary head with a clear route is not a valid queue.
 void DescribeApproach(Bot b,int tick,double now){
  var a=b.approach;var j=b.trip;var r=b.response;var c=b.car;
  var winner=a.node<0?null:junctions[a.node].first;
  Console.WriteLine(FormattableString.Invariant($"GATE {tick} {now:F2} id={-c.id} n={a.node} road={j.road?.id}:{b.sign} dest={j.next?.id}:{j.direction} to={a.toGate:F1}/{a.line:F1} open={(a.open?1:0)} turn={(a.turning?1:0)} in={(a.inside?1:0)} first={-winner?.car.id} blocked={-a.blockId} go={(a.admitted?1:0)} age={a.wait:F1} v={c.speed:F2} lim={Min(99,b.limit):F1}/{Min(99,a.speedLimit):F1} lead={-r.leader} pass={(b.passing?1:0)} leave={-(a.node<0?null:junctions[a.node].Blocking(b))?.car.id} idle={r.stopped:F1} pos={c.x:F2},{c.z:F2} yaw={c.yaw:F1} hp={c.hp:F3} shift={b.offset:F1}/{b.lane:F1} reversals={r.attempts} kind={c.kind} model={c.model} course={b.origin} index={b.index} gate={j.node} turnIn={j.entry:F3} turnOut={j.exit:F3} solid={b.stuck:F2}"));
 }
 internal void StreetTest(int seed,int seconds,int trace,int junction,bool clustered=false){
  clusteredReplay=clustered;
  SeedTraffic(seed);
  int hz=cfg.tickRate,stalls=0,pass=0,changes=0,waits=0,swings=0,teleports=0,loops=0;
  double dt=1d/hz;
  var seen=ai.ToDictionary(b=>b.car.id,b=>new Witness(b,hz));
  int bornInside=ai.Count(b=>SolidCar(Pos(b.car),Dir(b.car.yaw),Specs(b.car)));
  int traces=0;
  for(int i=0;i<seconds*hz;i++){
   Tick((float)dt,(i+1)*dt);
   foreach(var b in ai){
    var car=b.car;
    if(!seen.TryGetValue(car.id,out var m)){
     seen.Add(car.id,m=new Witness(b,hz));
     if(SolidCar(Pos(car),Dir(car.yaw),Specs(car)))bornInside++;
    }
    var p=Pos(car);float delta=Turn(car.yaw,m.yaw),travel=V.Distance(p,m.prior);
    if(!float.IsFinite(car.x+car.z+car.yaw+car.hp+car.speed+travel))throw new Exception($"Invalid car {car.id} at {i}");
    if(travel>Max(2.1f,car.speed/hz+1.6f)){
     if(++teleports<=8)Console.WriteLine($"STEP #{car.id} t={i*dt:F1} distance={travel:F3} speed={car.speed:F2} hp={car.hp:F2}");
    }
    if(junction>=0&&b.approach.node==junction&&i%Math.Max(1,hz/5)==0)DescribeApproach(b,i,i*dt);
    if(!m.dead&&car.hp<=0){
     m.dead=true;
     Console.WriteLine(FormattableString.Invariant($"CRASH id={-car.id} t={i*dt:F3} pos={car.x:F2},{car.z:F2} road={b.trip.road?.id} heading={car.yaw:F1}"));
     foreach(var x in ai)if(x!=b&&V.DistanceSquared(Pos(x.car),p)<18*18)DescribeApproach(x,i,i*dt);
    }
    if(car.hp>0){
     if(Abs(delta)>90*dt+.01||travel<.0001f&&Abs(delta)>.1f){
      if(++swings<=8)Console.WriteLine($"SWING #{car.id} at={i*dt:F2} pos={p} v={car.speed:F2} angle={delta:F3} move={travel:F5}");
     }
     m.sum+=delta-m.angles[i%m.angles.Length];m.angles[i%m.angles.Length]=delta;
     if(Abs(m.sum)>355){
      Console.WriteLine($"LOOP #{car.id} t={i*dt:F1} position={p} speed={car.speed:F2}");
      loops++;m.sum=0;Array.Clear(m.angles);
     }
     m.metres+=travel;
     if(V.DistanceSquared(m.origin,p)>16){m.origin=p;m.idle=0;m.jam=false;}
     m.idle+=(float)dt;m.peak=Max(m.peak,m.idle);
     // This test has no external drivers and no scripted red lights.
     // Check both an empty road and livelock between healthy drivers.
     // A real wreck across the road may warrant an indefinite wait.
     bool stalled=car.speed<.1f&&travel<.1f*dt&&b.approach.speedLimit>1&&b.limit>1&&!b.passing&&b.backUp<=0;
     m.unexplained=stalled?m.unexplained+(float)dt:0;
     if(m.unexplained>6||m.idle>=60&&i%hz==0){
      bool blocked=FallenAt(p,Dir(car.yaw),3.5f,1.2f)||SolidCar(p,Dir(car.yaw),Specs(car))||
       broken.Values.Any(o=>V.DistanceSquared(Pos(o.state),p)<40*40)||
       ai.Any(o=>o!=b&&o.car.hp<=0&&V.DistanceSquared(Pos(o.car),p)<40*40);
      if(!m.reported){
       m.reported=true;
       Console.WriteLine(FormattableString.Invariant($"TAIL #{-car.id} at {i*dt:F1} hard blocker={blocked}"));
       foreach(var x in ai)if(V.DistanceSquared(Pos(x.car),p)<50*50){
        if(x.car.hp>0)DescribeApproach(x,i,i*dt);
        else Console.WriteLine(FormattableString.Invariant($"WRECK id={-x.car.id} pos={x.car.x:F2},{x.car.z:F2} heading={x.car.yaw:F1}"));
       }
      }
      if(!blocked&&(m.idle>=60||!ai.Any(o=>o!=b&&V.DistanceSquared(Pos(o.car),p)<15*15))){
       DescribeApproach(b,i,i*dt);
       throw new Exception(FormattableString.Invariant($"Unexplained stop seed={seed} tick={hz} id={car.id} t={i*dt:F2} idle={m.idle:F3} clear={m.unexplained:F2}"));
      }
      m.unexplained=0;
     }
     if(m.idle>10&&!m.jam){
      m.jam=true;
      bool queued=ai.Any(o=>o!=b&&V.DistanceSquared(Pos(o.car),p)<15*15);
      if(queued)waits++;else stalls++;
      if(traces++<100)Console.WriteLine($"{(queued?"QUEUE":"STALL")} id={car.id} at={i*dt:F1} p={p} yaw={m.yaw:F2} road={Array.IndexOf(world.roads,b.road)} index={b.index} sign={b.sign} v={car.speed:F2} limit={b.limit:F2} lane={b.lane:F2} offset={b.offset:F2} goal={b.avoid:F2} passing={b.passing} back={b.backUp:F1} node={b.approach.node} free={b.approach.open} stopLine={b.approach.line:F1} to={b.approach.toGate:F1} allowed={b.approach.admitted} solid={SolidCar(p,Dir(car.yaw),Specs(car))} debris={FallenAt(p,Dir(car.yaw),3,1.1f)}");
     }
     if(b.road!=m.road)changes++;
     if(!m.passing&&b.passing)pass++;
     m.road=b.road;m.passing=b.passing;
     if(trace==-car.id&&i%Math.Max(1,hz/5)==0)
      Console.WriteLine($"TRACE t={i*dt:F2} p={p} yaw={car.yaw:F1} road={Array.IndexOf(world.roads,b.road)} index={b.index} sign={b.sign} v={car.speed:F2} limit={b.limit:F2} lane={b.lane:F2} offset={b.offset:F2} goal={b.avoid:F2} passing={b.passing} back={b.backUp:F1}");
    }
    if(car.hp>0&&m.idle>=40&&m.idle<40+dt)DescribeApproach(b,i,i*dt);
    m.prior=p;m.yaw=car.yaw;
   }
  }
  foreach(var b in ai.Where(x=>x.car.hp>0&&seen[x.car.id].idle>12).OrderByDescending(x=>seen[x.car.id].idle)){
   DescribeApproach(b,-1,seconds);
  }
  NetChecks.Metric("street",new{seed,hz,seconds,Count=ai.Count+storedCount,bornInside,stalls,waits,loops,swings,teleports,
   mps=seen.Values.Average(m=>m.metres)/seconds,longestStop=seen.Values.Max(m=>m.peak),
   turns=changes,pass,stopped=ai.Count(b=>b.car.hp>0&&b.car.speed<.1f),wrecks=ai.Count(b=>b.car.hp<=0)+storedCount,objects=broken.Count});
  if(teleports+loops+swings!=0)throw new Exception("Invalid motion, see street metrics");
 }
}
static partial class NetChecks {
 public static void Streets(string[] args){
  Sandbox("Streets");
  int seed=Argument(args,"--seed",93021,0,int.MaxValue),seconds=Argument(args,"--seconds",66,1,3600);
  int tick=Argument(args,"--tick",30,10,90);
  int civ=Argument(args,"--civil",100,0,int.MaxValue),racers=Argument(args,"--racers",40,0,int.MaxValue);
  if(civ==0&&racers==0)throw new ArgumentException("Use --bench for empty test");
  using var host=new Host(new Options{port=0,bind="127.0.0.1",civilians=civ,racers=racers,tickRate=tick,emptyServer="always"});
  if(args.Contains("--focus")){
   host.FocusTest();
   foreach(var (rate,level) in new[]{(10,823014),(90,850975)}){
    using var start=new Host(new Options{port=0,bind="127.0.0.1",civilians=200,racers=100,tickRate=rate,emptyServer="always"});
    start.CheckEarlyCrossing(level);
   }
  }else host.StreetTest(seed,seconds,Argument(args,"--trace",0,0,int.MaxValue),Argument(args,"--node",-1,-1,4000),args.Contains("--cluster"));
  Console.WriteLine("STREET_PASS");
 }
}
