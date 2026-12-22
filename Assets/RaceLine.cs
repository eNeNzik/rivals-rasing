using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Rivals {
 bool Contesting(Vehicle b)=>(racing||b.completingRun)&&b.inEvent&&!b.done&&!b.civil&&b.hp>0&&b.roam<0;

 // An interval of unusable car-centre positions at the predicted meeting
 // point. All drivers read the same pre-movement traffic snapshot.
 struct RaceBlock {
  public float side,radius,room,forward,encounter,following;
 }
 RaceBlock[] raceBlocks=new RaceBlock[48];

 // The verge is only a last resort. A breakaway sign is fair game, but
 // a wall, guardrail, tree, steep bank or the sea is not an escape route.
 bool OpenVerge(Vehicle b,float target,float distance){
  var spec=Fleet[b.type];
  float approach=Clamp(distance-5,5,Max(9,b.roadSpeed*1.1f));
  float last=Min(distance+10,Max(24,b.roadSpeed*1.7f));
  for(float d=1;d<=last;d+=2.2f){
   float side=SmoothStep(b.offset,target,d/approach);
   V p=EventPoint(b.travel+d,side,out var pose,true);
   if(p.x<Shore(p.z)+2||Up(p).y<.875f)return false;
   V dir=Flat(pose*V.forward).normalized;
   var box=new TrafficBox{at=Flat(p)};
   box.Align(dir,spec);box.width+=.16f;
   if(WorldContact(box,false,out _,ignoreLoose:true))return false;
  }
  return true;
 }

 void RaceLine(Vehicle b,float width,float normal,float cruise,float span){
  var spec=Fleet[b.type];
  float edge=width-spec.width-.09f;
  float home=Clamp(normal,-edge,edge);
  V f=b.trackDir;
  if(f.sqrMagnitude<.5f)f=Flat(b.body.rotation*Q.Inverse(b.correction)*V.forward).normalized;
  V at=Flat(b.position);
  float speed=Max(0,b.roadSpeed),probe=Max(11,Max(speed,cruise*.82f));
  float ahead=Max(35,probe*2.15f),search=ahead+66;
  float first=999,limit=999;
  int count=0;
  b.closeTraffic=false;
  for(int i=0;i<seenCount;i++){
   ref Seen o=ref seen[i];
   var a=o.who;
   if(a==b)continue;
   // Only the chosen, live target of an intentional attack is exempt.
   if(a.hp>0&&!a.civil&&(a==car&&b.attack>0||a==b.opponent))continue;
   V delta=o.p-at;
   if(delta.sqrMagnitude>search*search)continue;
   float d=V.Dot(delta,f);
   if(d< -9)continue;
   V dir=f,right=V.Cross(V.up,dir);
   float side=b.offset+V.Dot(delta,right);
   if(d>7){
    // Project onto the course at the other car, including blind bends.
    V p=EventPoint(b.travel+d,0,out Q rot,true);
    dir=Flat(rot*V.forward).normalized;
    right=V.Cross(V.up,dir);
    d+=V.Dot(o.p-Flat(p),dir);
    side=V.Dot(o.p-Flat(p),right);
   }
   float forward=V.Dot(o.v,dir),across=V.Dot(o.v,right);
   float facing=Abs(V.Dot(o.heading,dir)),cross=Abs(V.Dot(o.heading,right));
   float room=d-spec.half-.11f-o.half*facing-o.width*cross;
   float relative=probe-forward;
   if(d>10&&(relative<.65f||room>Max(19,relative*2.16f)))continue;
   float eta=Max(0,room)/Max(1,relative);
   // For parallel traffic, sideways motion on a bend is already reflected
   // by the course frame. Crossing cars need a longer prediction.
   side+=across*Min(eta,facing>.86f?.28f:1.65f);
   float radius=spec.width+.115f+o.width*facing+o.half*cross;
   if(Abs(side)>width+6+radius)continue;
   float encounter=Max(0,Min(Max(0,d),probe*eta));
   if(encounter>ahead)continue;
   if(count==raceBlocks.Length)System.Array.Resize(ref raceBlocks,count*2);
   // A faster moving racer clearing the same verge is a leader, not
   // another parked wreck. A safe following line must keep braking room
   // while crossing, and must not let a speed floor override that room.
   float followLimit=0;
   if(a!=car&&Contesting(a)&&a.passing&&facing>.88f&&forward>9&&room>3.3f&&
      Abs(a.laneGoal)>edge&&a.laneGoal*b.offset>0&&Abs(across)<8.5f){
    float freeRoom=room-2.6f;
    followLimit=Min(Sqrt(forward*forward+27*freeRoom),forward+freeRoom*.96f);
   }
   raceBlocks[count++]=new RaceBlock{side=side,radius=radius,room=room,forward=forward,encounter=encounter,following=followLimit};
   if(d<40)b.closeTraffic=true;
   if(d<=0)continue;
   bool inPath=Abs(side-b.offset)<radius;
   if((inPath||Abs(side-home)<radius||b.passing&&Abs(side-b.laneGoal)<radius)
      &&(forward<cruise-.6f||room<6))first=Min(first,encounter);
   if(!inPath)continue;
   // Leave steering room if boxed in. Opening a route releases this
   // restriction progressively as the car lines up with the gap.
   float roll=Max(0,forward),free=Max(0,room-3.8f);
   float follow=Sqrt(roll*roll+35*free);
   limit=Min(limit,Min(follow,roll+free*1.65f));
  }
  b.speedLimit=limit;
  if(first==999&&!b.passing){
   b.notice=0;b.mergeTime=0;b.laneGoal=home;return;
  }
  if(first<999)b.notice+=span;
  // Even a passing driver should not react to a single frame of danger.
  if(!b.passing&&b.notice<Clamp(b.reaction*.63f,.21f,.40f)){
   if(first>Max(7,speed*.55f))b.speedLimit=999;
   return;
  }
  // Restrict the nearest group only. Cars alongside also constrain the
  // sweep to the chosen gap, so the driver cannot jump across a neighbour.
  float horizon=first<999?first+Max(13,probe*.46f):12;
  float best=999,choice=b.offset,following=999;
  void TryLine(float lane,bool verge){
   float space=1.05f,maxFollow=999;
   for(int k=0;k<count;k++){
    ref RaceBlock o=ref raceBlocks[k];
    if(o.encounter>horizon)continue;
    float margin=Abs(lane-o.side)-o.radius;
    if(margin<-.001f){
     if(!verge||o.following<=0||lane*o.side<=0)return;
     maxFollow=Min(maxFollow,o.following);
     continue;
    }
    if(o.room<.65f&&Abs(b.offset-o.side)>=o.radius-.08f&&
       (lane-o.side)*(b.offset-o.side)<0)return;
    space=Min(space,margin);
   }
   float cost=Abs(lane-b.offset)*.67f+Abs(lane-home)*.33f-2.1f*Min(.45f,space);
   if(b.passing)cost+=Min(2.3f,Abs(lane-b.laneGoal)*.72f);
   if(cost>=best)return;
   if((verge||b.onDirt)&&!OpenVerge(b,lane,Min(horizon,Max(10,first))))return;
   best=cost;choice=lane;following=maxFollow;
  }
  TryLine(home,false);
  if(first==999&&best<999){
   b.mergeTime=Max(0,b.mergeTime-span);
   if(b.mergeTime<=0){b.laneGoal=home;b.passing=false;b.notice=0;}
   return;
  }
  if(b.passing&&Abs(b.laneGoal)<=edge)TryLine(b.laneGoal,false);
  // Test both sides of every interval as well as a uniform sweep. This
  // finds slots narrower than the sample spacing without shrinking a car.
  for(int i=0;i<count;i++){
   ref RaceBlock o=ref raceBlocks[i];
   if(o.encounter>horizon)continue;
   for(int sign=-1;sign<=1;sign+=2){
    float lane=o.side+sign*o.radius;
    if(Abs(lane)>edge)continue;
    TryLine(lane,false);
    // Aim at the centre of narrow openings, not at a mirror on one side.
    float gap=.90f;
    for(int j=0;j<count;j++){
     ref RaceBlock other=ref raceBlocks[j];
     if(other.encounter>horizon||(other.side-lane)*sign<=0)continue;
     gap=Min(gap,(other.side-lane)*sign-other.radius);
    }
    if(gap>0)TryLine(Clamp(lane+sign*gap*.5f,-edge,edge),false);
   }
  }
  for(float x=-edge;x<=edge;x+=.24f)TryLine(x,false);
  TryLine(edge,false);
  if(best==999&&first<999){
   int node=Current.Gate(b.nextRing);
   bool closeGate=Current.distance[node]-b.travel<first+Clamp(speed*.82f,17,31);
   for(float outwards=closeGate?.32f:.95f;outwards<=(closeGate?.36f:5);outwards+=.65f){
    TryLine(width+outwards,true);
    TryLine(-width-outwards,true);
   }
  }
  if(best==999){
   b.laneGoal=b.offset;b.passing=true;return;
  }
  b.passing=true;b.mergeTime=.28f;b.laneGoal=choice;
  if(limit<cruise){
   float change=Abs(choice-b.offset);
   float seconds=.38f+Sqrt(change*.32f);
   // A rolling start leaves enough wheel travel to steer around a wreck.
   float roll=Clamp(first/seconds,4,cruise);
   b.speedLimit=Max(limit,roll);
  }
  b.speedLimit=Min(b.speedLimit,following);
 }

 float DirtDrive(Vehicle b,float goal,ref float speed,float dt){
  ref TireMotion motion=ref b.dirtMotion;
  V heading=Flat(b.body.rotation*Q.Inverse(b.correction)*V.forward).normalized;
  if(!b.onDirt)motion=new TireMotion{angle=Q.LookRotation(heading).eulerAngles.y,vel=heading*b.roadSpeed};
  else motion.vel=V.ClampMagnitude(motion.vel,Max(0,b.roadSpeed));
  V f=Q.Euler(0,motion.angle,0)*V.forward,r=V.Cross(V.up,f);
  float forward=V.Dot(f,motion.vel),lateral=V.Dot(r,motion.vel);
  float look=Clamp(5+b.roadSpeed*.41f,6,21);
  V aim=Flat(EventPoint(b.travel+look,goal,out _,true)-b.position);
  float error=V.SignedAngle(f,aim,V.up);
  float turn=Clamp((error-motion.spin*.15f)/23,-1,1);
  float gas=forward>speed+1?-1:forward>speed?0:1;
  var spec=Fleet[b.type];
  motion.Step(dt,gas,turn,false,true,V.Dot(Up(b.position),f),f,r,ref forward,ref lateral,
   spec.accel,BaseBrake(b.type),spec.speed,spec.handling,1-b.hp,0,0,b.burst>0,weather);
  speed=b.roadSpeed=motion.vel.magnitude;
  float travel=Max(0,V.Dot(motion.vel,b.trackDir))*dt;
  V right=V.Cross(V.up,b.trackDir);
  b.offset+=V.Dot(motion.vel,right)*dt;
  b.laneAngle=Clamp(V.SignedAngle(b.trackDir,motion.vel,V.up)*Deg2Rad,-.8f,.8f);
  return travel;
 }
}
