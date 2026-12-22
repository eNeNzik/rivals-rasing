using System.Diagnostics;
using V=System.Numerics.Vector2;
sealed partial class Host {
 // Inert bodies spread over several grid cells. Every ID must survive
 // storage, renewed driver interest, an impact and a second rest.
 public void CheckYard(){
  const int count=1024;
  var road=TestStreet();
  var list=new RRCar[count];
  for(int i=0;i<count;i++){
   var b=TestDriver(road,1,24+(i/32)*58,(i%32)*58,0,0);
   b.car.hp=0;b.car.wear="MQkQGQ==";WriteOff(b,1);list[i]=b.car;
  }
  for(int i=0;i<12;i++)Tick(1f/30,45+i/30d);
  GC.Collect();GC.WaitForPendingFinalizers();
  using var usage=new Usage();
  var sw=Stopwatch.StartNew();
  for(int i=0;i<600;i++)Tick(1f/30,46+i/30d);
  double elapsed=sw.Elapsed.TotalMilliseconds;
  var ids=Cars().Select(c=>c.id).ToHashSet();
  NetChecks.Metric("yard",new{count,steps=600,ms=elapsed,active=ai.Count,retained=ids.Count,resources=usage.Snapshot()});
  RequireDrive(ids.Count==count&&list.All(c=>ids.Contains(c.id)&&c.hp==0&&c.burnUntil==21&&c.wear=="MQkQGQ=="),"all identities, dents and burn times preserved");
  var first=list[0];
  RequireDrive(!Vacant(new RRCar{kind=2},Pos(first),Dir(0),.72f),"sleeping car occupies its original parking space");
  RequireDrive(ai.Count==0&&Collect().Length==0,"retired bodies outside the active solver");
  var viewer=new Peer{p=new(),driving=true};
  Place(viewer.car,Pos(first)-new V(0,710));
  viewer.bodies.Begin(71);ShowStored(viewer);
  var delta=viewer.bodies.Delta();
  var patch=System.Text.Json.JsonSerializer.Deserialize<RRPacket>(delta.Bytes.AsSpan(0,delta.Length),Wire.Json);
  RequireDrive(patch.cars.Select(c=>c.id).Order().SequenceEqual(list.Where(c=>V.DistanceSquared(Pos(c),Pos(viewer.car))<=800*800).Select(c=>c.id).Order()),
     "late viewer sees the complete stored subset at 710 m");
  WakePath(Pos(first)-new V(0,60),Pos(first)+new V(0,12));
  RequireDrive(ai.Any(b=>b.car==first)&&ai.Count+storedCount==count,"delayed movement wakes original body on the swept path");
  StoreWrecks(72);
  var lead=TestDriver(road,2,20,0,0,30);
  StoreWrecks(73);Collect();
  var target=ai.Single(b=>b.car==first);
  RequireDrive(Crash(lead.car,target.car,73)&&target.slide.Length()>.1f&&lead.car.hp<1,"returning traffic hits stored car");
  for(int i=1;i<=300;i++)CoastWreck(target,1f/60,73+i/60d);
  ai.Remove(lead);StoreWrecks(85);
  RequireDrive(storedCount==count&&first.z>15024&&StoredCars().Single(c=>c.id==first.id)==first,"new position retained after a second sleep");
  Console.WriteLine($"YARD_SLEEP count={count} stored={storedCount} movement={first.z-15024:F3}");

 }
}
static partial class NetChecks {
 public static void Yard(){
  Sandbox("Yard");
  using var host=new Host(new Options{port=0,bind="127.0.0.1",civilians=0,racers=0,emptyServer="always"});
  host.CheckYard();
  Console.WriteLine("YARD_PASS");
 }
}
