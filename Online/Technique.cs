using static System.MathF;
using V=System.Numerics.Vector2;

sealed partial class Host {
 sealed class Technique {
  public float fuel=1,burst,delay,extra;
  public double think,attackUntil;
  public RRCar target;
  public bool dirt;
  public TireMotion motion;
 }
 // Only moving competitors in this race are eligible. A stationary
 // civilian, a wreck or a player from another race always stays a blocker.
 void PickOpponent(Bot b,RRCar[] cars,V p,V along,double t){
  var c=b.car;var s=b.skill;
  // A time trial rewards beating the clock at any position. Don't
  // give up the racing line to seek contact. Physical hits, overtaking,
  // Nitro and the host's collision rules still apply as usual.
  if(c.race==0||b.road.deadline>0||!games.TryGetValue(c.race,out var game)||!game.rules.allowRamming||game.rules.botDifficulty==0){
   s.target=null;return;
  }
  int level=game.rules.botDifficulty;bool hard=level==2;
  if(s.target!=null&&(s.target.race!=c.race||s.target.hp<=0||s.target.speed<3||t>s.attackUntil||
   V.DistanceSquared(p,Pos(s.target))>22*22||s.target.parked||b.passing))s.target=null;
  if(t<s.think||s.target!=null||t-game.start<(hard?2.6:4))return;
  s.think=t+(hard?.56f:1.3f)+(b.trip.Roll()%1000)*.001*(hard?.94:1.7);
  if(c.speed<6||b.passing||b.slide.LengthSquared()>1||!hard&&b.trip.Roll()%100>=30)return;
  // Leave a braking zone before an apex. Even a perfect hit
  // can't be recovered if the target is already turning across us.
  if(Abs(Turn(Yaw(DirectionAt(b,Math.Clamp(c.speed*1.18f,19,64))),Yaw(along)))>14)return;
  float best=float.MaxValue;
  foreach(var other in Neighbours(cars,p,23)){
   if(other==c||other.parked||other.race!=c.race||other.hp<=0||other.kind==1||other.speed<3||
     V.Dot(Dir(other.yaw),along)<.67f||!Collision(c,other))continue;
   V delta=Pos(other)-p;float side=Abs(V.Dot(delta,Right(along))),ahead=V.Dot(delta,along);
   if(side>8.5f||ahead<(hard?-4.4f:-1.5f)||ahead>(hard?15:12))continue;
   if(other.id<0&&(!hard||t-game.start<8||ahead<-.75f||other.speed>c.speed+1))continue;
   float cost=delta.LengthSquared()+(other.id<0?180:0);
   if(cost>=best)continue;
   best=cost;s.target=other;
  }
  if(s.target!=null){s.attackUntil=t+(hard?1.32:1.16);s.think=t+(hard?3.3:6.5);}
 }
 void TechniqueStep(Bot b,V along,V p,float dt,double t,ref float goal,ref float wanted){
  var c=b.car;var skill=b.skill;
  if(c.race==0||!games.TryGetValue(c.race,out var match)){
   c.boost=false;c.drift=0;skill.target=null;return;
  }
  float corner=Turn(Yaw(DirectionAt(b,36)),Yaw(along));
  float speed=b.speed;
  if(match.rules.botDifficulty==2){
   bool aligned=skill.target==null&&!b.passing&&Abs(b.laneAngle)<.055f;
   TrafficPhysics.Expert(dt,c.speed,corner,c.model,(float)(t-match.start),b.trip.road.length-b.trip.metres,
    aligned,b.slide.LengthSquared()>1,match.rules.allowNitro,ref c.drift,ref skill.fuel,ref skill.burst,ref skill.delay,ref skill.extra);
   c.boost=skill.burst>0;
   if(wanted>=speed-.01f)wanted+=skill.extra;
   speed+=skill.extra;
  }
  wanted=Min(wanted,speed*(1-.31f*Math.Clamp((Abs(corner)-9)/27,0,1)));
  var opponent=skill.target;
  if(opponent==null||Abs(corner)>18||b.passing||t>skill.attackUntil||opponent.hp<=0||opponent.race!=c.race)return;
  var delta=Pos(opponent)-p;
  float side=V.Dot(delta,Right(along)),gap=V.Dot(delta,along);
  float predict=match.rules.botDifficulty==2?Math.Clamp(V.Dot(Velocity(opponent),Right(along))*.24f,-1.7f,1.7f):0;
  float limit=b.Breadth-Specs(c).width-.15f;
  goal=Math.Clamp(b.offset+side+predict,-limit,limit);
  if(wanted>=b.speed-.01f){
   float close=gap>4.1f?Math.Clamp((gap-3.1f)/Max(.24f,(Abs(side)-1.45f)/7.7f),4,13):gap< -2?-3.2f:2.7f;
   wanted=Math.Clamp(opponent.speed+close,Max(8,b.speed*.69f),b.speed+12);
  }
 }
 static V DirectionAt(Bot b,float distance){
  Ahead(b,distance,out var f,out _);return f;
 }
 V DirtStep(Bot b,V p,float dt,float goal,float wanted,out float yaw){
  var c=b.car;var s=b.skill;var spec=Specs(c);
  ref var motion=ref s.motion;
  if(!s.dirt)motion=new TireMotion{angle=c.yaw,vel=Dir(c.yaw)*c.speed};
  else if(motion.vel.LengthSquared()>c.speed*c.speed)motion.vel=Unit(motion.vel)*c.speed;
  s.dirt=true;
  V f=Dir(motion.angle),r=Right(f);
  float forward=V.Dot(f,motion.vel),lateral=V.Dot(r,motion.vel);
  float lead=Math.Clamp(5+c.speed*.41f,6,21);
  V aim=Ahead(b,lead,out var tangent,out var h1)+Right(tangent)*goal-p;
  Ahead(b,0,out _,out var h0);
  float turn=Math.Clamp((Turn(Yaw(aim),motion.angle)-motion.spin*.15f)/23,-1,1);
  float gas=forward>wanted+1?-1:forward>wanted||wanted<.01f?0:1;
  float grade=Math.Clamp((h0-h1)/lead,-.5f,.5f);
  motion.Step(dt,gas,turn,false,true,grade,f,r,ref forward,ref lateral,
   spec.accel,spec.brake,spec.speed,spec.handling,1-c.hp,0,0,c.boost,cfg.weather);
  c.speed=motion.vel.Length();yaw=motion.angle;
  c.steering=motion.steer*24;
  b.laneAngle=Math.Clamp(Turn(Yaw(motion.vel),Yaw(tangent))*PI/180,-.8f,.8f);
  return p+motion.vel*dt;
 }
}
