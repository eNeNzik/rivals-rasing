#if RR_VERIFY
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Rivals {
 // Stopped queues from every inbound arm. Count only vehicles that
 // actually drove across the junction and reached a street on the far side.
 IEnumerator CheckTowns(){
  BeginFrameSet("Towns",1536,864,2);SelectCar(11);Drive();
  int total=0,stuck=0,damaged=0;
  float maxStep=0,maxWait=0;
  for(int trial=0;trial<3;trial++)for(int id=0;id<suburbs.Length;id++){
   EmptyStreet();V centre=suburbs[id];
   var station=id==1?XZ(3266.76f,-5398.64f):centre+XZ(60,56);
   V aim=(centre-station).normalized;
   if(id==1)yield return SetScene(station,aim,0);
   PutCar(Ground(centre+XZ(-60,-73),.04f),aim);
   var queue=new List<Vehicle>();
   var arms=new List<V>();
   for(int index=0;index<routes.Count;index++){
    var r=routes[trial==1?routes.Count-1-index:index];
    if(r.sharedApproach)continue;
    int i=r.choices.FindIndex(c=>(c.gate.center-centre).sqrMagnitude<4);
    if(i<0)continue;
    var t=r.choices[i];
    for(int sign=-1;sign<=1;sign+=2){
     if((sign>0?t.enter:Extent(r)-t.enter)<94)continue;
     StreetAt(r,t.enter-sign*21,sign,out V dir,out _);
     if(arms.Exists(h=>V.Dot(h,dir)>.954f))continue;
     arms.Add(dir);
     int count=trial==2?9:5;
     for(int j=0;j<count;j++){
      int type=(queue.Count+trial*7)%civilTypes.Length;
      bool civil=(queue.Count+trial)%3!=1;
      var b=civil?Make(civilTypes[type],j%4,civilianNames[type]):Make((queue.Count+trial)%12,3);
      b.roam=r.id;b.sign=sign;
      float from=Max(14,StopLine(b,t.gate))+(trial==2?2:0);
      float along=t.enter-sign*(from+j*7.78f);
      V p=StreetAt(r,along,sign,out var f,out int node);
      node-=sign>0?1:0;
      var e=new Edge(r.path[node],r.path[node+1],r.id,r.width){node=node};
      float lane=r.width*.49f;b.pace=civil?12:18;
      Place(b,e,sign,lane,Ground(p+V.Cross(V.up,f)*lane,.04f),f);
      b.roadSpeed=0;b.itinerary=1237*queue.Count+trial*2003+11;ChooseTurn(b);
      queue.Add(b);(civil?commuters:rivals).Add(b);
     }
    }
   }
   Ensure(arms.Count>=4,"missing inbound town street "+id);
   var passed=new HashSet<int>();
   var moved=new HashSet<int>();
   var old=new V[queue.Count];
   int steps=0,last=0,hits=0;
   for(int k=0;k<2625;k++){
    for(int j=0;j<queue.Count;j++)old[j]=queue[j].position;
    TrafficFixtureStep(.04f);steps++;
    for(int j=0;j<queue.Count;j++){
     var b=queue[j];if(passed.Contains(b.driverId))continue;
     maxStep=Max(maxStep,Flat(b.position-old[j]).magnitude);
     if(Flat(b.position-centre).sqrMagnitude<17*17)moved.Add(b.driverId);
     if(moved.Contains(b.driverId)&&V.Dot(Flat(b.position-centre),b.trackDir)>25){
      passed.Add(b.driverId);
      maxWait=Max(maxWait,(steps-last)*.04f);last=steps;
      if(b.hp<.999f)hits++;
     }
    }
    if(id==1&&trial==0&&(k==0||k==138||k==390||k==806||k==1270||k==1632)){
     FrameAt(Ground(centre+XZ(27,-43),18),Ground(centre,1),53);
     ReviewCapture("montelago"+k);
    }
    if(id==1&&trial==0&&ReviewOption("-rrcrossfilm")&&k%2==0&&k<1050){
     float u=k/1050f;
     FrameAt(Ground(centre+XZ(29*Cos(u*2.7f),-38+u*17),18+u*6),Ground(centre,.6f),63);
     ReviewCapture((k/2).ToString("D4"),true,false);
    }
    if(k%200==0)yield return null;
    if(passed.Count==queue.Count)break;
   }
   total+=queue.Count;stuck+=queue.Count-passed.Count;damaged+=hits;
   Debug.Log($"TOWN_RUN town={id} trial={trial} crossed={passed.Count}/{queue.Count} t={steps*.04f} gap={maxWait} hits={hits} step={maxStep}");
   int left=0;
   foreach(var b in queue)if(!passed.Contains(b.driverId)&&left++<36)
    Debug.Log($"TOWN_WAIT {id} {trial} #{b.driverId} R{b.roam}({b.sign})->{b.junction.route} {Flat(b.position-centre)} v={b.roadSpeed:F1} gate={b.gate?.first?.driverId} at={b.toGate:F1}/{b.stopLine:F1} pass={b.passing} off={b.offset:F1} allowed={b.admitted} exit={!b.exitBlocked} turn={b.cornering} limit={b.speedLimit:F1} hp={b.hp:F2}");
  }
  Debug.Log($"TOWN_SUMMARY crossed={total-stuck}/{total} hits={damaged} longestGap={maxWait} maxStep={maxStep}");
  Ensure(stuck==0&&damaged==0&&maxStep<1.3f,"urban gridlock "+stuck+" damage "+damaged+" step "+maxStep);
  Debug.Log("TOWNS_PASS");
  EmptyStreet();
 }
}
#endif
