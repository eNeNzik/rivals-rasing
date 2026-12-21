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
   float start=b.roadS,low=b.offset;bool before=false;
   for(int i=0;i<700;i++){
    TrafficFixtureStep();
    if(o.roam==b.roam&&!o.cornering&&o.roadS<b.roadS){before|=b.passing;low=Min(low,b.offset);}
   }
   Debug.Log($"OPPOSING civil={civil} early={before} low={low} moved={start-b.roadS} now={b.offset} hp={b.hp}/{o.hp} other={o.position}");
  }
  EmptyStreet();ResetAt(80);
 }
#if RR_BOT
 void CheckSouthRoad(){
  EmptyStreet();PutCar(XZ(798.71f,-1238.69f),V.left);
  int oldC=civilLimit;civilLimit=200;
  for(int k=0;k<400&&rivals.Count<100;k++)SpawnFree();
  for(int k=0;k<700&&commuters.Count<200;k++)SpawnTraffic();
  Ensure(commuters.Count==200&&rivals.Count==100,"south road density");
  civilLimit=oldC;
  float maxWait=0;int maxCount=0;
  for(int j=0;j<3600;j++){
   if(j==600)PutCar(XZ(294.26f,-1336.59f),V.left);
   if(j==1400)PutCar(XZ(-139.17f,-1216.16f),V.left);
   if(j==2000)PutCar(XZ(270,-1400),V.left);
   TrafficFixtureStep(.05f);
   if(j%10==0&&j<950)for(int n=1;n<seenCount;n++){
    var a=seen[n].who;
    if(a.roam==8&&a.sign==-1&&a.position.x>730&&a.position.x<855&&a.offset<1)
     Debug.Log($"PASS_TRACE t={j*.05f} id={a.driverId} p={a.position.x:F2} off={a.offset:F2} speed={a.roadSpeed:F1} goal={a.laneGoal:F2} angle={a.laneAngle:F2} pass={a.passId} lane={a.lane} return={a.rejoining}");
   }
   if(j%200!=199)continue;
   int stopped=0,wrong=0,all=0;float wait=0;Vehicle worst=null;
   for(int i=1;i<seenCount;i++){
    var b=seen[i].who;V p=seen[i].p;
    if(p.x< -480||p.x>1060||p.z> -1030||p.z< -1550)continue;
    all++;if(b.stoppedFor>4)stopped++;
    if(b.offset<0&&b.stoppedFor>2)wrong++;
    if(b.stoppedFor>wait){wait=b.stoppedFor;worst=b;}
   }
   maxCount=Max(maxCount,stopped);maxWait=Max(wait,maxWait);
   Debug.Log($"ROAD_TEST t={(j+1)/20} total={all} stopped={stopped} opposite={wrong} wait={wait:F1} worst={worst?.position}");
  }
  for(int i=1;i<seenCount;i++){
   var b=seen[i].who;V p=seen[i].p;
   if(b.stoppedFor<12||p.x< -480||p.x>1060||p.z> -1030||p.z< -1550)continue;
   Debug.Log($"ROAD_WAIT {b.driverId} r={b.roam} {b.sign} pos={p} offset={b.offset:F1} pass={b.passId} gate={b.gate?.first?.driverId} dist={b.toGate:F1} blocked={b.exitBlocked} turn={b.cornering} target={b.junction.route} line={b.stopLine:F1} wait={b.stoppedFor:F1} limit={b.speedLimit:F1}");
  }
  Record("south_road",$"peak={maxCount} longest={maxWait:F1}");
  EmptyStreet();ResetAt(80);
 }
#endif
}
#endif
