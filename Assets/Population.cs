using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals{
 int civilLimit=50,freeLimit=20,ambientIndex,modelIndex;
 const float ExitDistance=420;
 float ambientTimer;
 readonly List<Edge> lots=new List<Edge>(1600);
 V lotsCenter;
 float lotsRadius;
 float PopulationRange=>Lerp(1320,2180,InverseLerp(85,300,CivilTarget+FreeTarget));
 readonly System.Random scatter=new System.Random(7291);
 int FreeTarget=>bots?freeLimit:0;
 int CivilTarget=>traffic?civilLimit:0;
 void RemoveAt(List<Vehicle> group,int i){
  var b=group[i];
  if(b.bent)Destroy(b.bent);
  b.body.gameObject.SetActive(false);
  Destroy(b.body.gameObject);group.RemoveAt(i);
 }
 void ApplyDensity(){
  if(online)return;
  while(commuters.Count>CivilTarget)RemoveAt(commuters,commuters.Count-1);
  if(!racing)ChooseDepartures();
 }
 void ChooseDepartures(){
  int keep=FreeTarget;
  foreach(var b in rivals){
   if(b.hp<=0)continue;
   b.leaving=keep--<=0;
   if(b.leaving)b.attack=0;
  }
 }
 // Recycle only off camera. A car in view always advances on every frame,
 // including during free-camera tracking or after the end of a race.
 bool InTrafficView(V p){
#if RR_BOT
  return false;
#else
  if(!cam||!driving)return false;
  V screen=cam.WorldToViewportPoint(p+V.up*.7f);
  return screen.z>0&&screen.z<cam.farClipPlane&&screen.x>-.08f&&screen.x<1.08f&&screen.y>-.12f&&screen.y<1.12f;
#endif
 }
 int FullTrafficRange=>quality==0?600:quality==1?1100:int.MaxValue;
 float TrafficDelta(Vehicle b,float sqrDistance,float dt){
  // Never coalesce frames for a vehicle in view, in a race or approaching
  // a turn or another vehicle. On High even the offscreen cars tick live.
  bool full=quality==2||sqrDistance<=(float)FullTrafficRange*FullTrafficRange||
   b.inEvent||b.hp<=0||b.closeTraffic||b.cornering||b.turnDistance<60||InTrafficView(b.position);
  if(full){
   // Do not play several hidden frames at once when the camera turns.
   b.skipped=0;return dt;
  }
  b.skipped+=dt;
  if(b.skipped<(quality==0?.075f:.04f))return 0;
  float step=b.skipped;b.skipped=0;return step;
 }
 void UpdateRivals(float dt,V f,V r,float progress){
  SnapshotTraffic(f);
  int live=0;
  for(int i=rivals.Count-1;i>=0;i--){
   var b=rivals[i];float d=Flat(b.body.position-loc).sqrMagnitude;
   if(!racing&&b.hp>0){
    if(!b.leaving)live++;
    if(b.leaving&&(!b.inEvent||b.done)&&d>ExitDistance*ExitDistance&&(d>850*850||V.Dot(b.body.position-cam.transform.position,cam.transform.forward)<0)){
     RemoveAt(rivals,i);continue;
    }
    if(!b.leaving&&(!b.inEvent||b.done)&&d>Max(1600,lotsRadius)*Max(1600,lotsRadius)&&!InTrafficView(b.position)&&Flat(b.origin-loc).sqrMagnitude>370*370&&TrySpot(out Edge e,out int sign,out float offset,out V p,out V dir)){
     Place(b,e,sign,offset,p,dir);d=Flat(p-loc).sqrMagnitude;
    }
   }
   float step=TrafficDelta(b,d,dt);
   if(step<=0)continue;
   Opponent(b,step,f,r,progress);
   if(d<22*22)NearPass(b,dt,f);else b.passSide=0;
  }
  if(!racing&&live<FreeTarget){
   ambientTimer-=dt;
   if(ambientTimer<=0){
    ambientTimer=.058f;
    for(int j=0;j<Min(2,FreeTarget-live);j++)SpawnFree();
   }
  }
 }
 // Candidate lots are spaced along the actual road curves, including remote districts.
 void FindLots(){
  // With hundreds of drivers, feed more roads instead of repeatedly
  // refilling the same approaches. Keep the initial nearby group.
  float radius=PopulationRange;
  if(lots.Count>0&&Abs(lotsRadius-radius)<1&&Flat(loc-lotsCenter).sqrMagnitude<250*250)return;
  lotsRadius=radius;
  lotsCenter=loc;lots.Clear();
  foreach(var route in routes){
   int n=route.path.Length;
   for(int k=2;k<n-3;k+=4){
    V p=route.path[k];if(Flat(p-loc).sqrMagnitude>radius*radius)continue;
    Edge edge=new Edge(p,route.path[k+1],route.id,route.width){node=k};
    if(edge.len>.5f)lots.Add(edge);
   }
  }
  // Even on an isolated road there must be space for the largest selected population.
  if(lots.Count<425){
   foreach(var route in routes){
    for(int k=3;k<route.path.Length-3;k+=5){
     V p=route.path[k];float d=Flat(p-loc).sqrMagnitude;
     if(d<=radius*radius||d>3800*3800)continue;
     Edge e=new Edge(p,route.path[k+1],route.id,route.width){node=k};
     if(e.len>.5f)lots.Add(e);
    }
   }
  }
 }
 bool TrySpot(out Edge e,out int sign,out float offset,out V p,out V dir){
  FindLots();e=default;dir=p=V.zero;offset=0;sign=1;
  for(int t=0;t<22&&lots.Count>0;t++){
   e=lots[scatter.Next(lots.Count)];if(routes[e.id].sharedApproach)continue;
   float distance=Flat(e.a-loc).sqrMagnitude;
   int total=commuters.Count+rivals.Count;
   if(distance<62*62||t<6&&distance>360*360&&total<18)continue;
   // Keep the junction box and the space needed for a first stop clear.
   if(NearestGate(routes[e.id],routes[e.id].metres[e.node],1,30,out float entry)!=null&&entry<30)continue;
   sign=scatter.Next(2)==0?-1:1;dir=e.dir*sign;
   offset=e.width*(e.width>7?.54f:.49f);
   p=Ground(e.a+V.Cross(V.up,dir)*offset,.04f);
   if((testing||!InTrafficView(p))&&FreeSpace(p,dir)){
    if(total>=18&&t<16&&BackedUp(p,dir))continue;
    return true;
   }
  }
  return false;
 }
 bool BackedUp(V p,V dir){
  int stopped=0;
  for(int i=1;i<seenCount;i++){
   ref Seen o=ref seen[i];if(o.who.stoppedFor<2||V.Dot(dir,o.heading)<.4f)continue;
   V d=o.p-Flat(p);
   if(d.sqrMagnitude<180*180&&V.Dot(d,dir)>0&&++stopped>=2)return true;
  }
  return false;
 }
 bool FreeSpace(V p,V dir){
  foreach(var b in commuters)if(Flat(b.position-p).sqrMagnitude<13*13)return false;
  foreach(var b in rivals)if(Flat(b.position-p).sqrMagnitude<13*13)return false;
  foreach(var b in salvage)if(Flat(b.position-p).sqrMagnitude<13*13)return false;
  return !BlockedLane(p,dir,2.65f,1.1f,true);
 }
 void Place(Vehicle b,Edge e,int sign,float offset,V p,V dir){
  b.origin=loc;b.inEvent=b.done=b.leaving=false;b.roam=e.id;b.node=e.node+sign;b.sign=sign;b.roadPoint=e.a;b.offset=b.lane=offset;
  b.laneAngle=b.wheelSteer=b.skipped=b.passSide=b.attack=b.push=0;
  b.trackDir=dir;b.beforeMove=p;b.laneGoal=offset;b.roadSpeed=-1;
  b.notice=b.escapeTime=b.mergeTime=b.planTimer=0;b.threatId=b.passId=0;b.passing=b.closeTraffic=false;
  b.Show(p,Incline(p,dir),0,0);
  InitJourney(b,e,sign,p);
 }
 void SpawnFree(){
  if(!TrySpot(out Edge e,out int sign,out float offset,out V p,out V dir))return;
  var b=Make((ambientIndex*5+selected)%Fleet.Length,(ambientIndex*5+2)%paints.Length);
  b.pace=15+(ambientIndex*7)%13;b.think=.4f+ambientIndex%8*.28f;ambientIndex++;
  Place(b,e,sign,offset,p,dir);rivals.Add(b);
 }
 void Civilian(float dt,Vehicle b,V f,V r){
  V delta=Flat(loc-b.position);float d=delta.sqrMagnitude;
  dt=TrafficDelta(b,d,dt);
  if(dt<=0)return;
  b.moveSeconds=dt;
  float skid=InverseLerp(.12f,.72f,b.stagger);
  b.cool=Max(0,b.cool-dt);b.stagger=Max(0,b.stagger-dt);
  float v=b.pace*(b.stagger>0?.44f:1);
  float width=routes[b.roam].width;
  float target=Min(b.lane,width*.58f);
  PlanTraffic(b,dt,width,ref target,ref v,false);
  float travel=SteerLane(b,target+b.push,v,dt);
  b.push=MoveTowards(b.push,0,dt*2.4f);
  V point=Cruise(b,travel,out Q rot);
  point=v<=.001f?b.position:V.MoveTowards(b.position,point,dt*(v+1.5f));
  Q smooth=SteeringPose(b,point,rot,dt);
  point=YieldToDriver(b,point,ref smooth,f,dt);
  point=WorldMove(b,point,smooth,dt);
  V velocity=Flat(point-b.position)/Max(.0001f,dt);
  if(skid>0)CivilSkid(b,point,smooth,skid,InverseLerp(.12f,.72f,b.stagger));
  b.Show(point,smooth,velocity.magnitude*(1-skid),b.wheelSteer,dt);
  delta=Flat(loc-point);
  if(delta.sqrMagnitude<40)ContactBot(b,delta,f,r,Flat(smooth*V.forward).normalized,velocity);
 }
 // Scale relative to the imported bounds, never the last preset. This
 // changes both the distance of the shell swap and the final culling range.
 void SetTrafficDetail(Vehicle b){
  if(b.detail)b.detail.size=b.detailSize*(quality==0?.72f:quality==1?1.05f:1.7f);
 }
 void ApplyTrafficDetail(){
  foreach(var b in commuters)SetTrafficDetail(b);
  foreach(var b in rivals)SetTrafficDetail(b);
  foreach(var b in salvage)SetTrafficDetail(b);
 }
 void PopulationLOD(Vehicle b,int color){
#if !RR_BOT
  var lod=b.body.gameObject.AddComponent<LODGroup>();
  var detailed=b.body.GetComponentsInChildren<Renderer>();
  var fade=new LOD(.009f,detailed);
  if(b.civil)lod.SetLODs(new[]{fade});
  else{
   // Keep full wheel, cabin and damage geometry in close views.
   var small=Instantiate(Resources.Load<GameObject>(b.type==0||b.type==5?"Saloon":"Coupe"),b.body,false);
   small.name="Distant";small.transform.localScale=new V(1,1,Fleet[b.type].half/2.2f);
   var simple=small.GetComponentsInChildren<Renderer>();
   foreach(var mr in simple){
    mr.gameObject.layer=10;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    var list=mr.sharedMaterials;
    for(int k=0;k<list.Length;k++){
     string name=list[k]?list[k].name.Split(' ')[0]:"";
     list[k]=Mat(name=="Body"?paints[color]+"/car":name=="Lamp"?"E7F5FF/light":name=="Tail"?"E22217/light":name=="Rim"?"989FA8":"151922");
    }
    mr.sharedMaterials=list;
   }
   lod.SetLODs(new[]{new LOD(.06f,detailed),new LOD(.007f,simple)});
  }
  lod.RecalculateBounds();b.detail=lod;b.detailSize=lod.size;SetTrafficDetail(b);
#endif
 }
}
