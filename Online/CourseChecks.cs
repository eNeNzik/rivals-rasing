using static System.MathF;
using V=System.Numerics.Vector2;

sealed partial class Host {
 // An unscripted driver must actually pass every ring. Count the gate
 // intersection from its wheel path independently of the host's ranking.
 internal void Courses(int seed,int tick){
  int count=0,offRoad=0,boost=0,drift=0,gates=0,failed=0;
  int badBoost=0;
  float worstAngle=0,worstLane=0;
  foreach(int level in new[]{0,1,2})for(int i=0;i<world.courses.Length;i++){
   int n=i+1;
   var road=world.courses[i];
   double duration=road.deadline>0?road.deadline:Max(320,streets[road].length/12);
   var game=games[n]=new(){id=n,sealedGrid=true,rules=new(){botDifficulty=level,allowNitro=true}};
   int slot=(seed+i)%4;
   var (p,yaw)=Grid(road,slot);
   var b=new Bot{road=road,course=n,index=streets[road].Segment(GridMetres(road,slot),1),lane=slot%2==0?2.2f:-2.2f,
    speed=TrafficPhysics.RacePace(level,slot,48),
    car=new(){race=n,id=--serial,kind=2,model=(i+slot)%world.racers.Length,x=p.X,z=p.Y,yaw=yaw}};
   ai.Add(b);
   var c=b.car;int next=1;
   double finish=0;
   float worst=0;int bursts=0;bool boosting=false;
   for(int j=1;j<=duration*tick;j++){
    double t=j/(double)tick;
    V start=Pos(c);float before=c.yaw;
    Tick(1f/tick,t);
    if(!float.IsFinite(c.x+c.z+c.yaw+c.speed+c.hp))throw new Exception("Invalid race position");
    worstAngle=Max(worstAngle,Abs(Turn(c.yaw,before))*tick);
    worstLane=Max(worstLane,Abs(b.offset));
    if(c.boost&&!boosting){bursts++;boost++;if(level!=2)badBoost++;}
    boosting=c.boost;
    if(Abs(c.drift)>4){drift++;if(level!=2)badBoost++;}
    if(b.skill.dirt)offRoad++;
    if(next<road.gates.Length){
     V gate=Point(road,road.gates[next]),d=Pos(c)-start;
     float dist=V.Distance(gate,start+d*Math.Clamp(V.Dot(gate-start,d)/Max(.0001f,d.LengthSquared()),0,1));
     if(dist<=road.width+1.35f){next++;gates++;}
    }
    worst=Max(worst,Abs(b.offset));
    if(c.hp<=0||c.race==0){
     if(c.hp>0&&game.finished==1)finish=t;
     break;
    }
   }
   V arrival=Pos(c);
   float arrivalHP=c.hp;
   // A finished bot outside every view is normally recycled. Keep a
   // spectator close to the stripe and away from the vehicle's path.
   var witness=peers[91]=new Peer{p=new(){id=91},driving=true,car=new(){id=91}};
   Place(witness.car,arrival+new V(285,-330));
   float retreat=0;
   if(finish>0)for(int k=1;k<=tick*4;k++){
    Tick(1f/tick,finish+k/(double)tick);
    retreat=Max(retreat,Abs(b.offset));
   }
   peers.Remove(91);
   float runout=V.Distance(Pos(c),arrival);
   bool ok=next==road.gates.Length&&finish>0&&c.race==0&&b.course==0&&c.hp>=arrivalHP&&runout>20;
   if(!ok||retreat>8)Console.WriteLine($"RUNOUT course={n} level={level} lane={retreat:F2} advance={runout:F2} hp={arrivalHP:F2}/{c.hp:F2} road={b.trip.road?.id} speed={c.speed}");
   Console.WriteLine($"COURSE n={n} level={level} finish={finish:F1} gates={next-1}/{road.gates.Length-1} maxLane={worst:F2} nitro={bursts} hp={c.hp:F2} index={b.index} position={arrival} roll={runout:F1} outcome={(ok?"passed":"failed")}");
   if(!ok)failed++;
   count++;ai.Clear();games.Clear();impacts.Clear();
  }
  NetChecks.Metric("courses",new{seed,tick,count,gates,worstAngle,worstLane,offRoad,boost,badBoost,drift,failed});
  if(failed>0||worstAngle>90.1f||boost==0||badBoost!=0||drift==0)throw new Exception("Check course results");
 }
}
static partial class NetChecks {
 public static void Courses(string[] args){
  Sandbox("RaceField");
  int seed=Argument(args,"--seed",93021,0,int.MaxValue-4096),tick=Argument(args,"--tick",30,10,90);
  using var host=new Host(new Options{port=0,bind="127.0.0.1",civilians=0,racers=0,tickRate=tick,emptyServer="always"});
  if(args.Contains("--field")){
   host.FieldRaces(Argument(args,"--level",1,0,2),tick,Argument(args,"--first",1,1,host.Calendar.Length),
    Argument(args,"--last",host.Calendar.Length,1,host.Calendar.Length),seed,args.Contains("--trace"));
  }else host.Courses(seed,tick);
  Console.WriteLine("COURSES_PASS");
 }
}
