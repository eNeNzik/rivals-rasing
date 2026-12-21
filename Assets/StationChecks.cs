#if RR_BOT || RR_VERIFY
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 Vehicle StopDriver(Station a,bool civil,float distance){
  var road=routes[a.road];
  V center=StreetAt(road,a.along-distance*a.sign,a.sign,out V f,out int node);
  var e=ClosestRoad(center,out _);
  var b=civil?Make(1,2,civilianNames[0]):Make(3,4);
  b.pace=civil?14:20;
  Place(b,e,a.sign,road.width*.49f,Ground(center+V.Cross(V.up,f)*(road.width*.49f),.04f),f);
  (civil?commuters:rivals).Add(b);b.hp=MaxBody(b);
  return b;
 }
 void CheckStations(){
  Ensure(stations.Count>=12,"fuel station count "+stations.Count);
  EmptyStreet();var a=stations[0];V f=a.forward;
  float money=unbanked,charge=nitro;int mark=marked;
  foreach(var stop in stations){
   Ensure(EnteredStation(stop.point-stop.forward*7,stop.point+stop.forward*7)>=0,"fast repair");
   V through=stop.point-stop.right*(stop.offset-routes[stop.road].width*.49f);
   Ensure(EnteredStation(through-stop.forward*6,through+stop.forward*6)<0,"through traffic");
   Debug.Log($"STATION road={stop.road} s={stop.along} sign={stop.sign} pos={stop.point}");
  }
  PutCar(a.point,f);damage=.91f;frontWear=.7f;vel=f*15;marked=FuelStart;
  float originalNitro=nitro;
  ServiceCars(loc-f*6);
  Ensure(damage==0&&frontWear==0&&vel==f*15&&nitro==originalNitro&&unbanked==money&&marked<0,"repair at speed");
  damage=.2f;ServiceCars(loc-f*.5f);Ensure(damage==.2f,"no repeated repair");Repair();
  foreach(bool civil in new[]{true,false}){
   EmptyStreet();PutCar(Ground(a.point-f*75),f);
   var b=StopDriver(a,civil,51);HitBot(b,f,f,10,true,.28f);b.hp=.3f*MaxBody(b);b.stagger=0;
   for(int j=0;j<440;j++){TrafficFixtureStep();ServiceBot(b);}
   Ensure(b.hp==MaxBody(b)&&b.offset<a.offset-1.6f&&V.Dot(b.position-a.point,f)>9,"service detour "+civil+" hp="+b.hp+" pos="+b.position+" offset="+b.offset);
   b.hp=.2f*MaxBody(b);racing=true;b.roadS=a.along-21*a.sign;
   float goal=b.lane,speed=17;PlanService(b,ref goal,ref speed);
   Ensure(goal==b.lane&&speed==17,"no racing detour");
   b.position=a.point;b.beforeMove=b.position-f*6;ServiceBot(b);
   Ensure(b.hp==MaxBody(b),"incidental race repair");b.hp=0;ServiceBot(b);Ensure(b.hp==0,"no resurrection");
   racing=false;
  }
  EmptyStreet();ResetAt(80);marked=mark;nitro=charge;
  Debug.Log("STATION_PASS player=true civil=true racer=true race=true");
  Record("station_pass","both NPC types, race pass-through and no double repair");
 }
 void CheckAllEntries(){
  int passedEntries=0;
  foreach(var a in stations)foreach(bool civil in new[]{true,false}){
   EmptyStreet();PutCar(Ground(a.point-a.forward*72),a.forward);
   var b=StopDriver(a,civil,50);b.hp=MaxBody(b)*.35f;
   for(int i=0;i<300&&b.hp<MaxBody(b);i++){TrafficFixtureStep(.025f);ServiceBot(b);}
   if(b.hp==MaxBody(b))passedEntries++;
   else Debug.Log($"SERVICE_MISS road={a.road} civil={civil} pos={b.position} d={V.Dot(b.position-a.point,a.forward)} offset={b.offset} hp={b.hp}");
  }
  EmptyStreet();ResetAt(80);
  Debug.Log($"SERVICE_ENTRIES {passedEntries}/{stations.Count*2}");
  Ensure(passedEntries==stations.Count*2,"station drive through");
 }
 void CheckQueueLaunch(){
  foreach(bool civil in new[]{true,false}){
   EmptyStreet();PutCar(Ground(XZ(705,-1190)),V.right);
   var front=HighwayDriver(625,!civil,14,1);
   var mid=HighwayDriver(616,civil,15,1);
   var rear=HighwayDriver(607,!civil,14,1);
   var opposite=HighwayDriver(651,true,17,-1);
   foreach(var b in new[]{front,mid,rear}){
    b.roadSpeed=0;b.stoppedFor=3;b.turnDistance=320;b.queuePass=b==mid;
   }
   SnapshotTraffic(V.right);
   Survey(mid,routes[mid.roam].width,mid.lane,15,.1f,false);
   Ensure(!mid.passing,"queue does not pass into oncoming traffic");
   RemoveAt(commuters,commuters.IndexOf(opposite));
   SnapshotTraffic(V.right);Survey(mid,routes[mid.roam].width,mid.lane,15,.1f,false);
   Ensure(mid.passing,"middle launch "+civil+" gate="+mid.toGate);
   // Keep the first car waiting while the second steers around it.
   front.pace=0;rear.pace=0;
   float low=mid.offset;
   for(int j=0;j<420;j++){TrafficFixtureStep();low=Min(low,mid.offset);}
   Ensure(mid.position.x>645&&mid.offset>1.7f&&low<0&&mid.hp==1&&front.hp==1,"queue pass "+civil+" "+mid.position+" min="+low);
   Debug.Log($"QUEUE_PASS middle=true civil={civil} x={mid.position.x:F1} minLane={low:F1}");
  }
  EmptyStreet();ResetAt(80);
 }
}
#endif
