using static System.MathF;
using V=System.Numerics.Vector2;

sealed partial class Host {
 // Road-space coordinates keep a vehicle on the outside of a curve from
 // appearing to block the inside lane. Scratch data belongs to one host tick.
 readonly record struct Block(float ahead,float side,float radius,float speed,bool wreck);
 readonly List<Block> traffic=new();
 readonly V[] preview=new V[72];
 void LookAhead(Bot b,V p,V along,RRCar[] cars){
  traffic.Clear();
  preview[0]=p-Right(along)*b.offset;
  int count=0;
  foreach(var o in Neighbours(cars,p,275)){
   if(o==b.car||o.parked||!Collision(b.car,o))continue;
   V q=Pos(o),d=q-p;
   float range=d.LengthSquared();
   if(range>275*275||range>625&&V.Dot(d,along)<-20)continue;
   int needed=System.Math.Clamp((int)(Sqrt(range)*.31f)+3,1,preview.Length-1);
   while(count<needed){count++;preview[count]=Ahead(b,p,count*4,out _);}
   float best=float.MaxValue,dist=0,lane=0;
   V direction=along;
   for(int j=0;j<needed;j++){
    V segment=preview[j+1]-preview[j];
    float u=System.Math.Clamp(V.Dot(q-preview[j],segment)/Max(.01f,segment.LengthSquared()),j==0?-6:0,1);
    V delta=q-(preview[j]+segment*u);
    if(delta.LengthSquared()>=best)continue;
    best=delta.LengthSquared();direction=Unit(segment);dist=4*(j+u);lane=V.Dot(delta,Right(direction));
   }
   if(best>Pow(b.road.width+6,2))continue;
   V other=Dir(o.yaw);
   float cos=V.Dot(other,direction),sin=V.Dot(other,Right(direction));
   float radius=.96f*Abs(cos)+2.16f*Abs(sin)+1.14f;
   traffic.Add(new(dist,lane,radius,cos*o.speed,o.hp<=0));
  }
 }
 bool RoadClear(Bot b,float lane,float length){
  // Check both the pull-out and the return, including the guard rail.
  for(float s=1;s<=length+1;s+=1.6f){
   V centre=Ahead(b,Pos(b.car),s,out var f);
   float amount=System.Math.Clamp(s/6,0,1)*System.Math.Clamp((length+1-s)/6,0,1);
   float x=s<length*.5f?b.offset:b.lane;
   if(Solid(centre+Right(f)*(x+(lane-x)*amount)))return false;
  }
  return true;
 }
 bool OpenLine(Bot b,float lane,float length,float seconds){
  foreach(var o in traffic){
   if(o.ahead< -6||o.ahead>length+7+Max(0,-o.speed)*seconds)continue;
   if(Abs(o.side-lane)<o.radius+.17f)return false;
   // A clear destination is not enough if another car is alongside or
   // if the return path crosses a neighbouring queue.
   if((lane-o.side)*(b.offset-o.side)<0&&o.ahead<6)return false;
   if((lane-o.side)*(b.lane-o.side)<0&&Abs(o.ahead-length)<6)return false;
  }
  // Two queued cars should not both take the same opening in one tick.
  foreach(var other in ai){
   if(other==b||other.road!=b.road||other.car.hp<=0||!Collision(b.car,other.car))continue;
   bool merging=Abs(other.lane-other.offset)>1.1f;
   if(!other.passing&&!merging)continue;
   V d=Pos(other.car)-Pos(b.car);
   if(d.LengthSquared()>24*24||V.Dot(d,Dir(b.car.yaw))< -6)continue;
   // Different outbound lines can still need the very same merge slot.
   // Keep a following car in line until the first car has some headway.
   if(b.sign==other.sign&&Abs(b.lane-other.lane)<2.6f)return false;
   float target=other.passing?other.avoid:other.lane;
   if(Abs(lane-target*b.sign*other.sign)<2.55f)return false;
  }
  return RoadClear(b,lane,length);
 }
 void PlanLane(Bot b,RRCar[] cars,V p,V along){
  RRCar c=b.car;bool racing=c.race!=0;
  LookAhead(b,p,along,cars);
  b.limit=b.speed;
  if(b.passing&&b.clear<=0){
   bool mergeFree=true;
   foreach(var o in traffic)if(o.ahead> -5.8f&&o.ahead<8&&Abs(o.side-b.lane)<o.radius+.3f)mergeFree=false;
   if(mergeFree)b.passing=false;
  }
  float line=b.passing?b.avoid:b.lane;
  float gap=float.MaxValue,speed=0;
  float range=Max(23,c.speed*1.45f+c.speed*c.speed/(racing?48:22));
  foreach(var o in traffic){
   if(o.ahead<=0||o.ahead>range||o.ahead>=gap||Abs(o.side-line)>o.radius+.15f)continue;
   gap=o.ahead;speed=o.speed;
  }
  // Sample solid scenery too. A roadside obstacle must not pin a car
  // forever just because there is no other moving vehicle ahead.
  for(float s=2;s<Min(gap,Min(60,range));s+=1.6f){
   V centre=Ahead(b,p,s,out var f);
   if(!Solid(centre+Right(f)*line))continue;
   gap=s;speed=0;break;
  }
  if(gap==float.MaxValue){
   // Do not jump straight back to racing acceleration before the rear
   // axle has cleared a nearby blocker or while merging after a pass.
   if(Abs(b.offset-line)>.16f||Abs(b.laneAngle)>.06f){
    foreach(var o in traffic){
     if(o.ahead< -5||o.ahead>30||o.speed>3||Abs(o.side-b.offset)>o.radius+1.15f)continue;
     b.limit=Min(b.limit,Max(4,(o.ahead-2)*.65f));
    }
    if(!b.passing)b.limit=Min(b.limit,12);
   }
   return;
  }
  float spacing=7.95f+(Abs(c.id)%6)*.15f;
  float braking=c.kind==1?9:racing?20:12;
  float room=Max(0,gap-spacing),leadSpeed=Max(0,speed);
  b.limit=Min(b.speed,Min(leadSpeed+room*1.24f,Sqrt(leadSpeed*leadSpeed+2*braking*room)));
  if(b.trip.bending||b.approach.node>=0&&!b.approach.inside&&b.approach.speedLimit<4)return;
  if(speed< -1||speed>(racing?b.speed*.89f:2.8f))return;
  if(b.passing&&gap>12&&b.clear+6<gap)return;
  // Find a merge slot beyond the entire stationary group. Extend the
  // distance until a full car fits, independent of packet/list ordering.
  float last=gap;
  for(bool extend=true;extend&&last<100;){
   extend=false;
   foreach(var o in traffic){
    if(o.ahead<=last||o.ahead>last+16||Abs(o.side-b.lane)>o.radius+.45f)continue;
    last=o.ahead;extend=true;
   }
  }
  if(last>=100)return;
  float length=last+7+Max(9,c.speed*1.25f);
  float seconds=TrafficPhysics.PassingTime(c.kind==1,c.speed,length,b.speed);
  float edge=b.road.width-1.2f;
  // Prefer the closest free strip on the same half of the road, then
  // consider the other half. Only competitors may attempt a dirt bypass.
  float choice=0,best=float.MaxValue;
  void Try(float candidate){
   float shift=Abs(candidate-b.offset);
   if(Abs(candidate-line)<2.8f)return;
   float cost=shift+.28f*Abs(candidate-b.lane)+(candidate*b.lane<0?2:0);
   if(cost>=best||!OpenLine(b,candidate,length,seconds))return;
   best=cost;choice=candidate;
  }
  foreach(int side in (ReadOnlySpan<int>)[-1,1]){
   Try(System.Math.Clamp(line+side*3.5f,-edge,edge));
   Try(side*edge);
   Try(side*b.road.width*.49f);
  }
  if(best==float.MaxValue&&racing){Try(b.road.width+1.6f);Try(-b.road.width-1.6f);}
  if(best==float.MaxValue)return;
  if(gap<7.35f&&c.speed<.5f&&CanBack(c,cars,p-Dir(c.yaw)*.1f))b.backUp=8.15f-gap;
  if(gap<6.45f&&b.backUp<=0)return;
  b.passing=true;b.avoid=choice;b.clear=last+6.3f;
  if(speed>1)b.clear+=speed*Min(seconds,4);
  b.limit=Min(b.speed,Max(3.6f,(gap-3)*.68f));
 }
}
