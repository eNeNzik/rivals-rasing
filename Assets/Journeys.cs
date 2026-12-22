using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 // Distances in the horizontal road plane, shared by both directions.
 struct TurnOption {
  public float enter,exit;
  public Junction gate;
  public int route,sign;
 }
 static float Cross2(V a,V b)=>a.x*b.z-a.z*b.x;
 void IndexCrossings(){
  // Exact segment intersections also include T junctions in mid-segment.
  for(int i=0;i<edges.Count;i++){
   var a=edges[i];
   if(!ways.TryGetValue(Cell(Tile(a.a.x),Tile(a.a.z)),out var nearby))continue;
   foreach(int k in nearby){
    if(k<=i)continue;var b=edges[k];if(a.id==b.id||RRGrade.Split(a.id,b.id))continue;
    float det=Cross2(a.dir,b.dir);
    V d=b.a-a.a;
    float x,y;
    if(Abs(det)<.001f){
     x=V.Dot(d,a.dir)>0?a.len:0;
     y=Clamp(V.Dot(a.a+a.dir*x-b.a,b.dir),0,b.len);
     if((a.a+a.dir*x-b.a-b.dir*y).sqrMagnitude>.0004f)continue;
    }else{
     x=Cross2(d,b.dir)/det;y=Cross2(d,a.dir)/det;
     if(x<-.035f||x>a.len+.035f||y<-.035f||y>b.len+.035f)continue;
    }
    float u=routes[a.id].metres[a.node]+Clamp(x,0,a.len);
    float v=routes[b.id].metres[b.node]+Clamp(y,0,b.len);
    ConnectTurn(a.id,u,b.id,v);ConnectTurn(b.id,v,a.id,u);
   }
  }
  foreach(var r in routes)r.choices.Sort((a,b)=>a.enter.CompareTo(b.enter));
  IndexJunctions();
 }
 void ConnectTurn(int from,float u,int to,float v){
  if(routes[to].sharedApproach)return;
  var list=routes[from].choices;
  foreach(var t in list)if(t.route==to&&Abs(u-t.enter)<1.2f)return;
  list.Add(new TurnOption{route=to,enter=u,exit=v});
 }
 static float Extent(Route r)=>r.metres[r.metres.Length-1];
 static V LaneTangent(V[] path,int a,int b,float t,bool loop){
  V before=Flat(path[b]-path[a>0?a-1:loop?path.Length-2:0]).normalized;
  V after=Flat(path[b+1<path.Length?b+1:loop?1:b]-path[a]).normalized;
  return V.Lerp(before,after,t).normalized;
 }
 static V StreetAt(Route route,float s,int sign,out V dir,out int node){
  var path=route.path;var dist=route.metres;
  int a=0,b=path.Length-1;
  while(b-a>1){int m=(a+b)/2;if(dist[m]<=s)a=m;else b=m;}
  float t=InverseLerp(dist[a],dist[b],s);node=sign==1?b:a;
  dir=LaneTangent(path,a,b,t,route.id==0)*sign;
  return Flat(V.Lerp(path[a],path[b],t));
 }
 void InitJourney(Vehicle b,Edge edge,int sign,V p){
  ResetGate(b,null);b.stoppedFor=0;b.rejoining=false;
  b.roam=edge.id;b.sign=sign;b.roadPoint=edge.Nearest(Flat(p));
  b.roadS=routes[b.roam].metres[edge.node]+V.Dot(b.roadPoint-edge.a,edge.dir);
  b.node=edge.node+(sign>0?1:0);b.turnU=b.blockedStep=0;b.cornering=false;
  b.trackDir=edge.dir*sign;b.itinerary=unchecked(b.driverId*7919+edge.node*173+edge.id);b.turnCount=0;
  ChooseTurn(b);
 }
 void StartCruise(Vehicle b,V point,V heading){
  b.completingRun=false;
  V f=Flat(heading).normalized;float best=-100;point=Flat(point);
  Edge edge=default;int sign=1;
  if(ways.TryGetValue(Cell(Tile(point.x),Tile(point.z)),out var choices))foreach(int choice in choices){
   var e=edges[choice];if(routes[e.id].sharedApproach)continue;
   float d=(point-e.Nearest(point)).sqrMagnitude;if(d>90)continue;
   float dot=V.Dot(f,e.dir);int s=dot>=0?1:-1;
   float remain=s>0?Extent(routes[e.id])-routes[e.id].metres[e.node]-V.Dot(e.Nearest(point)-e.a,e.dir):
    routes[e.id].metres[e.node]+V.Dot(e.Nearest(point)-e.a,e.dir);
   float score=Abs(dot)-.035f*d-(remain<12&&e.id!=0?2.5f:0);
   if(score<=best)continue;best=score;edge=e;sign=s;
  }
  if(best<=-100){edge=ClosestRoad(point,out _);sign=V.Dot(f,edge.dir)>0?1:-1;}
  InitJourney(b,edge,sign,point);
  b.offset=V.Dot(Flat(b.position)-b.roadPoint,V.Cross(V.up,b.trackDir));
  b.lane=edge.width*.49f;b.laneGoal=b.lane;b.passing=false;b.mergeTime=b.escapeTime=b.planTimer=0;
  b.laneAngle=V.SignedAngle(b.trackDir,f,V.up)*Deg2Rad;
  b.attack=0;b.opponent=null;
 }
 // Each car chooses its own next junction and direction once, far enough
 // in advance to slow down. It never re-rolls its choice at a redirection.
 void ChooseTurn(Vehicle b,float minimum=23){
  Route road=routes[b.roam];int s=b.sign;
  float end=s>0?Extent(road):0;
  b.junction=new TurnOption{route=b.roam,enter=end,exit=road.id==0?(s>0?0:Extent(road)):end,sign=road.id==0?s:-s};
  float nearest=Abs(end-b.roadS)+.04f;
  bool found=false;
  for(int i=0;i<road.choices.Count;i++){
   TurnOption t=road.choices[s>0?i:road.choices.Count-1-i];
   float distance=(t.enter-b.roadS)*s;bool terminal=Abs(end-t.enter)<1.5f&&road.id!=0;
   if((distance<minimum&&!terminal)||distance<-.04f||distance>nearest+.1f)continue;
   StreetAt(road,t.enter,s,out V incoming,out _);
   Route next=routes[t.route];
   b.itinerary=unchecked(b.itinerary*1664525+1013904223);
   int preferred=(b.itinerary&256)==0?1:-1;
   if(!terminal&&(b.itinerary&255)>145)continue;
   for(int side=preferred;;side=-preferred){
    if((side==1?Extent(next)-t.exit:t.exit)>19){
     StreetAt(next,t.exit,side,out V outgoing,out _);
     float dot=V.Dot(incoming,outgoing);
     if(dot>-.6f&&(terminal||dot<.98f)){
      t.sign=side;b.junction=t;found=true;nearest=distance;break;
     }
    }
    if(side==-preferred)break;
   }
   if(found)break;
  }
  float radius=found?Min(11.5f,road.width+4.7f):road.id==0?0:4.4f;
  b.turnEntry=Clamp(b.junction.enter-s*radius,0,Extent(road));
  b.turnDistance=Max(0,(b.turnEntry-b.roadS)*s);
 }
 float BendSpeed(Vehicle b){
  if(b.junction.route==b.roam&&b.junction.sign==b.sign&&!b.cornering)return 999;
  float bend=b.civil?6.1f:8.35f;
  if(b.junction.route==b.roam&&!b.bypass)bend=3.5f;
  if(b.bypass)bend+=.7f;
  if(!b.cornering)return Sqrt(bend*bend+11*b.turnDistance);
  // Slow for the tightest part of the upcoming arc. The required yaw
  // rate is v * curvature, so the chassis can always follow the wheels.
  float turn=b.bend.Curvature(b.turnU);
  for(int i=1;i<=4;i++)turn=Max(turn,b.bend.Curvature(Min(1,b.turnU+i*.036f)));
  float rate=b.bypass?(b.civil?1.06f:1.21f):(b.civil?.92f:1.08f);
  return Min(bend,rate/Max(.001f,turn));
 }
 // An optional lateral bow has zero displacement and slope at both ends.
 // Its analytic derivatives are used for both distance integration and braking.
 struct Bend {
  public V a,b,c,d,bow;
  public V Point(float t){
   float s=1-t;
   return s*s*s*a+3*s*s*t*b+3*s*t*t*c+t*t*t*d+16*s*s*t*t*bow;
  }
  public V Tangent(float t){
   float s=1-t;
   return 3*(s*s*(b-a)+2*s*t*(c-b)+t*t*(d-c))+32*t*s*(1-2*t)*bow;
  }
  public float Curvature(float t){
   V v=Tangent(t),dv=6*((1-t)*(c-2*b+a)+t*(d-2*c+b))+32*(1-6*t+6*t*t)*bow;
   return Abs(Cross2(v,dv))/Max(.0001f,v.sqrMagnitude*v.magnitude);
  }
  public void Bow(float amount){bow=V.Cross(V.up,(d-a).normalized)*amount;}
 }
 Bend PlanBend(Vehicle car,TurnOption t,V here,V forward,out float exit){
  var next=routes[t.route];
  float past=t.route==car.roam?5:Min(11.5f,next.width+4.7f);
  exit=Clamp(t.exit+t.sign*past,0,Extent(next));
  V end=StreetAt(next,exit,t.sign,out V leave,out _);
  end+=V.Cross(V.up,leave)*(next.width*.49f);
  float handle=t.route==car.roam?3.65f:Clamp((end-here).magnitude*.385f,2.4f,9.1f);
  return new Bend{a=here,b=here+forward*handle,c=end-leave*handle,d=end};
 }
 void BeginBend(Vehicle b,V here,V forward){
  forward=Q.Euler(0,b.laneAngle*Rad2Deg,0)*forward;
  b.bend=PlanBend(b,b.junction,here,forward,out float exit);
  b.junction.exit=exit;
  b.bend.Bow(b.arcShift);
  b.turnU=b.laneAngle=b.arcCheck=0;b.cornering=true;b.laneGoal=b.offset;b.passing=false;
  b.escapeTime=b.mergeTime=b.planTimer=0;
 }
 V Cruise(Vehicle b,float step,out Q yaw){
  float stopped=Min(step,b.blockedStep);b.blockedStep-=stopped;step-=stopped;
  V p=Flat(b.position),dir=b.trackDir;
  for(int pass=0;pass<4;pass++){
   if(!b.cornering){
    float move=Min(step,b.turnDistance);step-=move;b.roadS+=b.sign*move;
    b.turnDistance=Max(0,b.turnDistance-move);
    b.roadPoint=StreetAt(routes[b.roam],b.roadS,b.sign,out dir,out b.node);
    p=b.roadPoint+V.Cross(V.up,dir)*b.offset;
    if(b.turnDistance>.001f||step<=0)break;
    if(b.junction.route==b.roam&&b.junction.sign==b.sign){
     b.roadS=b.junction.exit;ChooseTurn(b);continue;
    }
    BeginBend(b,p,dir);
   }
   // Advance in metres along a cubic tangent to both lanes, rather than
   // transferring directly to the next road's offset.
   while(step>.0001f&&b.turnU<1){
    float arc=Min(step,.28f);
    float du=arc/Max(.1f,b.bend.Tangent(b.turnU).magnitude);
    float rate=Max(.1f,b.bend.Tangent(Min(1,b.turnU+du*.5f)).magnitude);
    float next=Min(1,b.turnU+arc/rate);
    step=Max(0,step-(next>=1?(1-b.turnU)*rate:arc));b.turnU=next;
   }
   float u=b.turnU;
   p=b.bend.Point(u);
   dir=b.bend.Tangent(u).normalized;
   if(u<1)break;
   ResetGate(b,null);b.cornering=false;b.turnCount++;b.roam=b.junction.route;b.sign=b.junction.sign;
   b.roadS=b.junction.exit;b.laneGoal=b.lane=b.offset=routes[b.roam].width*.49f;
   b.roadPoint=p-V.Cross(V.up,dir)*b.offset;
   b.planTimer=0;ChooseTurn(b);
   if(step<.0001f)break;
  }
  b.trackDir=dir;
  p=DrivenPoint(p,dir,.04f);yaw=Incline(p,dir);return p;
 }
}
