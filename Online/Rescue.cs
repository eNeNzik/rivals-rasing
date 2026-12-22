using static System.MathF;
using V=System.Numerics.Vector2;
sealed partial class Host {
 // The opposite lane, a car in the mirror and oncoming cars on a parallel
 // road are not reasons to swerve. Only a visible wrong-way threat qualifies.
 void EscapeHeadOn(Bot b,V along){
  var c=b.car;var r=b.response;
  if(c.race!=0||b.trip.bending||b.offset<.65f||c.speed<2||r.evade>0)return;
  foreach(var o in traffic){
   if(o.car.kind==1||o.wreck||o.ahead<2||o.speed> -12||o.side<.55f||
     V.Dot(o.front,along)>-.8f||o.ahead>(c.speed-o.speed)*2.4f||
     Abs(o.side-b.offset)>o.radius+.15f)continue;
   if(o.car.id<0&&botsById.TryGetValue(o.car.id,out var other)&&
     (other.road!=b.road||other.offset>-.5f))continue;
   if(r.threat!=o.car.id){
    r.threat=o.car.id;r.alert=r.now+.19+r.cautious*.27;return;
   }
   if(r.now<r.alert)return;
   float line=Max(o.side+o.radius+.5f,b.offset+2.8f);
   if(line>b.road.width+2.35f)return;
   float length=Math.Clamp(c.speed*1.55f,15,39);
   NearbyReservations(b,Pos(c));
   if(!Corridor(b,line,length,1.65f,10,false))return;
   Corridor(b,line,length,1.65f,10,true);
   r.evadeTarget=line;r.evade=1.32f;r.threat=0;
   return;
  }
  r.threat=0;
 }
 bool CanBack(RRCar c,RRCar[] cars,V q){
  var f=Dir(c.yaw);var size=Specs(c);
  if(SolidCar(q,f,size)||FallenAt(q,f,size.half,size.width))return false;
  foreach(var o in cars){
   if(o==c||o.parked||!Collision(c,o))continue;
   var delta=Pos(o)-q;
   if(V.Dot(delta,f)>1||delta.LengthSquared()>24*24)continue;
   V g=Dir(o.yaw);var box=Specs(o);
   float approach=Max(0,V.Dot(g,f)*(o.reverse?-o.speed:o.speed));
   if(BoxesMeet(delta,f,size.half+.36f+approach*.55f,size.width+.18f,g,box.half,box.width))return false;
  }
  return true;
 }
 bool OrderReverse(Bot b,RRCar[] cars,float length){
  var c=b.car;var r=b.response;
  if(b.backUp>0||c.speed>.6f||r.reverseLock>0||r.attempts>=2)return false;
  var p=Pos(c);V f=Dir(c.yaw);
  float free=0;
  for(float d=.25f;d<length+.26f;d+=.25f){
   if(!CanBack(c,cars,p-d*f))break;
   free=d;
  }
  if(free<.7f)return false;
  b.backUp=Min(length,free);r.attempts++;r.reverseLock=5+r.cautious*3;
  c.speed=0;b.laneAngle=0;r.stopped=0;
  return true;
 }
 // On a mutual stand-off only one driver yields. If the preferred driver
 // is boxed in, the other can back up, otherwise both continue to wait.
 void Deadlock(Bot b,RRCar[] cars){
  var c=b.car;var r=b.response;
  if(c.reverse||r.stopped<1.65f+r.cautious||r.reverseLock>0||r.leader==0)return;
  if(!botsById.TryGetValue(r.leader,out var other)||other.car.hp<=0||other.car.speed>.4f)return;
  var q=other.response;
  bool mutual=q.leader==c.id;
  bool intrusion=b.offset<-.4f||b.trip.bending&&r.frustration>4;
  if(!mutual&&!intrusion){
   // Two former grid neighbours can reach a stop line side by side.
   // If each blocks the other's clearance scan, the car farther from
   // the junction yields by one car length. Keep the nearer exit clear.
   var approach=b.approach;var ahead=other.approach;
   if(approach.node<0||ahead.node!=approach.node||approach.inside||ahead.inside||
      b.road!=other.road||b.sign!=other.sign||approach.blockId!=other.car.id||
      ahead.blockId!=c.id||approach.toGate<=ahead.toGate+.2f||q.stopped<1||
      other.backUp>0||!OrderReverse(b,cars,4.6f))return;
   b.passing=false;b.clear=0;r.reservation.Release();b.planIn=0;
   approach.scan=ahead.scan=0;return;
  }
  // The coordinated pull-out owns the reverse decision for intersecting
  // road guides. Do not cancel that manoeuvre in the same planning tick.
  if(other.road!=b.road&&V.Dot(Dir(c.yaw),Dir(other.car.yaw))<-.55f)return;
  if(!intrusion&&other.car.id>c.id&&q.attempts==0&&
    CanBack(other.car,cars,Pos(other.car)-Dir(other.car.yaw)))return;
  if(other.backUp>0||!OrderReverse(b,cars,Math.Clamp(10-V.Distance(Pos(c),Pos(other.car)),1.4f,4.1f)))return;
  b.passing=false;b.clear=0;r.reservation.Release();b.planIn=0;
 }
 bool ReverseStep(Bot b,RRCar[] cars,float dt,double t){
  var c=b.car;
  if(b.backUp<=.02f){
   b.backUp=0;
   if(c.reverse){c.reverse=false;c.speed=0;b.planIn=0;}
   return false;
  }
  float step=Min(Sqrt(2*4*b.backUp),Min(2.3f,(c.reverse?c.speed:0)+3.9f*dt));
  V p=Pos(c),back=p-Dir(c.yaw)*Min(b.backUp,dt*step);
  c.steering=0;c.reverse=true;c.boost=false;c.braking=false;c.speed=step;
  if(!CanBack(c,cars,back)){
   b.backUp=0;c.speed=0;c.reverse=false;b.planIn=0;return false;
  }
  if(b.trip.road!=null){
   var street=b.trip.road;
   float s=street.Project(b.index,b.sign,back);
   b.index=street.Segment(s,b.sign);
  }
  // Keep fractional distance even in the outer districts where float
  // coordinates are spaced about a millimetre apart.
  b.backUp=Max(0,b.backUp-step*dt);Props(p,back,c,t);Place(c,back);
  return true;
 }
 void SeekService(Bot b,ref float goal,ref float speed){
  var c=b.car;var j=b.trip;
  if(c.race!=0||c.hp>(c.kind==1?.51f:1)*.4f||b.passing||j.bending||b.offset<.6f)return;
  foreach(var station in world.pumps){
   if(station.id!=j.road.id||station.h*b.sign<=0)continue;
   float gap=(station.w-j.metres)*b.sign;
   if(gap< -4||gap>43||j.remaining<gap+12)continue;
   float lane=station.h*b.sign;
   foreach(var o in traffic)if(o.ahead> -5&&o.ahead<gap+8&&Abs(o.side-lane)<o.radius+.4f)return;
   for(int k=1;k<=6;k++){
    float x=b.offset+(lane-b.offset)*Min(1,k*.31f);
    var p=Ahead(b,k*2.5f,out var f,out _)+Right(f)*x;
    if(StaticBlock(b,p,f))return;
   }
   goal+=(lane-goal)*Ease((43-gap)/22);speed=Min(speed,11);return;
  }
 }
}
