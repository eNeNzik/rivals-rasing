using static System.MathF;
using V=System.Numerics.Vector2;

sealed partial class Host {
 // The target index is always the far end of a directed road segment.
 readonly Dictionary<(RRPath,int),(RRPath path,int index,int sign)> outlets=new();
 void IndexRoadEnds(){
  foreach(var road in world.roads.Concat(world.courses)){
   foreach(int sign in new[]{1,-1}){
    int end=sign==1?road.x.Length-1:0;
    var pos=Point(road,end);
    if(V.DistanceSquared(pos,Point(road,road.x.Length-1-end))<1){
     outlets[(road,sign)]=(road,sign==1?1:road.x.Length-2,sign);continue;
    }
    V forward=Unit(pos-Point(road,end-sign));
    float best=float.MaxValue;
    foreach(var other in world.roads){
     if(other==road)continue;
     for(int i=0;i<other.x.Length;i++){
      V pt=Point(other,i);float dist=V.DistanceSquared(pos,pt);
      if(dist>64)continue;
      for(int step=-1;step<=1;step+=2){
       if(i+step<0||i+step>=other.x.Length)continue;
       float alignment=V.Dot(forward,Unit(Point(other,i+step)-pt));
       float score=dist+18*(1-alignment);
       if(alignment<-.65f||score>=best)continue;
       best=score;outlets[(road,sign)]=(other,i+step,step);
      }
     }
    }
   }
  }
 }
 void AdvancePath(Bot b,V p){
  for(int count=0;count<12;count++){
   var road=b.road;var edge=Point(road,b.index);
   V segment=edge-Point(road,b.index-b.sign);
   // Pass a plane across the road, even while overtaking far from the centre.
   if(segment.LengthSquared()>.001f&&V.Dot(p-edge,Unit(segment))<-.25f)return;
   int next=b.index+b.sign;
   if(next>=0&&next<road.x.Length){b.index=next;continue;}
   if(b.car.race!=0){
    if(games.TryGetValue(b.car.race,out var game))game.finished++;
    b.car.race=0;
   }
   if(outlets.TryGetValue((road,b.sign),out var outlet)){
    b.road=outlet.path;b.index=outlet.index;b.sign=outlet.sign;
   }else{
    b.sign=-b.sign;b.index+=b.sign;
   }
   b.lane=b.road.width*.49f;b.passUntil=0;
   return;
  }
 }
 static V Ahead(Bot b,V p,float distance,out V along){
  var road=b.road;int i=b.index;
  V edge=Point(road,i),start=Point(road,i-b.sign);
  along=Unit(edge-start);
  float remaining=System.Math.Clamp(V.Dot(edge-p,along),0,V.Distance(start,edge));
  while(distance>remaining){
   distance-=remaining;i+=b.sign;
   if(i<0||i>=road.x.Length)return edge+along*distance;
   V prev=edge;edge=Point(road,i);along=Unit(edge-prev);remaining=V.Distance(prev,edge);
  }
  return edge-along*(remaining-distance);
 }
 static float Turn(float target,float actual)=>(float)System.Math.IEEERemainder(target-actual,360);
 static bool LaneOpen(Bot b,RRCar[] cars,V forward,V side,V p,float shift,float distance){
  foreach(var other in cars){
   if(other==b.car||other.ghost||other.parked)continue;
   V d=Pos(other)-p;
   if(Abs(V.Dot(d,side)-shift)>2.35f)continue;
   float ahead=V.Dot(d,forward);
   float closing=Max(0,-V.Dot(Dir(other.yaw),forward)*other.speed);
   if(ahead>-6&&ahead<distance+9+closing*1.65f)return false;
  }
  return true;
 }
 void DriveBot(Bot b,RRCar[] cars,float dt,double t){
  RRCar c=b.car;V p=Pos(c);
  if(t<b.start)return;
  V drift=b.slide*dt;b.slide*=Max(0,1-3.8f*dt);
  if(c.hp<=0){c.x+=drift.X;c.z+=drift.Y;c.speed=0;return;}
  AdvancePath(b,p);
  var road=b.road;
  V edge=Point(road,b.index),along=Unit(edge-Point(road,b.index-b.sign)),side=Right(along);
  float lateral=V.Dot(p-edge,side);
  bool racing=c.race!=0;
  float wanted=b.speed,closest=float.MaxValue;
  RRCar obstacle=null;
  foreach(var o in cars){
   if(o==c||!Collision(c,o)||o.parked)continue;
   V diff=Pos(o)-p;
   float d=V.Dot(diff,along);
   if(d<=0||d>Min(64,Max(11,c.speed*1.5f))||d>=closest||Abs(V.Dot(diff,side))>2.24f)continue;
   closest=d;obstacle=o;
  }
  if(obstacle!=null){
   float other=V.Dot(Dir(obstacle.yaw),along)*obstacle.speed;
   float across=-Sign(b.lane)*Min(road.width-1.2f,3f);
   if(t>=b.passUntil&&(racing||other<2)){
    if(LaneOpen(b,cars,along,side,p,across-lateral,closest)){
     b.avoid=across;b.passUntil=t+System.Math.Clamp((closest+6)/Max(8,c.speed),1,2.6);
    }else if(racing){
     float verge=Sign(b.lane)*(road.width+1.45f);
     if(LaneOpen(b,cars,along,side,p,verge-lateral,closest)){b.avoid=verge;b.passUntil=t+1.6;}
    }
   }
   if(t>=b.passUntil||closest<7)
    wanted=Min(wanted,Max(0,(closest-5.8f)*1.8f+Max(0,other)));
  }
  float goal=t<b.passUntil?b.avoid:b.lane;
  b.offset+=System.Math.Clamp(goal-b.offset,-4.8f*dt,4.8f*dt);
  if(Abs(lateral)>road.width)wanted*=.62f;
  // Aim down the next few segments. Steer more slowly as speed rises and
  // brake before sharp bends so a missed point cannot become an orbit.
  float lead=System.Math.Clamp(5+c.speed*.53f,5,25);
  V focus=Ahead(b,p,lead,out var tangent)+Right(tangent)*b.offset;
  float error=Turn(Yaw(focus-p),c.yaw);
  float bend=Abs(Turn(Yaw(tangent),Yaw(along)));
  float rate=System.Math.Clamp(104-c.speed*1.15f,54,104);
  if(bend>12)wanted=Min(wanted,Max(5,lead*rate/(bend*1.55f)));
  if(Abs(error)>26)wanted=Min(wanted,Max(2,lead*rate/(Abs(error)*1.65f)));
  if(Abs(error)>80)wanted=Min(wanted,1.6f);
  c.speed+=System.Math.Clamp(wanted-c.speed,-21*dt,8*dt);
  c.yaw+=System.Math.Clamp(error,-rate*dt,rate*dt);
  var next=p+Dir(c.yaw)*c.speed*dt+drift;
  bool Solid(V q){
   foreach(var o in Obstacles(q))if(string.IsNullOrEmpty(o.kind)&&Touches(q,o,.95f))return true;
   return false;
  }
  if(Solid(next)){
   b.stuck+=dt;c.speed=0;
   if(b.stuck>.28f&&t>=b.passUntil){
    b.avoid=lateral>0?-1:1;b.passUntil=t+2;
   }
   // Ease away from the verge without changing lanes every simulation step.
   var back=p-Dir(c.yaw)*dt*1.8f;
   if(b.stuck>.45f&&!Solid(back)){c.x=back.X;c.z=back.Y;}
   return;
  }
  b.stuck=0;
  Props(p,next,c);c.x=next.X;c.z=next.Y;
  if(c.hp<1&&world.pumps.Any(o=>Inside(next,o,1.87f,4.85f)))c.hp=c.kind==1?.51f:1;
 }
}
