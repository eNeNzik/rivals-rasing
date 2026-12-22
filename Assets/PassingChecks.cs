#if RR_BOT || RR_VERIFY
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Rivals {
 Vehicle HighwayDriver(float x,bool civil,float speed,int sign){
  var road=routes[8];
  var e=ClosestRoad(XZ(x,-1240),out V center);
  Ensure(e.id==8,"southern approach "+x+" "+e.id);
  V dir=e.dir*sign;
  var b=civil?Make(1,2,civilianNames[0]):Make(3,4);
  b.pace=speed;Place(b,e,sign,road.width*.49f,Ground(center+V.Cross(V.up,dir)*(road.width*.49f),.04f),dir);
  (civil?commuters:rivals).Add(b);
  return b;
 }
 void CheckPassing(){
  foreach(bool civil in new[]{true,false}){
   EmptyStreet();PutCar(Ground(XZ(798.71f,-1238.69f)),Quaternion.Euler(0,261.8f,0)*V.forward);
   var b=HighwayDriver(823,civil,civil?14:19,-1);
   var o=HighwayDriver(695,!civil,24,1);
   float start=b.roadS,low=b.offset;bool before=false,halt=false;
   for(int i=0;i<700;i++){
    TrafficFixtureStep();
    halt|=b.stoppedFor>.25f;
    if(o.roam==b.roam&&!o.cornering&&o.roadS<b.roadS){before|=b.passing;low=Min(low,b.offset);}
   }
   Ensure(!before&&low>2.5f&&halt&&start-b.roadS>45&&b.offset>2&&b.hp==1&&o.hp==1,"oncoming around bend "+civil+" "+before+" "+halt+" "+b.position);
   Debug.Log($"OPPOSING civil={civil} early={before} low={low} moved={start-b.roadS} now={b.offset} hp={b.hp}/{o.hp} other={o.position}");
  }
  EmptyStreet();ResetAt(80);
 }
 void CheckStandstill(){
  foreach(bool civil in new[]{true,false}){
   EmptyStreet();
   var b=TestDriver(462,civil,civil?14:18);
   cityClock=9.5; // 6.5 seconds of queue, then a full green phase
   var oncoming=TestDriver(494,true,0,-1);
   float minGap=99;
   for(int i=0;i<325;i++){
    TrafficFixtureStep();
    minGap=Min(minGap,496-b.position.x-Fleet[b.type].half-CarSpec.half);
   }
   Ensure(b.stoppedFor>1&&!b.passing&&minGap>2.65f&&minGap<3.85f,"stop before pulling out "+civil+" "+minGap);
   RemoveAt(commuters,commuters.IndexOf(oncoming));
   for(int i=0;i<358;i++)TrafficFixtureStep();
   Ensure(b.position.x>515&&b.offset>1.5f&&damage==0&&b.hp==1,"pass after full stop "+civil+" "+b.position);
   Debug.Log($"REST_PASS civil={civil} clearance={minGap:F2} end={b.position}");
   // The player has left. A stranded driver is in the opposing lane,
   // facing a stopped car with just enough space to steer back.
   EmptyStreet();PutCar(XZ(363,-testLane),V.right);
   b=TestDriver(440,civil,13);
   var other=TestDriver(449,true,0,-1);
   TestDriver(434,true,0);
   b.offset=-testLane;b.roadSpeed=0;
   b.Show(Ground(XZ(440,testLane),.04f),Quaternion.LookRotation(V.right),0,0);
   for(int i=0;i<290;i++)TrafficFixtureStep();
   Ensure(b.hp==1&&other.hp==1&&b.position.x>460&&b.offset>2,"resume head-on "+civil+" "+b.position);
   // A late arrival is spotted while the manoeuvre can still be cancelled.
   EmptyStreet();b=TestDriver(466,civil,14);
   for(int j=0;j<65&&b.offset>2.7f;j++)TrafficFixtureStep();
   Ensure(b.passing,"late arrival setup");
   other=TestDriver(514,true,17,-1);
   for(int j=0;j<520;j++)TrafficFixtureStep();
   // The interrupted overtake arrives at a red signal. The vehicle must
   // return to its own queue and then get through the next green.
   if(civil){
    Ensure(b.position.x<497&&b.offset>2.5f&&b.roadSpeed<.26f&&b.hp==1&&other.hp==1,"red queue after late arrival "+b.position);
    for(int j=0;j<565;j++)TrafficFixtureStep();
   }
   Ensure(b.hp==1&&other.hp==1&&b.position.x>510&&other.position.x<455&&damage==0,"late arrival "+civil+" "+b.position+" "+other.position);
  }
  Record("passing_pass","civilian and racer: blind curve, full stop, reentry and late arrival");
  EmptyStreet();ResetAt(80);
 }
#if RR_BOT
 void CheckCoastalQueue(){
  EmptyStreet();PutCar(Ground(XZ(-1113,-795)),Quaternion.Euler(0,189,0)*V.forward);
  int oldC=civilLimit,oldF=freeLimit;long oldProgress=completed;bool oldTraffic=traffic,oldBots=bots;
  completed=63;civilLimit=200;freeLimit=100;bots=traffic=true;
  for(int k=0;k<500&&rivals.Count<100;k++)SpawnFree();
  for(int k=0;k<700&&commuters.Count<200;k++)SpawnTraffic();
  V f=Quaternion.Euler(0,angle,0)*V.forward;
  int peak=0,final=0;float longest=0;
  for(int i=0;i<3000;i++){
   UpdateRivals(.05f,f,V.Cross(V.up,f),0);TrafficStep(.05f,f,V.Cross(V.up,f));SeparateTraffic(.05f);
   if(i%200!=199)continue;
   int count=0,nearby=0;float worst=0;
   for(int n=1;n<seenCount;n++){
    var b=seen[n].who;
    if(Flat(b.position-loc).sqrMagnitude>425*425||b.hp<=0)continue;
    nearby++;if(b.stoppedFor>4)count++;
    if(i==2999&&b.stoppedFor>14)Debug.Log($"COAST_WAIT {b.driverId} road={b.roam} sign={b.sign} pos={b.position} offset={b.offset:F1} wait={b.stoppedFor:F1} first={b.gate?.first?.driverId} toGate={b.toGate} limit={b.speedLimit} pass={b.passId}");
    worst=Max(worst,b.stoppedFor);
   }
   peak=Max(peak,count);final=count;longest=Max(longest,worst);
   Debug.Log($"COAST_TEST t={(i+1)/20} near={nearby} stopped={count} wait={worst:F1}");
  }
  Ensure(final<8&&longest<45,"coastal traffic stalled "+final+" longest="+longest);
  Record("coast_queue",$"peak={peak} end={final} wait={longest:F1}");
  Debug.Log($"COAST_RESULT peak={peak} end={final} longest={longest:F1}");
  civilLimit=oldC;freeLimit=oldF;traffic=oldTraffic;bots=oldBots;completed=oldProgress;
  EmptyStreet();ResetAt(80);
 }
 void CheckSouthRoad(bool live=false){
  EmptyStreet();PutCar(XZ(798.71f,-1238.69f),V.left);
  int oldC=civilLimit,oldF=freeLimit;bool oldTraffic=traffic,oldBots=bots;
  // The fixed comparison keeps the old 1320 m pool and the same spawn
  // sequence. Live mode uses the player's full 100 + 200 density settings.
  civilLimit=200;freeLimit=100;bots=traffic=live;
  for(int k=0;k<400&&rivals.Count<100;k++)SpawnFree();
  for(int k=0;k<700&&commuters.Count<200;k++)SpawnTraffic();
  Ensure(commuters.Count==200&&rivals.Count==100,"south road density");
  float maxWait=0,afterClear=0;int maxCount=0,finalQueue=0,wrongLast=0;
  for(int j=0;j<3600;j++){
   if(j==600)PutCar(XZ(294.26f,-1336.59f),V.left);
   if(j==1400)PutCar(XZ(-139.17f,-1216.16f),V.left);
   if(j==2000)PutCar(XZ(270,-1400),V.left);
   if(live){
    UpdateRivals(.05f,V.left,V.forward,0);
    TrafficStep(.05f,V.left,V.forward);SeparateTraffic(.05f);
   }else TrafficFixtureStep(.05f);
   if(j%200!=199)continue;
   int stopped=0,wrong=0,all=0;float wait=0;Vehicle worst=null;
   for(int i=1;i<seenCount;i++){
    var b=seen[i].who;V p=seen[i].p;
    if(p.x< -480||p.x>1060||p.z> -1030||p.z< -1550)continue;
    all++;if(b.stoppedFor>4)stopped++;
    if(b.offset<0&&b.stoppedFor>2)wrong++;
    if(b.stoppedFor>wait){wait=b.stoppedFor;worst=b;}
   }
   if(j>=2400)afterClear=Max(afterClear,wait);
   finalQueue=stopped;wrongLast=wrong;maxCount=Max(maxCount,stopped);maxWait=Max(wait,maxWait);
   Debug.Log($"ROAD_TEST t={(j+1)/20} total={all} stopped={stopped} opposite={wrong} wait={wait:F1} worst={worst?.position}");
  }
  for(int i=1;i<seenCount;i++){
   var b=seen[i].who;V p=seen[i].p;
   if(b.stoppedFor<12||p.x< -480||p.x>1060||p.z> -1030||p.z< -1550)continue;
   Debug.Log($"ROAD_WAIT {b.driverId} r={b.roam} {b.sign} pos={p} offset={b.offset:F1} pass={b.passId} angle={b.laneAngle:F2} speed={b.roadSpeed} returning={b.rejoining} gate={b.gate?.first?.driverId} dist={b.toGate:F1} blocked={b.exitBlocked} turn={b.cornering} target={b.junction.route} line={b.stopLine:F1} wait={b.stoppedFor:F1} limit={b.speedLimit:F1}");
  }
  civilLimit=oldC;freeLimit=oldF;traffic=oldTraffic;bots=oldBots;
  Debug.Log($"ROAD_RESULT live={live} peak={maxCount} longest={maxWait:F1} end={finalQueue} opposing={wrongLast} after={afterClear:F1}");
  Ensure(wrongLast==0&&afterClear<45,"sustained traffic deadlock "+live+" "+afterClear);
  Record("south_road",$"live={live} peak={maxCount} longest={maxWait:F1} end={finalQueue} opposing={wrongLast}");
  EmptyStreet();ResetAt(80);
 }
#endif
}
#endif
