using static System.MathF;
using V=System.Numerics.Vector2;

// Only enabled on loopback laboratory hosts. Take a value copy before
// writing to any socket. Comparing the newest host pose to a delayed client
// would incorrectly classify normal travel as an error.
sealed partial class Host {
 readonly record struct Truth(int id,int kind,V point,float yaw,float hp,int warp,bool parked,
   string wear,double flame,int race);
 sealed class EventFrame {
  public readonly List<Truth> poses=new();
  public int readers;
  public double stamp;
  public void Add(RRCar car){
   poses.Add(new(car.id,car.kind,Pos(car),car.yaw,car.hp,car.warp,car.parked,car.wear,car.burnUntil,car.race));
  }
 }
 sealed class FrameLedger {
  public readonly Queue<EventFrame> window=new();
  public readonly Dictionary<double,EventFrame> index=new();
  public int snapshots,replicas,common,entries;
  public float maxError;
  public int peakParts,peakActive,peakCars;
  public long delayed;
  public readonly Dictionary<int,RRCar> seen=new();
  public void Capture(Host h,double stamp){
   EventFrame f;
   if(window.Count>=360){f=window.Dequeue();index.Remove(f.stamp);f.poses.Clear();f.readers=0;}
   else f=new EventFrame();
   f.stamp=stamp;
   foreach(var b in h.ai)f.Add(b.car);
   if(h.storedCount!=0)foreach(var c in h.StoredCars())f.Add(c);
   foreach(var a in h.peers.Values)f.Add(a.car);
   peakParts=Math.Max(peakParts,h.broken.Count);
   peakActive=Math.Max(peakActive,h.movingParts.Count);
   peakCars=Math.Max(peakCars,f.poses.Count);
   if(h.broken.Count>h.world.objects.Length||h.movingParts.Count>h.broken.Count)throw new Exception("Unbounded loose bodies");
   index.Add(stamp,f);window.Enqueue(f);snapshots++;
  }
  public void Match(int id,RRPacket p,double now){
   if(!index.TryGetValue(p.stamp,out var f))throw new Exception("Expired or unknown frame");
   seen.Clear();V center=default;bool onRoad=false,exists=false;
   foreach(var c in p.cars){
    if(!seen.TryAdd(c.id,c)||!float.IsFinite(c.hp+c.speed+c.yaw+c.x+c.z+c.steering+c.drift))
     throw new Exception($"Duplicate or invalid actor {c.id}");
    if(c.id==id){center=Pos(c);onRoad=!c.parked;exists=true;}
   }
   if(!exists)throw new Exception("Self absent from live frame");
   foreach(var real in f.poses){
    if(real.kind>0&&(!onRoad||V.DistanceSquared(real.point,center)>800*800))continue;
    if(!seen.Remove(real.id,out var car))throw new Exception($"Missing {real.id} at {p.stamp:F4}");
    float diff=V.Distance(Pos(car),real.point);
    maxError=Max(maxError,diff);
    if(diff>.001f||car.kind!=real.kind||car.race!=real.race||car.warp!=real.warp||
     Abs(car.hp-real.hp)>.0001f||car.wear!=real.wear||car.parked!=real.parked||
     Abs(car.yaw-real.yaw)>.001f||Math.Abs(car.burnUntil-real.flame)>.001)
     throw new Exception($"Pose/damage mismatch driver={id} entity={car.id} t={p.stamp}");
    entries++;
   }
   if(seen.Count!=0)throw new Exception("Unexpected out-of-range actor");
   if(++f.readers==2)common++;
   if(now-p.stamp>.35)delayed++;
   replicas++;
  }
 }
 FrameLedger ledger;
 public void AuditFrames(){lock(gate)ledger=new();}
 public void VerifyView(int id,RRPacket p){
  lock(gate)ledger.Match(id,p,Now);
 }
 public object Progress(){
  lock(gate){
   return new{ledger.snapshots,ledger.replicas,ledger.common,ledger.entries,ledger.delayed,ledger.maxError,
    ledger.peakCars,ledger.peakParts,ledger.peakActive,peers=peers.Count,races=games.Count,
    ai=ai.Count+storedCount,wrecks=ai.Count(b=>b.car.hp<=0)+storedCount,storedCount,awake=movingParts.Count,sleeping=broken.Count-movingParts.Count,
    records=store.users.Count,workingSet=Environment.WorkingSet,liveBytes=GC.GetTotalMemory(false),
    allocated=GC.GetTotalAllocatedBytes(false),gc0=GC.CollectionCount(0),gc2=GC.CollectionCount(2)};
  }
 }
}
