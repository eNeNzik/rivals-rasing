using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
public partial class Rivals {
 // Several street endpoints can share one conflict area. Each vehicle
 // registers once, including through traffic which never calls BeginBend.
 class Junction {
  public V center;
  public Vehicle first;
  public float score;
  public int phase;
 }
 readonly List<Junction> junctions=new List<Junction>();
 void IndexJunctions(){
  junctions.Clear();
  foreach(var road in routes)for(int i=0;i<road.choices.Count;i++){
   var t=road.choices[i];var p=StreetAt(road,t.enter,1,out _,out _);
   // The nearest arm may be only eight metres beyond another junction.
   // If a car would begin its second turn before leaving its first one,
   // these approaches must arbitrate the same area in both simulations.
   t.gate=null;
   foreach(var gate in junctions)if((gate.center-p).sqrMagnitude<18*18){t.gate=gate;break;}
   if(t.gate==null){t.gate=new Junction{center=p};junctions.Add(t.gate);}
   road.choices[i]=t;
  }
 }
 static Junction NearestGate(Route road,float s,int sign,float behind,out float distance){
  var list=road.choices;int lo=0,hi=list.Count;
  while(lo<hi){
   int m=(lo+hi)/2;
   if(sign>0?list[m].enter<s-behind:list[m].enter<=s+behind)lo=m+1;else hi=m;
  }
  int ix=sign>0?lo:lo-1;
  distance=999;
  if(ix<0||ix>=list.Count)return null;
  var t=list[ix];distance=sign*(t.enter-s);
  return distance<65?t.gate:null;
 }
 // On a shallow fork the normal 14 m stop line can put a waiting
 // nose directly across the outgoing street. Find the end of the shared
 // pavement by sampling the actual incoming and outbound lane centres.
 float StopLine(Vehicle b,Junction gate){
  float stop=14;
  var road=routes[b.roam];
  foreach(var t in road.choices){
   if(t.gate!=gate)continue;
   StreetAt(road,t.enter,b.sign,out V inbound,out _);
   var next=routes[t.route];
   for(int sign=-1;sign<=1;sign+=2){
    StreetAt(next,t.exit,sign,out V outbound,out _);
    if(V.Dot(inbound,outbound)>-.52f)continue;
    float extent=sign>0?Extent(next)-t.exit:t.exit;
    if(extent<10)continue;
    for(float d=stop-5;d<=38;d+=2){
     V incoming=StreetAt(road,t.enter-b.sign*d,b.sign,out V f,out _);
     incoming+=V.Cross(V.up,f)*road.width*.49f;
     float u=Clamp(V.Dot(incoming-gate.center,outbound),0,extent);
     V outgoing=StreetAt(next,t.exit+sign*u,sign,out V dir,out _);
     outgoing+=V.Cross(V.up,dir)*next.width*.49f;
     if((outgoing-incoming).sqrMagnitude<4.5f*4.5f)stop=Max(stop,d+6);
    }
   }
  }
  return stop;
 }
 static void ResetGate(Vehicle b,Junction gate){
  b.gate=gate;b.waiting=b.scanExit=b.gateWait=b.heldFor=b.arcShift=0;b.bypass=b.exitBlocked=b.admitted=false;
 }
 void AssignPriority(){
  foreach(var g in junctions){g.first=null;g.score=float.MaxValue;}
  for(int i=1;i<seenCount;i++){
   var b=seen[i].who;if(b.hp<=0||b.roam<0||b.pace<=0)continue;
   if(!b.cornering){
    var next=NearestGate(routes[b.roam],b.roadS,b.sign,8,out b.toGate);
    if(next!=b.gate){
     ResetGate(b,next);b.stopLine=next!=null?StopLine(b,next):14;
    }
   }
   var g=b.gate;if(g==null)continue;
   // An arriving vehicle needs space *after* the crossing. Do not award
   // the slot to a car behind another car on the same approach.
   // At the apex the next approach may start rolling from its stop line.
   // The departing car still occupies its measured footprint during the handoff.
   // Do not release to a crossing turn while a slow car is still
   // clearing the centre, especially at the end of a tight detour.
   if(b.cornering?b.turnU>(b.bypass?1:b.stopLine>14?.91f:.55f):
      b.toGate< -1-Min(5,Max(0,7-b.roadSpeed)))continue;
   bool inside=b.cornering||b.toGate<b.stopLine-2;
   if(!inside&&RedLight(b)){b.admitted=false;continue;}
   if(!inside&&(b.exitBlocked||b.gateWait>0||b.toGate>b.stopLine+24))continue;
   if(!inside){
    bool behind=false;
    for(int j=1;j<seenCount;j++){
     var lead=seen[j].who;
     if(lead==b||lead.hp<=0||lead.roam!=b.roam||lead.sign!=b.sign||lead.pace<=0||lead.cornering)continue;
     float along=(lead.roadS-b.roadS)*b.sign;
     if(along>0&&along<b.toGate-9&&Abs(lead.offset-b.offset)<2.6f){behind=true;break;}
    }
    if(behind){b.admitted=false;continue;}
   }
   float score=inside?-500: b.admitted?-400:b.toGate-b.stopLine-Min(340,b.waiting*3);
   if(score>g.score||score==g.score&&g.first!=null&&g.first.driverId<b.driverId)continue;
   g.first=b;g.score=score;
  }
 }
 bool TurnsHere(Vehicle b)=>b.gate!=null&&b.junction.gate==b.gate&&b.turnDistance<=b.toGate+1;
 // Use vehicle footprints, not distances to their centres. Tests include
 // perpendicular wrecks, a queue just beyond the exit and the player.
 readonly List<int> localStops=new List<int>(32);
 void GatherStops(Vehicle b){
  localStops.Clear();
  V center=b.gate!=null?b.gate.center:Flat(b.position);
  for(int i=0;i<seenCount;i++){
   ref Seen o=ref seen[i];
   if(o.who!=b&&(o.who.hp<=0||o.v.sqrMagnitude<=4)&&(o.p-center).sqrMagnitude<48*48)localStops.Add(i);
  }
 }
 bool Occupied(Vehicle b,V p,V f,float extra=0){
  var box=new TrafficBox{at=p};box.Align(f,Fleet[b.type]);
  box.half+=.38f+extra;box.width+=.18f+extra;
  if(WorldContact(box,true,out _))return true;
  foreach(int k in localStops){
   ref Seen other=ref seen[k];
   if((other.p-p).sqrMagnitude>49)continue;
   var obstacle=new TrafficBox{at=other.p,front=other.heading,side=V.Cross(V.up,other.heading),half=other.half,width=other.width};
   if(TrafficOverlap(box,obstacle,false,out _,out _))return true;
  }
  return false;
 }
 bool ArcOpen(Vehicle b,Bend path,float from,float reserve=0){
  int n=Max(3,CeilToInt((1-from)*(path.bow.sqrMagnitude>0?64:20)));
  for(int k=1;k<=n;k++){
   float u=Lerp(from,1,k/(float)n);
   V p=path.Point(u),dir=path.Tangent(u).normalized;
   if(path.bow.sqrMagnitude>0&&(Clearance(p)>-.92f||path.Curvature(u)>.36f))return false;
   if(Occupied(b,p,dir,reserve))return false;
  }
  return true;
 }
 static readonly float[] detours={0,-2.2f,2.2f,-3.3f,3.3f,-4.4f,4.4f,-5.4f,5.4f};
 bool FindArc(Vehicle b,Bend path,out float shift){
  foreach(float v in detours){
   path.Bow(v);
   if(ArcOpen(b,path,0)){shift=v;return true;}
  }
  shift=0;return false;
 }
 bool ClearExit(Vehicle b,TurnOption t,bool turn,out float shift){
  shift=0;
  Route road=routes[t.route];
  float start=t.exit;
  if(turn){
   V here=StreetAt(routes[b.roam],b.turnEntry,b.sign,out V forward,out _);
   Bend path=PlanBend(b,t,here+V.Cross(V.up,forward)*b.offset,forward,out start);
   if(!FindArc(b,path,out shift))return false;
  }
  for(float d=turn?2:-8;d<= (turn?9:20);d+=2){
   V center=StreetAt(road,start+d*t.sign,t.sign,out V dir,out _);
   V p=center+V.Cross(V.up,dir)*(turn?road.width*.49f:b.offset);
   if(Occupied(b,p,dir))return false;
  }
  return true;
 }
 // A jammed exit can be traded for a different street while there is
 // still space to brake. Race paths never get redirected.
 bool SelectExit(Vehicle b){
  var road=routes[b.roam];float enter=b.roadS+b.sign*b.toGate;
  b.bypass=false;
  if(ApproachBlocked(b,out float obstacle)&&ApproachBypass(b,obstacle)){
   b.bypass=true;return true;
  }
  var straight=new TurnOption{route=b.roam,sign=b.sign,enter=enter,exit=enter};
  bool turning=TurnsHere(b);
  if(ClearExit(b,turning?b.junction:straight,turning,out float shift)){
   b.arcShift=shift;return true;
  }
  if(b.waiting<.55f||b.toGate<=12.1f)return false;
  float remain=b.sign>0?Extent(road)-enter:enter;
  if(turning&&remain>40&&ClearExit(b,straight,false,out _)){
   ChooseTurn(b,b.toGate+12);b.arcShift=0;return true;
  }
  float original=b.turnEntry;
  foreach(var choice in road.choices){
   if(choice.gate!=b.gate)continue;
   for(int sign=-1;sign<=1;sign+=2){
    if(turning&&choice.route==b.junction.route&&sign==b.junction.sign)continue;
    var next=routes[choice.route];
    if((sign>0?Extent(next)-choice.exit:choice.exit)<23)continue;
    StreetAt(next,choice.exit,sign,out V dir,out _);
    if(V.Dot(dir,b.trackDir)<-.58f)continue;
    var t=choice;t.sign=sign;
    b.turnEntry=choice.enter-b.sign*Min(11.5f,road.width+4.7f);
    float distance=(b.turnEntry-b.roadS)*b.sign;
    if(distance<1||!ClearExit(b,t,true,out shift))continue;
    b.junction=t;b.turnDistance=distance;b.arcShift=shift;return true;
   }
  }
  b.turnEntry=original;return false;
 }
 // Two opposing heads may leave together when both swept paths keep
 // to their own half of a straight, orthogonal junction. Left turns,
 // passing, dodging a wreck and shared fork mouths retain the whole box.
 bool NearSide(Vehicle b,out V entry){
  entry=b.trackDir;
  if(b.stopLine>14.05f||b.bypass||b.passing||b.rejoining||b.escapeTime>0||
     b.toGate>20||Abs(b.arcShift)>.05f||Abs(b.offset-b.lane)>.4f||b.lane<2.83f)return false;
  if(b.cornering){
   if(b.bend.bow.sqrMagnitude>.001f)return false;
   entry=b.bend.Tangent(0).normalized;
  }
  if(!TurnsHere(b)&&!b.cornering)return true;
  var road=routes[b.junction.route];
  StreetAt(road,b.junction.exit,b.junction.sign,out V exit,out _);
  return road.width>=5.85f&&(V.Dot(entry,exit)>.998f||V.Dot(V.Cross(V.up,entry),exit)>.998f);
 }
 bool OncomingSlot(Vehicle b,Vehicle first){
  return first!=null&&first!=b&&NearSide(b,out var f)&&NearSide(first,out var g)&&V.Dot(f,g)<-.998f;
 }
 float GateSpeed(Vehicle b,float dt){
  var g=b.gate;
  if(g==null||b.roam<0||b.cornering||b.toGate<b.stopLine-2)return 999;
  b.gateWait=Max(0,b.gateWait-dt);
  if(b.toGate<b.stopLine+10&&b.roadSpeed<3)b.waiting+=dt;
  b.scanExit-=dt;
  if(b.toGate<b.stopLine+21&&b.scanExit<=0){
   b.scanExit=b.stoppedFor>.12f?.11f:b.exitBlocked?.31f:.17f;
   GatherStops(b);b.exitBlocked=!SelectExit(b);
  }
  bool ready=g.first==b&&!b.exitBlocked;
  if(!ready&&!b.exitBlocked&&b.gateWait<=0&&g.first!=null&&!b.bypass&&!g.first.bypass&&!TurnsHere(b)&&!TurnsHere(g.first)&&!g.first.cornering&&
     g.first.roam==b.roam&&Abs(V.Dot(b.trackDir,g.first.trackDir))>.94f)ready=true;
  if(!ready&&!b.exitBlocked&&b.gateWait<=0&&OncomingSlot(b,g.first))ready=true;
  if(ready&&RedLight(b))ready=false;
  b.heldFor=ready&&b.roadSpeed<.25f?b.heldFor+dt:0;
  if(b.heldFor>1.15f){
   b.gateWait=.7f;b.waiting=0;ready=false;
  }
  b.admitted=ready;
  if(ready&&b.bypass){
   GatherStops(b);
   bool shifted=Flat(b.position-b.bypassPath.a).sqrMagnitude>.003f;
   if(shifted?(!ApproachBlocked(b,out float obstacle)||!ApproachBypass(b,obstacle)):!ArcOpen(b,b.bypassPath,0)){
    b.bypass=b.admitted=false;b.scanExit=0;
    return Min(b.roadSpeed,Max(0,b.toGate-b.stopLine));
   }
   TakeBypass(b);return Max(4,b.roadSpeed);
  }
  if(ready)return 999;
  float free=Max(0,b.toGate-b.stopLine);
  return free<.09f?0:Min(free*2,Sqrt(14*free));
 }
 // A new obstacle may appear after committing to the bend. Build the
 // remaining curve from the exact current position and tangent or wait.
 float ArcSpeed(Vehicle b,float dt){
  b.arcCheck-=dt;
  if(b.arcCheck<=0){
   GatherStops(b);b.arcCheck=.14f;
   b.exitBlocked=!ArcOpen(b,b.bend,b.turnU);
   if(!b.bypass&&b.exitBlocked&&b.turnU<.6f){
    var rest=b.bend;rest.a=b.bend.Point(b.turnU);
    rest.b=rest.a+b.bend.Tangent(b.turnU)*((1-b.turnU)/3);
    rest.c=V.Lerp(rest.c,rest.d,b.turnU);
    if(FindArc(b,rest,out float shift)){
     rest.Bow(shift);b.bend=rest;b.turnU=0;b.exitBlocked=false;
    }
   }
  }
  if(!b.exitBlocked)return 999;
  GatherStops(b);
  for(int i=1;i<=12;i++){
   float u=Lerp(b.turnU,1,i/12f);V p=b.bend.Point(u);
   if(Occupied(b,p,b.bend.Tangent(u).normalized))
    return Max(0,(p-Flat(b.position)).magnitude-2);
  }
  return 0;
 }
}
