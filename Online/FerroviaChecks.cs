using static System.MathF;
using V=System.Numerics.Vector2;

sealed partial class Host {
 void TestFerrovia(){
  int moved=0,total=0,hits=0;
  V center=new(9150,-5760);
  for(int trial=0;trial<10;trial++){
   ai.Clear();impacts.Clear();
   var queue=new List<Bot>();
   void File(int id,int sign,float at,int count,bool wreck=false){
    var road=world.roads[id];
    var street=streets[road];
    var branch=road.options.First(t=>V.Distance(street.At(t.enter,sign,out _,out _),center)<2);
    for(int j=0;j<count;j++){
     int kind=wreck||(queue.Count+trial)%3!=1?1:2;
     float s=branch.enter-sign*(at+j*7.94f),lane=road.width*.49f;
     V p=street.At(s,sign,out var dir,out _)+Right(dir)*lane;
     var bot=new Bot{road=road,index=street.Segment(s,sign),sign=sign,speed=kind==1?12:18,lane=lane,offset=lane,
      car=new(){kind=kind,id=--serial,model=queue.Count%(kind==1?20:9),hp=wreck?0:kind==1?.51f:1,x=p.X,z=p.Y,yaw=Yaw(dir)+(wreck?trial switch{6=>31,7=>-38,8=>65,9=>-74,_=>0}:0)}};
     ai.Add(bot);if(!wreck)queue.Add(bot);
    }
   }
   float obstacle=new[]{14.5f,17,12,25,21.5f,10,14.5f,17,20,13}[trial];
   File(97,-1,obstacle,1,true);File(97,-1,obstacle+(trial>=6?9.4f:7.68f),10);
   File(41,1,15,6);
   if(trial>0)File(97,1,15.7f,4);
   if(trial>1)File(41,-1,15.3f,4);
   var passed=new HashSet<int>();
   int steps=0;var damage=new HashSet<int>();
   for(int k=0;k<30*80;k++){
    Tick(1f/30,(k+1d)/30);steps++;
    foreach(var b in queue){
     if(passed.Contains(b.car.id))continue;
     if(b.car.hp<(b.car.kind==1?.509f:.999f)&&damage.Add(b.car.id)){
      foreach(var g in ai.Where(g=>V.DistanceSquared(Pos(g.car),Pos(b.car))<64))
       Console.WriteLine($"FERROVIA_HIT {trial} k={k} who={g.car.id} p={Pos(g.car)-center} v={g.car.speed:F1} yaw={g.car.yaw:F1} hp={g.car.hp:F3} pass={g.passing} limit={g.limit:F1} lane={g.offset:F1} next={g.avoid:F1} turn={g.trip.bending} lead={g.response.leader} admitted={g.approach.admitted}");
     }
     if(V.Dot(Pos(b.car)-center,Dir(b.car.yaw))>22){
      passed.Add(b.car.id);if(b.car.hp<(b.car.kind==1?.509f:.999f))hits++;
     }
    }
    if(passed.Count==queue.Count)break;
   }
   moved+=passed.Count;total+=queue.Count;
   Console.WriteLine($"FERROVIA_RUN trial={trial} crossed={passed.Count}/{queue.Count} t={steps/30f:F2} hits={hits}");
   foreach(var b in queue.Where(b=>!passed.Contains(b.car.id)))Console.WriteLine($"FERROVIA_WAIT {trial} #{b.car.id} R{b.trip.road?.id} {Pos(b.car)-center} v={b.car.speed:F2} gate={b.approach.node} at={b.approach.toGate:F1}/{b.approach.line:F1} allowed={b.approach.admitted} exit={b.approach.open} lead={b.response.leader} pass={b.passing} lane={b.offset:F1} turn={b.trip.bending} limit={b.limit:F1} hp={b.car.hp}");
  }
  ai.Clear();impacts.Clear();
  RequireDrive(moved==total&&hits==0,$"Ferrovia crossing {moved}/{total} damage={hits}");
 }
}
