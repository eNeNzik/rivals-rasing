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
  // A normal course uses the same ordered, height-aware swept gates
  // for people and AI. Shoulder excursions may not skip a checkpoint.
  if(b.course!=0&&b.road.gates is {Length:>1}&&!b.AllGates){
   if(b.priorRacePose is V from&&ThroughGate(b.car,b.road,b.checkpoint,from,p))b.checkpoint++;
   b.priorRacePose=p;
  }
  for(int count=0;count<12;count++){
   var road=b.road;var edge=Point(road,b.index);
   V segment=edge-Point(road,b.index-b.sign);
   // Pass a plane across the road, even while overtaking far from the centre.
   if(segment.LengthSquared()>.001f&&V.Dot(p-edge,Unit(segment))<-.25f)return;
   int next=b.index+b.sign;
   if(next>=0&&next<road.x.Length){b.index=next;continue;}
   if(b.trip.bending){LeaveCorner(b);return;}
   if(b.car.race!=0||b.finishing){
    if(!b.finishing&&b.AllGates&&games.TryGetValue(b.car.race,out var game))game.finished++;
    // A race can finish midway down a public road. Transfer by actual
    // position and heading so a loop cannot silently repeat forever.
    FreeDrive(b);
    return;
   }
   if(outlets.TryGetValue((road,b.sign),out var outlet)){
    b.road=outlet.path;b.index=outlet.index;b.sign=outlet.sign;
   }else{
    b.sign=-b.sign;b.index+=b.sign;
   }
   b.lane=b.Breadth*.49f;b.passing=false;b.planIn=0;
   if(road==b.road&&b.trip.road!=null){b.trip.metres=b.trip.road.Project(b.index,b.sign,p);SelectBranch(b);}
   return;
  }
 }
 static float Turn(float target,float actual)=>(float)System.Math.IEEERemainder(target-actual,360);
 static bool SolidAt(V q,IEnumerable<RRPoint> objects){
  foreach(var o in objects)if(string.IsNullOrEmpty(o.kind)&&Touches(q,o,1.02f))return true;
  return false;
 }
 bool Solid(V q)=>SolidAt(q,Obstacles(q));
 // The final passing lane may already be clear while the front overhang
 // still sweeps through a wreck. Follow the steering arc for the first few
 // metres using the real wheelbase, then brake before a tight contact.
 void WreckTurn(Bot b,V p,V axis,float goal,RRSpec spec,ref float wanted){
  if(b.car.race!=0||!b.passing||b.car.speed>8||b.clear<0)return;
  V heading=Dir(b.car.yaw);
  float maxRate=Tan(.69f)*180/(PI*spec.wheelbase);
  float limit=b.response.pullOutUntil>b.response.now?1.21f:.82f;
  float delta=Math.Clamp(Atan2(goal-b.offset,2.45f),-limit,limit);
  float angle=Turn(Yaw(axis)+delta*(180/PI),b.car.yaw);
  foreach(var o in traffic){
   if(!o.wreck||V.DistanceSquared(p,o.pos)>11*11||V.Dot(o.pos-p,heading)<0)continue;
   for(float s=.26f;s<=4.21f;s+=.26f){
    float t=Math.Clamp(angle,-maxRate*s,maxRate*s);
    var future=p+Dir(b.car.yaw+t*.5f)*s;
    if(!BoxesMeet(future-o.pos,Dir(b.car.yaw+t),spec.half+.174f,spec.width+.121f,o.front,o.size.half,o.size.width))continue;
    wanted=Min(wanted,Max(1.26f,(s-.45f)*1.06f));
    break;
   }
  }
 }
 void DriveBot(Bot b,RRCar[] cars,float dt,double t){
  RRCar c=b.car;V p=Pos(c);
  if(t<b.start)return;
  if(c.hp<=0){if(!b.Resting)CoastWreck(b,dt,t);return;}
  V drift=b.slide*dt;b.slide*=Max(0,1-3.8f*dt);
  Navigate(b,p);
  ObserveDelay(b,dt,t);
  bool racing=c.race!=0,civil=c.kind==1;
  V centre=Ahead(b,p,0,out var along);
  float lateral=V.Dot(p-centre,Right(along));
  b.offset=lateral;
  if(ReverseStep(b,cars,dt,t))return;
  bool pullOut=b.response.pullOutUntil>t;
  b.planIn-=dt;
  if(b.planIn<=0){
   if(racing)PickOpponent(b,cars,p,along,t);
   PlanLane(b,cars,p,along);
   WreckTurn(b,p,along,b.avoid,Specs(c),ref b.limit);
   MergeSpacing(b,along);
   EscapeHeadOn(b,along);
   if(racing)SeparatePack(b,cars,p,along);
   Deadlock(b,cars);
   b.response.service=b.lane;
   SeekService(b,ref b.response.service,ref b.limit);
   if(!racing&&!civil&&b.origin!=0&&!b.trip.bending&&!b.passing)
    MergeFromGrid(b,along,ref b.response.service);
   b.planIn=racing?.055f:.10f;
  }
  float goal=b.response.evade>0?b.response.evadeTarget:b.passing?b.avoid:b.response.service;
  float wanted=Min(Min(b.limit,b.speed),b.approach.speedLimit);
  if(pullOut)wanted=b.passing?Min(wanted,3.4f):0;
  TechniqueStep(b,along,p,dt,t,ref goal,ref wanted);
  if(!civil&&!racing&&b.response.looseUntil>t)wanted=Min(wanted,3.6f);
  var spec=Specs(c);
  float wear=1-Math.Clamp(c.hp/(civil?.51f:1),0,1);
  wanted=Min(wanted,(racing?Max(spec.speed,b.speed):b.speed)*(1-.17f*wear)+(c.boost?9:0));
  var j=b.trip;
  if(j.next!=null)wanted=Min(wanted,Sqrt(j.cornerLimit*j.cornerLimit+11*Max(0,j.remaining)));
  // Look around the bend before entering it. Average several metres of
  // centreline so a segment boundary cannot yank the steering wheel.
  float lead=System.Math.Clamp(5+c.speed*.61f,6,30);
  Ahead(b,p,lead,out var tangent);
  float bend=Abs(Turn(Yaw(tangent),Yaw(along)))*PI/180;
  if(bend>.025f)wanted=Min(wanted,Max(4,Sqrt(lead*(racing?15:civil?6.5f:8.4f)/bend)));
  V axis=Unit(Ahead(b,p,j.bending?.8f:2+c.speed*.18f,out _)-centre);
  if(racing&&b.road.pace is {Length:>0} limits){
   int k=System.Math.Clamp(b.index,1,limits.Length-1);
   float t0=j.road.distance[k-1],t1=j.road.distance[k];
   float mix=Math.Clamp((j.metres-t0)/Max(.001f,t1-t0),0,1);
   wanted=Min(wanted,limits[k-1]+(limits[k]-limits[k-1])*mix);
  }
  float error=Turn(Yaw(axis),c.yaw);
  if(Abs(error)>50)wanted=Min(wanted,4.1f);
  c.braking=wanted<c.speed-.6f;
  float yaw;V next;
  bool unsealed=b.road.gravel||b.road.loose!=null&&b.index>=0&&b.index<b.road.loose.Length&&b.road.loose[b.index]!=0;
  if(racing&&(Abs(lateral)>b.Breadth+.45f||unsealed)){
   next=DirtStep(b,p,dt,goal,wanted,out yaw);
  }else{
   b.skill.dirt=false;
   if(Abs(lateral)>b.Breadth)wanted=Min(wanted,b.speed*.58f);
   if(unsealed)wanted=Min(wanted,b.speed*.79f);
   c.speed=TrafficPhysics.AdvanceSpeed(c.speed,wanted,civil,racing,dt*(unsealed?.78f:1)*(wanted>c.speed?1-.18f*wear:1));

   float offset=lateral;
   float forward=TrafficPhysics.Steer(ref offset,ref b.laneAngle,goal,c.speed,dt,civil,b.passing,
     !b.passing&&Abs(goal-lateral)>1,racing&&b.passing);
   V travel=axis*forward+Right(axis)*(offset-lateral);
   // Steer out of the pocket at walking speed. Do not try to align
   // with the road first when still facing a stationary obstacle.
   if(pullOut&&b.passing&&Abs(goal-lateral)>3.5f){
    float arc=Math.Clamp(Atan2(goal-lateral,2.45f),-1.21f,1.21f);
    travel=axis*Cos(arc)+Right(axis)*Sin(arc);
   }
   yaw=c.yaw;
   if(c.speed>.001f){
    float wheelbase=spec.wheelbase;
    float cap=Min(TrafficPhysics.YawRate(civil),c.speed*Tan(.69f)*180/(PI*wheelbase))*dt;
    float delta=Turn(Yaw(travel),yaw);
    yaw+=System.Math.Clamp(delta*(1-Exp(-38*dt)),-cap,cap);
   }
   // Integrate in the direction of the body, including on sharp bends.
   // Only an actual collision can impart sideways motion.
   c.steering=c.speed<.1f?0:Math.Clamp(Atan(Specs(c).wheelbase*(yaw-c.yaw)*PI/(180*dt*c.speed))*180/PI,-38,38);
   next=p+Dir((c.yaw+yaw)*.5f)*(c.speed*dt);
  }
  next+=drift;
  if(WallContact(p,next,Dir(yaw),spec,out var n,out float axle,c.level)){
   // Resolve only the component into the rail. Killing the tangential
   // velocity every step used to pin cars to curved roadside barriers.
   var step=next-p;
   float into=Max(0,-V.Dot(step,n)),impact=into/dt;
   if(impact>=3.8f&&t-b.lastWall>.45){
    b.lastWall=t;c.hp=Max(0,c.hp-TrafficPhysics.ImpactLoss(impact));
    if(traceField)TraceDamage(c,"wall",impact,c.hp);
    Stamp(c,n,axle,Math.Clamp((impact-2)/32,0,1),c.hp);
   }
   b.skill.dirt=false;b.skill.target=null;
   b.passing=false;b.response.reservation.Release();b.clear=0;b.planIn=0;
   b.slide-=n*Min(0,V.Dot(n,b.slide));
   V glide=step+n*into;
   if(c.hp<=0){b.slide=Unit(glide)*Min(15.5f,glide.Length()/dt*.52f);WriteOff(b,t);return;}
   float remaining=glide.Length();
   if(remaining>step.Length()*.45f&&remaining>.0005f){
    V rail=glide/remaining;
    float trim=Min(1.55f,remaining*13.6f);
    yaw=c.yaw+Math.Clamp(Turn(Yaw(rail),c.yaw),-trim,trim);
    next=p+glide*Max(.65f,1-1.35f*dt)+n*Min(.085f,remaining*.24f);
    if(!WallContact(p,next,Dir(yaw),spec,out _,out _,c.level)){
     c.speed=Min(c.speed,remaining/dt);c.yaw=yaw;b.stuck=0;b.laneAngle=0;
     Props(p,next,c,t);Place(c,next);return;
    }
   }
   b.stuck+=dt;c.speed=0;
   if(b.stuck>.35f){OrderReverse(b,cars,3.5f);b.stuck=0;}
   return;
  }
  b.stuck=0;c.yaw=yaw;
  if(b.passing)b.clear-=V.Dot(next-p,along);
  Props(p,next,c,t);Place(c,next);
  if(c.hp>0&&c.hp<(civil?.51f:1)&&(!racing||games.TryGetValue(c.race,out var match)&&match.rules.allowRepair)&&EnteredStation(p,next)){
   c.hp=civil?.51f:1;c.wear=null;
  }
 }
}
