using static System.MathF;
using V=System.Numerics.Vector2;
sealed partial class Host {
 internal void TestTownNetwork(){
  int moved=0,total=0,hits=0;float longest=0;
  V[] centers=[new(2920,4680),new(3240,-5360),new(6060,-370),new(9820,4390),new(9150,-5760),new(3730,9040),new(1800,-8670)];
  for(int trial=0;trial<3;trial++)for(int town=0;town<centers.Length;town++){
   V center=centers[town];
   ai.Clear();impacts.Clear();
   var queue=new List<Bot>();var arms=new List<V>();
   for(int index=0;index<world.roads.Length;index++){
    var road=world.roads[trial==1?world.roads.Length-1-index:index];
    var street=streets[road];
    var branch=road.options.FirstOrDefault(t=>V.Distance(street.At(t.enter,1,out _,out _),center)<2);
    if(branch==null)continue;
    for(int sign=-1;sign<=1;sign+=2){
     if(Room(street,branch.enter,-sign)<94)continue;
     street.At(branch.enter-sign*21,sign,out V h,out _);
     if(arms.Exists(e=>V.Dot(e,h)>.954f))continue;
     arms.Add(h);
     for(int j=0;j<(trial==2?9:5);j++){
      int kind=(queue.Count+trial)%3!=1?1:2;
      float start=Max(14,stopLines[(branch,sign)])+(trial==2?2:0);
      float s=branch.enter-sign*(start+j*7.78f),lane=road.width*.49f;
      V p=street.At(s,sign,out var dir,out _)+Right(dir)*lane;
      var bot=new Bot{road=road,index=street.Segment(s,sign),sign=sign,speed=kind==1?12:18,lane=lane,offset=lane,
       car=new(){kind=kind,id=--serial,model=(queue.Count+trial*7)%(kind==1?20:12),hp=kind==1?.51f:1,x=p.X,z=p.Y,yaw=Yaw(dir)}};
      ai.Add(bot);queue.Add(bot);
     }
    }
   }
   RequireDrive(arms.Count>=4,"approaches in town "+town+" = "+arms.Count);
   var passed=new HashSet<int>();var entered=new HashSet<int>();
   int steps=0,last=0;var damage=new HashSet<int>();
   for(int k=0;k<30*105;k++){
    Tick(1f/30,(k+1d)/30);steps++;
    foreach(var b in queue){
     if(passed.Contains(b.car.id))continue;
     if(b.car.hp<(b.car.kind==1?.509f:.999f)&&damage.Add(b.car.id)){
      foreach(var g in ai.Where(g=>V.DistanceSquared(Pos(g.car),Pos(b.car))<64))
       Console.WriteLine($"TOWN_HIT {town} {trial} k={k} who={g.car.id} p={Pos(g.car)-center} v={g.car.speed:F1} yaw={g.car.yaw:F1} hp={g.car.hp:F3} pass={g.passing} limit={g.limit:F1} lane={g.offset:F1} next={g.avoid:F1} turn={g.trip.bending} lead={g.response.leader} admitted={g.approach.admitted}");
     }
     if(V.DistanceSquared(Pos(b.car),center)<17*17)entered.Add(b.car.id);
     if(entered.Contains(b.car.id)&&V.Dot(Pos(b.car)-center,Dir(b.car.yaw))>25){
      passed.Add(b.car.id);longest=Max(longest,(steps-last)/30f);last=steps;
     }
    }
    if(passed.Count==queue.Count)break;
   }
   moved+=passed.Count;total+=queue.Count;hits+=damage.Count;
   Console.WriteLine($"TOWN_RUN town={town} trial={trial} crossed={passed.Count}/{queue.Count} t={steps/30f:F2} gap={longest} hits={damage.Count}");
   foreach(var b in queue.Where(b=>!passed.Contains(b.car.id)))Console.WriteLine($"TOWN_WAIT {town} {trial} #{b.car.id} R{b.trip.road?.id} {Pos(b.car)-center} v={b.car.speed:F2} gate={b.approach.node} at={b.approach.toGate:F1}/{b.approach.line:F1} allowed={b.approach.admitted} exit={b.approach.open} lead={b.response.leader} pass={b.passing} lane={b.offset:F1} turn={b.trip.bending} limit={b.limit:F1} hp={b.car.hp}");
  }
  ai.Clear();impacts.Clear();
  Console.WriteLine($"TOWN_SUMMARY crossed={moved}/{total} hits={hits} longestGap={longest}");
  RequireDrive(moved==total&&hits==0,"TOWNS_PASS");
 }
}
static partial class NetChecks {
 public static void TownGrid(){
  Sandbox("TownGrid");
  using var host=new Host(new Options{port=0,bind="127.0.0.1",civilians=0,racers=0,emptyServer="always"});
  host.TestTownNetwork();
 }
}
