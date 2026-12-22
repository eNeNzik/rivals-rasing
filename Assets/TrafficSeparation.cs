using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;

public partial class Rivals {
 // Horizontal footprints. Use the displayed heading (including drift), not
 // the road tangent. Collision corrections leave steering and wheel poses alone.
 struct TrafficBox {
  public Vehicle car;
  public V start,at,front,side;
  public float half,width;
  public int next;
  public void Align(V f,Spec spec){
   front=f;side=V.Cross(V.up,f);
   half=spec.half+.07f;width=spec.width+.025f;
  }
  public void Orient(){
   if(front.sqrMagnitude==0)
    Align(Flat(car.body.rotation*Q.Inverse(car.correction)*V.forward).normalized,Fleet[car.type]);
  }
  public float Reach(V axis)=>half*Abs(V.Dot(front,axis))+width*Abs(V.Dot(side,axis));
 }
 TrafficBox[] trafficBoxes=new TrafficBox[384];
 readonly int[] trafficHeads=new int[1024];
 readonly List<(int a,int b)> trafficPairs=new List<(int,int)>(256);
 int boxesUsed;

 // Sweep on the four separating axes. At a crossing the first face hit
 // determines the correction, even if the cars would swap sides in one tick.
 static bool TrafficOverlap(in TrafficBox a,in TrafficBox b,bool sweep,out V normal,out float depth){
  V d=a.at-b.at,old=a.start-b.start;
  float enter=-float.MaxValue,exit=1,stop=0;
  V hit=V.zero;normal=V.zero;depth=float.MaxValue;
  if(a.car!=null&&b.car!=null&&Abs(a.car.position.y-b.car.position.y)>4&&RRGrade.Near(a.at.x,a.at.z)>=0)return false;
  for(int i=0;i<4;i++){
   V axis=i==0?a.front:i==1?a.side:i==2?b.front:b.side;
   float radius=a.Reach(axis)+b.Reach(axis);
   float end=V.Dot(d,axis),overlap=radius-Abs(end);
   if(!sweep&&overlap<=0)return false;
   if(overlap<depth){depth=overlap;normal=end<0?-axis:axis;}
   if(!sweep)continue;
   float initial=V.Dot(old,axis),delta=end-initial;
   if(Abs(delta)<.00001f){
    if(overlap<=0)return false;
    continue;
   }
   float first=(delta>0?-radius-initial:radius-initial)/delta;
   float last=(delta>0?radius-initial:-radius-initial)/delta;
   if(first>enter){
    enter=first;hit=delta>0?-axis:axis;
    stop=radius+(delta>0?end:-end);
   }
   exit=Min(exit,last);
   if(exit<=enter||exit<=0)return false;
  }
  if(sweep&&enter>=-.02f&&enter<1){normal=hit;depth=stop;}
  return depth>.0001f;
 }
 void GatherTraffic(List<Vehicle> vehicles){
  foreach(var car in vehicles){
   V at=Flat(car.position),previous=Flat(car.beforeMove);
   if((previous-at).sqrMagnitude>100)previous=at; // relocation, not driving
   V mid=(previous+at)*.5f;
   int hash=FloorToInt(mid.x/16)+31*FloorToInt(mid.z/16);
   // Each centre travels at most 5 m from its midpoint. With half-diagonal
   // below 3 m only neighbouring 16 m cells can contain a collision.
   for(int z=-31;z<=31;z+=31)for(int x=-1;x<=1;x++){
    for(int k=trafficHeads[(hash+x+z)&1023]-1;k>=0;k=trafficBoxes[k].next){
     ref TrafficBox other=ref trafficBoxes[k];
     V d=previous-other.start,step=at-other.at-d;
     float move=step.sqrMagnitude;
     if(move>.00001f)d+=step*Clamp01(-V.Dot(d,step)/move);
     if(d.sqrMagnitude<81)trafficPairs.Add((boxesUsed,k));
    }
   }
   int bucket=hash&1023;
   trafficBoxes[boxesUsed]=new TrafficBox{car=car,start=previous,at=at,next=trafficHeads[bucket]-1};
   trafficHeads[bucket]=++boxesUsed;
  }
 }
 bool CanShift(TrafficBox box,V shift,in TrafficBox driver){
  if(shift.sqrMagnitude<.0000001f)return true;
  bool towardPlayer=V.Dot(driver.at-box.at,shift)>0;
  box.start=box.at;box.at+=shift;
  if(towardPlayer&&(driver.at-box.at).sqrMagnitude<36&&
     TrafficOverlap(box,driver,false,out _,out _))return false;
  return !ClipWorld(box,out _,out _);
 }
 static void TrafficLoss(Vehicle b,V front,V adjust,V traveled,float dt){
  if(b.hp<=0){
   V n=adjust.normalized;
   b.drift-=n*Min(0,V.Dot(b.drift,n));
  }else{
   V along=b.trackDir.sqrMagnitude>.5f?b.trackDir:front;
   float lost=Max(0,-V.Dot(adjust,along));
   // Correct the path cursor as well as the model. Otherwise the next AI
   // frame would make up the lost distance by driving through the leader.
   if(b.roam>=0)b.blockedStep=Min(5,b.blockedStep+lost);
   else if(b.inEvent&&!b.done)b.travel=Max(0,b.travel-lost);
   b.offset+=V.Dot(adjust,V.Cross(V.up,along));
   if(lost>.001f&&b.roadSpeed>0)
    b.roadSpeed=Min(b.roadSpeed,Max(0,V.Dot(traveled,along))/Max(dt,.001f));
  }
 }
 void ApplySeparation(in TrafficBox box,float dt){
  Vehicle b=box.car;
  V adjust=box.at-Flat(b.position);
  if(adjust.sqrMagnitude<.0000001f)return;
  TrafficLoss(b,box.front,adjust,box.at-box.start,dt);
  V p=box.at;p.y=box.car.position.y;p.y=SurfaceHeight(p)+.02f;
  b.position=b.body.position=p;
 }
 void SeparateTraffic(float dt){
  int count=rivals.Count+commuters.Count+salvage.Count;
  if(count>trafficBoxes.Length)System.Array.Resize(ref trafficBoxes,count+128);
  int keep=count>1?count:0;
  if(boxesUsed>keep)System.Array.Clear(trafficBoxes,keep,boxesUsed-keep);
  boxesUsed=0;
  if(count<2)return;
  System.Array.Clear(trafficHeads,0,trafficHeads.Length);trafficPairs.Clear();
  GatherTraffic(rivals);GatherTraffic(commuters);GatherTraffic(salvage);
  if(trafficPairs.Count==0)return;
  var driver=new TrafficBox{at=Flat(loc)};
  driver.Align(Q.Euler(0,angle,0)*V.forward,CarSpec);
  for(int pass=0;pass<6;pass++){
   bool moved=false;
   foreach(var pair in trafficPairs){
    ref TrafficBox a=ref trafficBoxes[pair.a];
    ref TrafficBox b=ref trafficBoxes[pair.b];
    a.Orient();b.Orient();
    if(!TrafficOverlap(a,b,pass==0,out V n,out float depth))continue;
    if(pass==0)ResolveTrafficImpact(a,b,n,dt);
    // A car approaching a queue loses its own forward step. Do not
    // accelerate the whole queue, especially stopped cars and wrecks.
    float da=Max(0,V.Dot(a.start-a.car.position,n)),db=Max(0,V.Dot(b.car.position-b.start,n));
    float share=da+db>.0001f?da/(da+db):.5f;
    V shift=n*(depth+.006f);
    if(!CanShift(a,shift*share,driver)){
     if(!CanShift(b,-shift,driver))continue;
     share=0;
    }else if(!CanShift(b,-shift*(1-share),driver)){
     if(!CanShift(a,shift,driver))continue;
     share=1;
    }
    a.at+=shift*share;b.at-=shift*(1-share);moved=true;
   }
   if(!moved)break;
  }
  for(int i=0;i<boxesUsed;i++)ApplySeparation(trafficBoxes[i],dt);
 }

#if RR_BOT || RR_VERIFY
 void CheckSeparation(){
  var savedRivals=rivals.ToArray();var savedTraffic=commuters.ToArray();var savedWrecks=salvage.ToArray();
  V savedLoc=loc,savedVel=vel;
  var fixtures=new List<Vehicle>();
  int cases=0;
  void Clear(){
   rivals.Clear();commuters.Clear();salvage.Clear();
  }
  Vehicle TestCar(List<Vehicle> group,V dir,float x,float z,float oldX,float oldZ){
   var b=new Vehicle{cool=1,body=new GameObject("Traffic fixture").transform,correction=Q.identity,
    type=0,trackDir=dir,driverId=fixtures.Count+1,beforeMove=XZ(512+oldX,oldZ),roadSpeed=50,
    roam=group==rivals?-1:1,inEvent=group==rivals,civil=group==commuters,hp=group==salvage?0:1,travel=100};
   b.Show(Ground(XZ(512+x,z),.035f),Q.LookRotation(dir),0,0,0);
   fixtures.Add(b);group.Add(b);return b;
  }
  void Resolve(){
   SeparateTraffic(.05f);cases++;
   for(int a=0;a<boxesUsed;a++)for(int b=0;b<a;b++){
    ref var first=ref trafficBoxes[a];ref var second=ref trafficBoxes[b];
    first.Orient();second.Orient();
    Ensure(!TrafficOverlap(first,second,false,out _,out _),"overlapping NPCs case "+cases);
    Ensure(first.car.body.position==first.car.position&&second.car.body.position==second.car.position,"NPC transforms");
   }
  }
  try {
   Clear();loc=XZ(430,0);
   Vehicle lead=TestCar(commuters,V.right,2.7f,0,2.7f,0);
   Vehicle rear=TestCar(commuters,V.right,-2,0,-3,0);
   V stopped=lead.position;Resolve();
   Ensure(lead.position==stopped&&rear.blockedStep>.48f&&rear.roadSpeed<11,"queue braking");
   Clear();
   var racer=TestCar(rivals,V.right,-2,0,-3,0);
   TestCar(salvage,V.right,2.7f,0,2.7f,0);Resolve();
   Ensure(racer.travel<99.52f,"no phantom race progress");
   Clear();
   var left=TestCar(rivals,V.right,0,1,0,1.35f);
   var right=TestCar(rivals,V.right,0,-.75f,0,-1.1f);
   left.opponent=right;Resolve();
   Ensure(left.opponent==right&&left.hp==1&&right.hp==1&&left.position.z-right.position.z<2.16f,"side duel preserved");
   Clear();
   var east=TestCar(rivals,V.right,2,0,-4,0);
   var north=TestCar(commuters,V.forward,0,1,0,-4);Resolve();
   Ensure(east.position.x>513&&north.position.z< -3.6f,"junction yields to first car");
   Clear();
   var a=TestCar(commuters,V.right,3.2f,0,-3.2f,0);
   var b=TestCar(commuters,V.left,-3.2f,0,3.2f,0);Resolve();
   Ensure(a.position.x<b.position.x&&a.blockedStep<=5&&b.blockedStep<=5,"swept head-on");
   Clear();
   for(int i=-1;i<=1;i++)TestCar(commuters,V.right,4.96f*i,0,4.96f*i,0);
   Resolve();
   Ensure(vel==savedVel&&loc==XZ(430,0),"NPC separation moved player");
  }finally{
   Clear();rivals.AddRange(savedRivals);commuters.AddRange(savedTraffic);salvage.AddRange(savedWrecks);
   foreach(var b in fixtures)Destroy(b.body.gameObject);
   loc=savedLoc;vel=savedVel;
  }
  Debug.Log("SEPARATION_PASS cases="+cases);
  Record("separation_pass","queue, race progress, wreck, duel, crossing, sweep");
 }
#endif
}
