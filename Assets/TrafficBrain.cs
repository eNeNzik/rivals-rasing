using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Rivals {
 int driverSerial;
 // All drivers decide from the same positions, before the first NPC moves.
 struct Seen {
  public Vehicle who;
  public V p,v,heading;
  public float half,width;
  public int next,road;
 }
 Seen[] seen=new Seen[320];
 readonly Dictionary<int,int> trafficCells=new Dictionary<int,int>(400);
 int seenCount;
 static int RegionCell(float a)=>FloorToInt(a/96);
 void SnapshotTraffic(V f){
  int n=rivals.Count+commuters.Count+salvage.Count+1;
  if(n>seen.Length)System.Array.Resize(ref seen,n*2);
  if(seenCount>n)System.Array.Clear(seen,n,seenCount-n);
  trafficCells.Clear();seenCount=0;
  if(n==1)return;
  RegisterDriver(car,loc,f,vel,-1);
  foreach(var b in commuters)Observe(b);
  foreach(var b in rivals)Observe(b);
  foreach(var b in salvage)Observe(b);
  AssignPriority();
 }
 void Observe(Vehicle b){
  b.beforeMove=b.position;
  V dir=b.hp<=0?b.heading:b.trackDir;
  if(dir.sqrMagnitude<.5f)dir=Flat(b.body.rotation*Quaternion.Inverse(b.correction)*V.forward).normalized;
  V speed=b.hp<=0?b.drift:dir*(b.roadSpeed<0?b.pace:b.roadSpeed);
  RegisterDriver(b,b.position,dir,speed,b.hp<=0||b.cornering?-1:b.roam>=0?b.roam:Current.route);
 }
 void RegisterDriver(Vehicle b,V point,V dir,V speed,int roadId){
  int key=Cell(RegionCell(point.x),RegionCell(point.z));
  int next=-1;
  if(trafficCells.TryGetValue(key,out int head))next=head;
  trafficCells[key]=seenCount;
  var spec=Fleet[b.type];
  seen[seenCount++]=new Seen{who=b,p=Flat(point),v=Flat(speed),heading=dir,road=roadId,
   half=spec.half+.15f,width=spec.width+.09f,next=next};
 }
 // Static props are normally outside the marked lanes. Check the intended
 // wheel path as well, especially before using a shoulder.
 bool ClearShoulder(V start,V f,V r,float across,bool civil){
  for(int j=0;j<=5;j++){
   V p=start+f*(j*3)+r*(across*Min(1,(j+1)*.36f));
   if(BlockedLane(p,f,2.54f,1.04f,civil))return false;
  }
  return true;
 }
 void PlanTraffic(Vehicle b,float dt,float width,ref float target,ref float speed,bool contest){
  if(b.roam>=0)speed=Min(speed,BendSpeed(b));
  PlanService(b,ref target,ref speed);
  if(b.roadSpeed<0)b.roadSpeed=speed;
  if(b.roadSpeed<.45f){
   // One draw per stop, never per frame. A speed fluctuation within a
   // queue must not reroll a driver's decision.
   if(b.stoppedFor==0){
    b.stops++;
    b.queuePass=((b.driverId*5+b.stops*3)&7)==0;
   }
   b.stoppedFor+=dt;
  }else if(b.roadSpeed>1.5f)b.stoppedFor=0;
  b.senseTime+=dt;b.planTimer-=dt;b.escapeTime=Max(0,b.escapeTime-dt);
  if(b.planTimer<=0){
   float period=b.closeTraffic||contest?.055f:.12f;
   float span=Min(b.senseTime,.19f);b.senseTime=0;
   b.planTimer=period;
   if(contest)RaceLine(b,width,target,speed,span);
   else Survey(b,width,target,speed,span);
  }
  // Keep the original driving profile when unobstructed. Restore power
  // progressively once a queue clears, including on a racing line.
  float permit=b.cornering?ArcSpeed(b,dt):GateSpeed(b,dt);
  float wanted=Min(Min(speed,b.speedLimit),permit);
  bool loose=LooseRoad(b.position);
  if(loose&&!contest)wanted=Min(wanted,b.pace*.79f);
  float next=TrafficPhysics.AdvanceSpeed(b.roadSpeed,wanted,b.civil,contest,loose?dt*.78f:dt);
  if(contest&&loose)speed=wanted; // DirtDrive integrates both pedals.
  else speed=b.roadSpeed=contest?next:Min(next,wanted+(wanted<.12f?0:1.45f));
  if(b.escapeTime>0||b.passing||b.cornering||b.mergeTime>0)target=b.laneGoal;
 }
 // Both cars must actually occupy the receiver's half of the same road.
 // The heading of a neighbouring street or the inside of a bend is insufficient.
 bool WrongWay(Vehicle b,in Seen other,int road){
  if(b.cornering||b.offset<.65f)return false;
  if(other.who!=car)return other.road==road&&other.who.offset<-.5f;
  if(!Lane(other.p,out var edge,out V mid)||edge.id!=road)return false;
  V along=edge.dir*Sign(V.Dot(other.heading,edge.dir));
  return V.Dot(other.heading,along)>.8f&&V.Dot(other.p-mid,V.Cross(V.up,along))<-.5f;
 }
 // Overtaking is safe only if there is space to merge back before
 // the next junction. Measure this along the street, including blind bends.
 bool MergeSpace(Vehicle b,int lead,float distance,float speed,float cruise){
  if(b.roam<0||lead<=0||lead==car.driverId)return true;
  Vehicle other=null;
  for(int i=1;i<seenCount;i++)if(seen[i].who.driverId==lead){other=seen[i].who;break;}
  if(other==null||other.hp<=0||other.pace<=4)return true;
  // A short queue may be passed as a unit. OppositeOpen measures the
  // whole group and the return gap, including traffic coming round a bend.
  if(other.stoppedFor>1.5f&&other.roadSpeed<.55f&&other.roam==b.roam&&other.sign==b.sign){
   if(!b.queuePass||b.stoppedFor<2.1f||b.roadSpeed>.55f||b.toGate<44||other.admitted)return false;
   for(int i=1;i<seenCount;i++){
    var a=seen[i].who;
    if(a==b||a.roam!=b.roam||a.sign!=b.sign)continue;
    float d=RoadGap(routes[b.roam],b.roadS,a.roadS,b.sign);
    if(d< -24||d>64)continue;
    if(a.passing||a.rejoining||a.offset<0||a.cornering||a.escapeTime>0)return false;
   }
   return true;
  }
  if(b.roam!=other.roam||b.sign!=other.sign||other.cornering)return false;
  float duration=(Max(0,distance)+15)/Max(1,cruise-Max(speed,other.pace));
  float length=Max(42,cruise*(duration+1.25f));
  if(duration>5||b.toGate<length+32)return false;
  for(int i=1;i<seenCount;i++){
   var a=seen[i].who;
   if(a==b||a==other||a.roam!=b.roam)continue;
   float range=(a.roadS-b.roadS)*b.sign;
   if(range< -8)continue;
   if(a.sign!=b.sign){
    if(range<length+Max(a.roadSpeed,a.pace)*(duration+1))return false;
   }else if(range<length+14)return false;
  }
  return true;
 }
 void Survey(Vehicle b,float width,float normal,float cruise,float span){
  V f=b.trackDir;if(f.sqrMagnitude<.5f)f=Flat(b.body.rotation*Quaternion.Inverse(b.correction)*V.forward).normalized;
  V r=V.Cross(V.up,f),at=Flat(b.position);
  float home=b.roam>=0?Clamp(b.lane,1.75f,width*.57f):Clamp(normal,1.85f-width,width-1.85f);
  if(b.cornering)home=b.offset;
  float alternate=home>=0?-width*.49f:width*.49f;
  if(b.passing&&b.escapeTime<=0)alternate=b.laneGoal;
  float lead=999,leaderSpeed=0,limit=999,escapeRange=999,collisionTime=999;
  int aheadId=0,threat=0;
  bool passClear=true,mergeClear=true,near=false,canPass=false,held=false;
  float facingRoom=999,approach=0;
  float myHalf=Fleet[b.type].half+.15f;
  bool safeRight=true;
  float speed=Max(b.roadSpeed,0),gap=b.civil?b.queueGap:b.queueGap*.79f;
  int myRoad=b.roam>=0?b.roam:Current.route;
  const float search=96;
  int first=RegionCell(at.x-search),last=RegionCell(at.x+search);
  int low=RegionCell(at.z-search),high=RegionCell(at.z+search);
  bool small=seenCount<22;
  if(small)first=last=low=high=0;
  for(int x=first;x<=last;x++)for(int z=low;z<=high;z++){
   int i=seenCount-1;
   if(!small&&!trafficCells.TryGetValue(Cell(x,z),out i))continue;
   for(;i>=0;i=small?i-1:seen[i].next){
    ref Seen o=ref seen[i];var a=o.who;if(a==b)continue;
    V delta=o.p-at;
    if(delta.sqrMagnitude>search*search||RRGrade.CrossTraffic(at.x,at.z,f.x,f.z,o.p.x,o.p.z,o.heading.x,o.heading.z))continue;
    if(delta.sqrMagnitude<38*38)near=true;
    float d=V.Dot(delta,f);
    if(d< -20)continue;
    float facing=V.Dot(o.heading,f),forward=V.Dot(o.v,f);
    float across=V.Dot(delta,r);
    // Follow curved parallel lanes by their road coordinates, except
    // where two street axes actually cross.
    if(!b.cornering&&o.road==myRoad&&Abs(facing)>.82f&&d>10&&Abs(across)<16)
     across=a.offset*Sign(facing)-b.offset;
    float side=across+b.offset;
    float wide=Fleet[b.type].width+o.width+.38f+Abs(V.Dot(o.heading,r))*o.half;
    float room=d-myHalf-o.half;
    bool inLane=Abs(across)<wide,atHome=Abs(side-home)<wide;
    bool beside=Abs(side-alternate)<wide;
    if(beside&&d> -Max(8,forward*.8f)&&room<Max(26,Max(speed,cruise)*1.5f+Max(0,-forward)*2.3f))passClear=false;
    if(atHome&&d> -Max(8,forward*.65f)&&room<Max(9,speed*.66f))mergeClear=false;
    // Do not fill a passing driver's return slot just because the car
    // is now outside the lane. Hold the headway until its rear is clear.
    if(b.roam>=0&&!b.passing&&a!=car&&a.hp>0&&a.roam==b.roam&&a.sign==b.sign&&
       (a.passing||a.rejoining||a.offset<0)&&d>0&&d<Max(35,speed*2.2f)){
     passClear=false;
     limit=Min(limit,Max(0,forward)+Max(0,room-7)*.85f);
    }
    if(a.driverId==b.passId&&d> -myHalf-o.half-3&&d<68&&atHome)held=true;
    if(d> -7&&d<20&&side>b.offset+.65f&&side<width+2.5f)safeRight=false;
    if(d<=0)continue;
    bool otherRacer=!a.civil&&a.hp>0;
    if(otherRacer&&forward< -9&&facing<-.79f&&d<escapeRange&&d<Max(32,(speed-forward)*1.68f)&&WrongWay(b,o,myRoad)){
     float crossing=across+V.Dot(o.v,r)*Min(.9f,d/Max(1,speed-forward));
     if(Abs(crossing)<2.26f&&Abs(across)<3.4f){
      threat=a.driverId;escapeRange=d;collisionTime=d/Max(1,speed-forward);
     }
    }
    // Once a turn is selected, evaluate its actual arc, not the extension
    // of the street we are leaving. Still brake for moving vehicles nearby.
    if(b.cornering){
     if(a.hp<=0||o.v.sqrMagnitude<=4||d>10)continue;
     if(!inLane||V.Dot(delta,o.v)>1&&facing<.45f)continue;
    }else if(TurnsHere(b)&&d>b.turnDistance+4&&b.turnDistance<30)continue;
    if(b.gate!=null&&a!=car&&a.gate==b.gate&&a.hp>0&&
       b.gate.first==b&&!a.cornering&&a.toGate>=12&&facing<.8f&&d>7)continue;
    // Crossing traffic yields to an earlier arrival. Stable IDs break
    // simultaneous ties at intersections without two cars inching together.
    if(Abs(facing)<.75f&&Abs(V.Dot(o.v,r))>1.1f&&d<Max(12,speed*2.25f)){
     float eta=-across/V.Dot(o.v,r),mine=d/Max(3,speed);
     if(eta>=0&&eta<mine+1.1f&&eta>mine-1.05f&&(a==car||eta<mine-.19f||Abs(eta-mine)<=.19f&&a.driverId<b.driverId)){
      limit=Min(limit,Sqrt(15*Max(0,room-gap)));
      passClear=false;
     }
    }
    if(atHome&&room<lead&&room<Max(28,cruise*2.25f)){
     lead=room;leaderSpeed=forward;aheadId=a.driverId;
     canPass=(a.hp<=0||o.v.sqrMagnitude<2.25f||forward>=0&&facing>.67f&&cruise-forward>5)
      &&!(a.passing||a.escapeTime>0)
      &&!(a!=car&&a.hp>0&&a.pace>4&&b.roam>=0&&b.toGate>0&&b.toGate<(a.stoppedFor>1.5f?44:Max(115,6*cruise)));
    }
    if(!inLane)continue;
    if((facing<-.6f||o.v.sqrMagnitude<1)&&room<facingRoom){facingRoom=room;approach=-forward;}
    // Leave enough room for a rolling turn out of a stationary queue.
    // Once the adjacent lane is clear we can spend this space on the arc.
    bool pullingOut=b.passing&&a.driverId==b.passId;
    float standstill=2.72f+(b.queueGap-1.45f)*.2f;
    if(a.hp<=0&&b.gate!=null&&b.toGate>0&&b.toGate<42)
     standstill=Max(standstill,8.3f+1.1f*Abs(V.Dot(o.heading,r))-myHalf-o.half);
    float margin=Lerp(standstill,Max(standstill,gap),InverseLerp(2,10,forward));
    // Leave room for the returning driver's steering arc only during a
    // head-on conflict. Cars in a normal queue still use the shorter gap.
    if(facing<-.55f)margin=b.offset<0||a.offset<0?8.5f:4.4f;
    float free=Max(0,room-margin),rolling=Max(0,forward);
    float slow=Sqrt(rolling*rolling+16*free);
    if(free<=Max(6,speed*.73f))slow=Min(slow,rolling+free*1.1f);
    if(free<=.12f)slow=Min(slow,rolling);
    if(pullingOut)slow=Max(slow,rolling+Min(5.4f,2.2f+.44f*Max(0,room)));
    limit=Min(limit,slow);
   }
  }
  // Probe through the curve of the street. A dropped lamp or sign is
  // surveyed at its resting position, independently of its source collider.
  float reach=Min(48,Max(23,speed*1.55f));
  bool probeOther=b.passing||canPass,measured=false;
  float half=Fleet[b.type].half+.12f,w=Fleet[b.type].width+.1f;
  if(!b.cornering)for(float d=2.1f;d<=reach;d+=3.2f){
   if(TurnsHere(b)&&d>b.turnDistance)break;
   V dir=f,centre=at+f*d-r*b.offset;
   if(b.roam>=0){
    centre=StreetAt(routes[b.roam],b.roadS+b.sign*d,b.sign,out dir,out _);
   }else if(b.inEvent&&!b.done){
    centre=Flat(EventPoint(b.travel+d,0,out var pose,true));dir=Flat(pose*V.forward).normalized;
   }
   V sideDir=V.Cross(V.up,dir);
   bool blocked=BlockedLane(centre+sideDir*home,dir,half,w,true);
   if(blocked){
    if(d<lead){lead=d;leaderSpeed=0;aheadId=-1;canPass=true;probeOther=true;}
    if(d<Max(10,speed*.7f))mergeClear=false;
    if(b.passing&&b.passId<0)held=true;
   }
   if(!measured&&(Abs(home-b.offset)<.1f?blocked:BlockedLane(centre+sideDir*b.offset,dir,half,w,true))){
    // Refine the first occupied interval to within 5 cm. Limiting speed
    // from the coarse sample itself could leave a driver creeping forever
    // with a specific preferred gap between two blocked lanes.
    float lo=Max(0,d-3.2f),hi=d;
    for(int j=0;j<6;j++){
     float mid=(hi+lo)*.5f;
     V nose=centre+sideDir*b.offset-dir*(d-mid);
     if(BlockedLane(nose,dir,half,w,true))hi=mid;else lo=mid;
    }
    float space=Max(0,lo-gap);
    float allowed=space<.18f?0:Min(Sqrt(16*space),space*2.25f);
    if(b.passing&&b.passId<0)allowed=Max(allowed,Min(5,2+lo*.6f));
    limit=Min(limit,allowed);
    measured=true;
   }
   if(probeOther&&BlockedLane(centre+sideDir*alternate,dir,half,w,true))passClear=false;
  }
  if(b.passing&&b.passId<0){
   for(int j=0;j<3;j++)if(BlockedLane(at-f*(j*3)+r*(home-b.offset),f,half,w,true))held=true;
  }
  b.closeTraffic=near;
  // A driver must see a continuing threat through their windshield.
  // No swerve for a tailgater, a single frame of steering or an empty lane.
  if(threat!=b.threatId){b.threatId=threat;b.notice=0;}
  else if(threat!=0)b.notice+=span;
  // A rolling escape takes time. For imminent head-on traffic, shorten
  // only the slowest reactions while still requiring sustained approach.
  float reaction=Min(b.reaction,Clamp(collisionTime*.42f,.34f,.63f));
  if(threat!=0&&b.notice>=reaction&&safeRight&&!b.cornering){
   float shoulder=width+.33f;
   if(ClearShoulder(at,f,r,shoulder-b.offset,true)){
    b.escapeTime=.98f;b.laneGoal=shoulder;
   }else if(ClearShoulder(at,f,r,width-1.18f-b.offset,true)){
    b.escapeTime=.96f;b.laneGoal=width-1.18f;
   }
  }
  if(b.escapeTime>0){
   b.passing=false;b.passId=0;b.mergeTime=.5f;
   b.speedLimit=Min(limit,Max(3,cruise*.64f));return;
  }
  if(b.cornering){
   b.laneGoal=b.offset;b.passing=false;b.mergeTime=0;b.speedLimit=limit;return;
  }
  bool wantPass=canPass&&lead<Max(28,cruise*(b.civil?2.08f:2.25f))&&leaderSpeed<cruise-1.25f&&threat==0;
  // Stay in the queue at a controlled crossing. A blocked exit is
  // handled by selecting an open street, never by cutting the line.
  if(b.gate!=null&&b.toGate>0&&b.toGate<23&&aheadId>0&&aheadId!=car.driverId)wantPass=false;
  if(wantPass&&b.civil&&b.gate!=null&&!RRCrossing.PassWindow(SignalCode(b.gate,b.roam),TrafficTime,b.toGate-b.stopLine,lead,b.roadSpeed))wantPass=false;
  if(!b.passing&&b.mergeTime<=0&&wantPass&&passClear&&(b.roam<0||b.turnDistance>17)
     &&MergeSpace(b,aheadId,lead,leaderSpeed,cruise)&&ClearShoulder(at,f,r,alternate-b.offset,true)
     &&OppositeOpen(b,aheadId,home,alternate,lead,cruise,leaderSpeed)){
   b.passing=true;b.passId=aheadId;b.laneGoal=alternate;b.mergeTime=.32f;
  }else if(b.passing){
   bool retreat=!passClear&&(Abs(b.offset-home)<1.05f||
    b.roam>=0&&(mergeClear||!held&&speed<2)&&ReturnOpen(b,home,Max(8,speed*.85f)));
   if(retreat){b.passing=false;b.mergeTime=0;}
   else if(held||!mergeClear)b.mergeTime=.32f;
   else if(!passClear){b.mergeTime=0;b.passing=false;}
   else if((b.mergeTime-=span)<=0)b.passing=false;
  }else if(b.mergeTime>0){
   if(mergeClear)b.mergeTime=Max(0,b.mergeTime-span);
  }
  if(!b.passing&&b.mergeTime<=0){b.passId=0;b.laneGoal=home;}
  if(b.passing&&leaderSpeed<1&&lead<15)limit=Min(limit,10);
  // Once two cars have stopped nose to nose the ordinary following
  // distance would hold both at zero forever. Give only the returning
  // vehicle a slow, continuous steering arc. Collision checks remain live.
  if(b.rejoining&&(b.offset>.6f||b.passing||!ReturnOpen(b,home,10)))b.rejoining=false;
  if(b.roam>=0&&!b.passing&&b.offset<.6f&&speed<4&&limit<3&&
     (b.rejoining||facingRoom>2.4f&&approach<1)&&ReturnOpen(b,home,10)){
   b.rejoining=true;b.mergeTime=0;b.passId=0;b.laneGoal=home;
   limit=Max(limit,2.85f);
  }
  b.speedLimit=limit;
 }
}
