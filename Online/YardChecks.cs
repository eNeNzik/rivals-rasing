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
