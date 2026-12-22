#if RR_VERIFY
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Rivals {
 IEnumerator CheckFerrovia(){
  BeginFrameSet("Ferrovia",1536,864,2); SelectCar(0);Drive();
  EmptyStreet();
  var centre=suburbs[4];var station=centre+XZ(-20.12f,19.58f);
  yield return SetScene(station,Quaternion.Euler(0,294.9f,0)*V.forward,0);
  var queue=new List<Vehicle>();
  int total=0,stuck=0,hits=0;
  float loss=0,maxStep=0;
  for(int trial=0;trial<10;trial++){
   EmptyStreet();queue.Clear();
   PutCar(Ground(station,.04f),Quaternion.Euler(0,294.9f,0)*V.forward);
   void File(int path,int sign,float at,int n,bool staticCar=false){
    var r=routes[path];
    float s=r.choices.Find(c=>(c.gate.center-centre).sqrMagnitude<4).enter;
    for(int j=0;j<n;j++){
     float distance=at+j*7.94f,along=s-sign*distance;
     V p=StreetAt(r,along,sign,out var dir,out int node);
     int type=queue.Count%civilTypes.Length;
     bool civil=staticCar||(queue.Count+trial)%3!=1;
     var b=civil?Make(civilTypes[type],j%4,civilianNames[type]):Make((queue.Count+trial)%9,3);
     node-=sign>0?1:0;
     var e=new Edge(r.path[node],r.path[node+1],r.id,r.width){node=node};
     float lane=r.width*.49f;b.pace=civil?12:18;
     Place(b,e,sign,lane,Ground(p+V.Cross(V.up,dir)*lane,.04f),dir);
     b.roadSpeed=0;b.itinerary=4321*queue.Count+14;ChooseTurn(b);
     if(staticCar){
      b.hp=0;b.heading=Quaternion.Euler(0,trial switch{6=>31,7=>-38,8=>65,9=>-74,_=>0},0)*dir;
      b.Show(b.position,Incline(p,b.heading),0,0);b.drift=V.zero;b.burn=.004f;Burn(b,.01f);
      salvage.Add(b);
     }else{
      queue.Add(b);(civil?commuters:rivals).Add(b);
     }
    }
   }
   float obstacle=new[]{14.5f,17,12,25,21.5f,10,14.5f,17,20,13}[trial];
   File(97,-1,obstacle,1,true);File(97,-1,obstacle+(trial>=6?9.4f:7.68f),10);
   File(41,1,15,6);
   if(trial>0)File(97,1,15.7f,4);
   if(trial>1)File(41,-1,15.3f,4);
   var passed=new HashSet<int>();
   bool record=ReviewOption("-rrtrafficfilm")&&trial==6;
   int elapsedSteps=0;
   var old=new V[queue.Count];
   for(int k=0;k<2000;k++){
    for(int j=0;j<queue.Count;j++)old[j]=queue[j].position;
    TrafficFixtureStep(.04f);
    elapsedSteps++;
    for(int j=0;j<queue.Count;j++){
     var b=queue[j];if(passed.Contains(b.driverId))continue;
     maxStep=Max(maxStep,Flat(b.position-old[j]).magnitude);
     loss=Max(loss,1-b.hp);
     if(V.Dot(Flat(b.position-centre),b.trackDir)>22){
      if(trial==9)Debug.Log($"CROSS_CLEAR id={b.driverId} seconds={elapsedSteps*.04f} from={j}");
      passed.Add(b.driverId);
      if(b.hp<.999f)hits++;
     }
    }
    if((trial==0||trial==6)&&(k==0||k==42||k==98||k==244||k==776||k==1256)){
     FrameAt(Ground(centre+XZ(-9,24),12),Ground(centre+XZ(20,-3),1),49);
     ReviewCapture("t"+trial+"flows"+k);
    }
    if(record&&k>=100&&k<475){
     float u=(k-100)/375f;
     FrameAt(Ground(centre+XZ(4+u*13,-14),7.6f-u*3.18f),Ground(centre+XZ(13+u*3,3),1),50);
     ReviewCapture((k-100).ToString("D4"),true,false);
    }
    if(k%200==0)yield return null;
    if(passed.Count==queue.Count)break;
   }
   total+=queue.Count;stuck+=queue.Count-passed.Count;
   Debug.Log($"FERROVIA_RUN trial={trial} crossed={passed.Count}/{queue.Count} t={elapsedSteps*.04f} worst_loss={loss} step={maxStep}");
   var front=queue.Find(v=>!passed.Contains(v.driverId));
   if(front!=null){
    GatherStops(front);
    string reason="";float u=front.turnU;
    if(front.cornering)for(int k=1;k<=120;k++){
     var t=Lerp(u,1,k/120f);var p=front.bend.Point(t);var f=front.bend.Tangent(t).normalized;
     if(Occupied(front,p,f)){reason="occupied "+p;break;}
     if(front.bend.Curvature(t)>.36f){reason="curvature "+t+" "+front.bend.Curvature(t);break;}
     if(Clearance(p)>-.92f){reason="shoulder";break;}
    }
    Debug.Log($"FERROVIA_ROOT {trial} #{front.driverId} u={u} dodge={front.bypass} shift={front.bend.bow} reason={reason}");
    for(int k=0;k<seenCount;k++){
     var o=seen[k];var dif=o.p-Flat(front.position);
     float ahead=V.Dot(dif,front.trackDir);
     if(ahead>0&&ahead<20&&Abs(V.Dot(V.Cross(V.up,front.trackDir),dif))<6)
      Debug.Log($"FERROVIA_NEAR {trial} #{o.who.driverId} r={o.who.roam} delta={dif} heading={o.heading} v={o.v} hp={o.who.hp} extent={o.half}/{o.width}");
    }
   }
   int left=0;
   foreach(var b in queue)if(!passed.Contains(b.driverId)&&left++<14)
    Debug.Log($"FERROVIA_WAIT {trial} #{b.driverId} R{b.roam}({b.sign})->{b.junction.route} {Flat(b.position-centre)} v={b.roadSpeed:F1} gate={b.gate?.first?.driverId} at={b.toGate:F1}/{b.stopLine:F1} pass={b.passing} off={b.offset:F1} allowed={b.admitted} exit={!b.exitBlocked} turn={b.cornering} limit={b.speedLimit:F1} hp={b.hp:F2}");
  }
  Ensure(stuck==0&&loss<.001f&&maxStep<1.3f,"Ferrovia crossing stuck "+stuck+" loss "+loss+" step "+maxStep);
  Debug.Log($"FERROVIA_PASS crossed={total} speedSteps={maxStep} hits={hits}");
  EmptyStreet();
 }
}
#endif
