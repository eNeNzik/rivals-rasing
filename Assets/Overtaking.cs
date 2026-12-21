using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Rivals {
 // Compare both lanes by distance along the road, even when the other
 // vehicle is behind a bend or outside the normal following radius.
 static float RoadGap(Route road,float s,float other,int sign){
  float d=sign*(other-s);
  if(road.id==0){
   float length=Extent(road);
   if(Abs(d)>length*.5f)d-=Sign(d)*length;
  }
  return d;
 }
 bool LaneCoordinates(Vehicle b,in Seen o,out float distance,out float side,out float forward){
  var a=o.who;
  if(b.roam>=0&&o.road==b.roam&&a.roam==b.roam&&!a.cornering){
   int sign=b.sign*a.sign;
   distance=RoadGap(routes[b.roam],b.roadS,a.roadS,b.sign);
   side=sign*a.offset;forward=sign*o.v.magnitude;return true;
  }
  V delta=o.p-Flat(b.position);
  distance=V.Dot(delta,b.trackDir);forward=V.Dot(o.v,b.trackDir);
  side=b.offset+V.Dot(delta,V.Cross(V.up,b.trackDir));
  if(b.roam>=0&&Lane(o.p,out var e,out var middle)&&e.id==b.roam){
   distance=RoadGap(routes[b.roam],b.roadS,routes[e.id].metres[e.node]+V.Dot(middle-e.a,e.dir),b.sign);
   side=V.Dot(o.p-middle,V.Cross(V.up,e.dir))*b.sign;
   forward=V.Dot(o.v,e.dir)*b.sign;return true;
  }
  return delta.sqrMagnitude<96*96||b.roam<0;
 }
 // Time for the front to clear the obstacle, including a launch from
 // rest, plus the time for the rear to leave the opposing lane.
 static float PassingTime(Vehicle b,float distance,float cruise){
  float cap=Max(3,Min(cruise,10)),v=Clamp(b.roadSpeed,0,cap);
  float accel=b.civil?3.4f:5.4f;
  float ramp=Min((cap-v)/accel,(Sqrt(v*v+2*accel*distance)-v)/accel);
  return ramp+Max(0,distance-ramp*(v+accel*ramp*.5f))/cap+2.15f;
 }
 bool OppositeOpen(Vehicle b,int lead,float home,float otherLane,float room,float cruise,float leaderSpeed){
  // Include the vehicle length, a merge gap and the distance travelled
  // while steering back. Never infer an open return slot from a stopped lead.
  float end=Max(0,room)+5.6f;
  if(b.roam>=0&&room<2.52f&&b.roadSpeed<1)return false;
  float leadSpeed=Clamp(leaderSpeed,0,cruise*.86f);
  if(leadSpeed>1)end+=leadSpeed*Min(6,(end+8)/Max(2,cruise-leadSpeed));
  float span=end;
  for(int pass=0;pass<4;pass++){
   float last=span;
   for(int i=0;i<seenCount;i++){
    ref Seen o=ref seen[i];var a=o.who;
    if(a==b||a.driverId==lead||(o.p-Flat(b.position)).sqrMagnitude>130*130)continue;
    if(!LaneCoordinates(b,o,out float d,out float side,out _))continue;
    if(d<=0||d>span+19||Abs(side-home)>o.width+Fleet[b.type].width+.5f)continue;
    if(d<span-5)continue;
    if(o.v.sqrMagnitude>1||a.passing||a.cornering||a.gate!=null&&a.pace>4&&a!=car&&a.toGate<a.stopLine+12)return false;
    span=Max(span,d);
   }
   if(span<=last+.01f)break;
   if(span>end+37||pass==3)return false;
  }
  float clear=span+8;
  float seconds=PassingTime(b,clear,cruise)+1.15f*InverseLerp(6,0,b.roadSpeed);
  float finish=clear+Max(13,Min(cruise,Max(11,b.roadSpeed))*1.45f);
  if(b.roam>=0){
   if(span>end+.1f&&(b.toGate<clear+22||b.turnDistance<clear+13))return false;
   if(b.turnDistance<clear+6||b.gate!=null&&b.toGate>0&&b.toGate<clear+5)return false;
   // Check the complete return path, including obstacles around the bend.
   for(float d=3;d<=finish;d+=3){
    V p=StreetAt(routes[b.roam],b.roadS+d*b.sign,b.sign,out V dir,out _);
    V side=V.Cross(V.up,dir);
    float lane=Lerp(otherLane,home,InverseLerp(clear,finish,d));
    if(BlockedLane(p+side*lane,dir,Fleet[b.type].half+.3f,Fleet[b.type].width+.18f,true))return false;
   }
  }
  float horizon=finish+seconds*Max(35,cruise)+10;
  for(int i=0;i<seenCount;i++){
   ref Seen o=ref seen[i];var a=o.who;
   if(a==b||a.driverId==lead)continue;
   float reach=Max(horizon,finish+seconds*o.v.magnitude+10);
   if((o.p-Flat(b.position)).sqrMagnitude>reach*reach)continue;
   // A car on the side street can already be committed to this lane.
   if(b.roam>=0&&a!=car&&a.hp>0&&a.roam>=0&&a.junction.route==b.roam&&a.junction.sign==-b.sign){
    float join=RoadGap(routes[b.roam],b.roadS,a.junction.exit,b.sign);
    if(join>0&&join+(a.cornering?0:a.turnDistance)<finish+Max(o.v.magnitude,a.pace)*seconds+8)return false;
   }
   if(!LaneCoordinates(b,o,out float d,out float side,out float forward))continue;
   float padding=Fleet[b.type].half+o.half+3;
   if(d< -padding-Max(0,forward)*.9f)continue;
   if(Abs(side-otherLane)>Fleet[b.type].width+o.width+.72f)continue;
   float closing=Max(0,-forward);
   if(a!=car&&a.hp>0&&a.roam>=0&&a.roam==b.roam&&a.sign==-b.sign)
    closing=Max(closing,a.pace);
   if(d<finish+padding+closing*seconds)return false;
  }
  return true;
 }
 // Recover even if a late arrival has forced both cars to stop. A bot
 // may creep only while steering into verified free space on its own side.
 bool ReturnOpen(Vehicle b,float home,float length){
  if(b.roam<0||b.cornering)return false;
  for(int i=0;i<seenCount;i++){
   ref Seen o=ref seen[i];
   if(o.who==b||(o.p-Flat(b.position)).sqrMagnitude>42*42)continue;
   if(!LaneCoordinates(b,o,out float d,out float side,out float forward))continue;
   // A stopped follower one car length behind cannot catch a car
   // accelerating forward. Keep the full rear buffer for moving traffic.
   float rear=forward<.4f&&o.v.sqrMagnitude<.2f?2.7f:Max(7,forward*.85f);
   if(Abs(side-home)<o.width+Fleet[b.type].width+.55f&&d> -rear&&d<length+4)return false;
  }
  return ClearShoulder(Flat(b.position),b.trackDir,V.Cross(V.up,b.trackDir),home-b.offset,true);
 }
}
