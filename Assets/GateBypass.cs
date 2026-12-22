using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Rivals {
 // A wreck before the stop line is different from a queue. The standard
 // passing manoeuvre must be over before a junction, so it cannot handle
 // this case. Request the same exclusive slot as a turn, including lights.
 bool ApproachBlocked(Vehicle b,out float distance){
  distance=999;
  // A driver who has already been granted the crossing can follow a
  // clear route at walking pace. Do not force every follower to settle
  // to zero before they can use the same gap.
  bool rolling=b.roadSpeed>.38f&&b.roadSpeed<4.8f&&b.toGate>b.stopLine+.6f;
  if(!rolling&&(b.stoppedFor<.18f||b.roadSpeed>.5f)||b.passing||b.escapeTime>0||
     b.rejoining||b.offset<1.1f||b.inEvent||Abs(b.laneAngle)>.12f)return false;
  V dir=b.trackDir,side=V.Cross(V.up,dir),p=Flat(b.position);
  var mine=Fleet[b.type];
  foreach(int i in localStops){
   ref Seen o=ref seen[i];V delta=o.p-p;
   float d=V.Dot(delta,dir);
   if(d<1||d>16||d>=distance)continue;
   if(Abs(V.Dot(delta,side))>mine.width+o.width+.29f+Abs(V.Dot(side,o.heading))*o.half)continue;
   if(o.who.hp>0){
    // A live driver may move again. Leave a safe merge gap, and never
    // use the wreck detour to squeeze between two occupied lanes.
    // Upstream of the stop area the regular pass planner already
    // evaluates oncoming traffic around the bend and through the return.
    if(o.who!=car||o.v.sqrMagnitude>.08f||b.toGate-d>b.stopLine+5)return false;
    for(int j=1;j<seenCount;j++){
     ref Seen other=ref seen[j];
     if(other.who==b||other.who.hp<=0||V.Dot(other.heading,dir)>-.73f)continue;
     V gap=other.p-o.p;
     float lateral=V.Dot(gap,side),ahead=V.Dot(gap,dir);
     if(lateral< -1&&lateral> -2*routes[b.roam].width&&ahead> -7&&
        ahead<8+Max(0,-V.Dot(other.v,dir))*2.7f)return false;
    }
   }
   distance=d;
  }
  return distance<(rolling?12.75f:18);
 }
 // Evaluate from the stopped pose rather than the usual bend entry,
 // which can be underneath the obstacle. A fourth-order lateral bow
 // joins the incoming and outgoing tangents with no jump in lane speed.
 bool ApproachBypass(Vehicle b,float distance){
  var road=routes[b.roam];
  float length=Clamp(distance*2.05f,14.55f,30);
  float end=b.roadS+b.sign*length;
  float left=b.sign>0?Extent(road)-end:end;
  if(left<13)return false;
  V p=Flat(b.position),f=b.trackDir;
  // Do not take the junction away from a driver still returning to the
  // lane in front. The gate owner can be moving and absent from localStops.
  for(int i=1;i<seenCount;i++){
   var other=seen[i].who;
   if(other==b||other.hp<=0||other.roam!=b.roam||other.sign!=b.sign)continue;
   float ahead=V.Dot(seen[i].p-p,f);
   if(ahead>0&&ahead<length+6&&Abs(Cross2(seen[i].p-p,f))<5)return false;
  }
  V finish=StreetAt(road,end,b.sign,out V leave,out _)+V.Cross(V.up,leave)*road.width*.49f;
  if(V.Dot(f,leave)<.91f)return false;
  float reach=length*.39f;
  var path=new Bend{a=p,b=p+f*reach,c=finish-leave*reach,d=finish};
  for(float k=length+1;k<=Max(length+6,b.toGate+11);k+=1.4f){
   var mid=StreetAt(road,b.roadS+b.sign*k,b.sign,out var forward,out _);
   if(Occupied(b,mid+V.Cross(V.up,forward)*road.width*.49f,forward))return false;
  }
  // Prefer the centre of our own side, then try the outer edge. Any
  // available room must accommodate the full rotated body and margin.
  foreach(float shift in approachOffsets){
   if(Abs(b.offset+shift)>road.width-Fleet[b.type].width-.1f)continue;
   path.Bow(shift);
   if(!ArcOpen(b,path,0,.065f))continue;
   b.bypassPath=path;b.bypassExit=end;
   return true;
  }
  return false;
 }
 static readonly float[] approachOffsets={-2.6f,2.6f,-2.86f,2.86f,-3.1f,3.1f,-3.22f,3.22f,-3.35f,3.35f,-3.55f,3.55f,-3.92f,3.92f,-4.32f};
 void TakeBypass(Vehicle b){
  b.junction=new TurnOption{route=b.roam,sign=b.sign,exit=b.bypassExit,gate=b.gate};
  b.bend=b.bypassPath;b.turnDistance=0;
  b.turnU=b.laneAngle=b.arcCheck=0;b.cornering=true;b.laneGoal=b.offset;
  b.passing=b.rejoining=false;b.passId=0;
  b.escapeTime=b.mergeTime=b.planTimer=0;b.speedLimit=999;
 }
}
