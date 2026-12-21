using static System.MathF;
using V=System.Numerics.Vector2;

sealed partial class Host {
 // Keep both the committed profile and the public car at the resolved position.
 void Place(RRCar car,V pos){
  car.x=pos.X;car.z=pos.Y;
  if(car.id>0){var p=peers[car.id].p;p.x=pos.X;p.z=pos.Y;}
 }
 V SweepDriver(Peer driver,V from,V to){
  var car=driver.car;
  if(driver.shield>Now){Place(car,to);return to;}
  // Test each accepted segment, including the case where several packets
  // arrive between ticks. A fast car cannot jump an entire vehicle width.
  int n=Math.Max(1,(int)Ceiling(V.Distance(from,to)/.85f));
  for(int k=1;k<=n;k++){
   V pt=V.Lerp(from,to,k/(float)n);Place(car,pt);
   foreach(var other in Cars()){
    if(other==car||V.DistanceSquared(pt,Pos(other))>=26)continue;
    if(Crash(car,other,Now))return Pos(car);
   }
  }
  return to;
 }
 V Velocity(RRCar c){
  if(c.id>0){
   V heading=peers[c.id].heading;
   return (heading.LengthSquared()>.5f?heading:Dir(c.yaw))*c.speed;
  }
  return Dir(c.yaw)*c.speed+ai.First(x=>x.car==c).slide;
 }
 bool Protected(RRCar c)=>c.id>0&&(peers[c.id].shield>Now||Waiting(peers[c.id]))||c.id<0&&c.race!=0&&games[c.race].start>Now;
 bool Crash(RRCar a,RRCar b,double t){
  if(a.parked||b.parked||!Collision(a,b))return false;
  V delta=Pos(a)-Pos(b),f=Dir(a.yaw),g=Dir(b.yaw);
  float depth=float.MaxValue;V normal=default;
  // Separating axis of the two oriented footprints, including side contacts.
  foreach(V axis in (ReadOnlySpan<V>)[f,g,Right(f),Right(g)]){
   float reach=2.16f*(Abs(V.Dot(axis,f))+Abs(V.Dot(axis,g)))+.96f*(Abs(V.Dot(axis,Right(f)))+Abs(V.Dot(axis,Right(g))));
   float gap=V.Dot(delta,axis),penetration=reach-Abs(gap);
   if(penetration<=0)return false;
   if(penetration<depth){depth=penetration;normal=gap<0?-axis:axis;}
  }
  bool shieldA=Protected(a),shieldB=Protected(b);
  if(shieldA&&shieldB)return false;
  V va=Velocity(a),vb=Velocity(b);
  float speed=Max(0,V.Dot(vb-va,normal));
  float share=shieldA?0:shieldB?1:.5f;
  Place(a,Pos(a)+normal*((depth+.056f)*share));
  Place(b,Pos(b)-normal*((depth+.056f)*(1-share)));
  // Only damage has a cooldown. Positions and velocity must be resolved
  // again on every contact, even if a car is still pressing the throttle.
  var key=(Math.Min(a.id,b.id),Math.Max(a.id,b.id));
  bool fresh=speed>2&&impacts.GetValueOrDefault(key)<=t;
  if(fresh)impacts[key]=t+.55;
  bool hurt=a.kind!=0||b.kind!=0||(a.race==0&&b.race==0?cfg.damageFree:a.race==b.race?cfg.damageSame:a.race==0||b.race==0?cfg.damageMixed:cfg.damageCross);
  bool ram=a.kind!=1&&b.kind!=1&&V.Dot(f,g)>-.68f&&a.race!=0&&a.race==b.race&&games[a.race].rules.allowRamming;
  void Hit(RRCar c,V n,V velocity,bool protectedOther){
   bool attacker=ram&&V.Dot(Dir(c.yaw),n)<-.6f&&c.speed>3;
   float loss=(hurt||protectedOther)&&!attacker&&fresh?System.Math.Clamp(speed*.009f,.035f,.45f):0;
   float approach=Max(0,-V.Dot(velocity,n));
   float impulse=Min(Max(0,speed),Max(speed*(protectedOther?1.04f:.62f),approach*.86f));
   if(c.id>0){
    var user=peers[c.id];
    if(loss>0)Hurt(user,loss,true);
    if(!user.driving)return;
    V result=velocity+n*impulse;
    c.speed=result.Length();user.heading=Unit(result);
    // Reject movement still in flight from before the impact.
    user.epoch++;user.credit=2;user.lastMove=t;
    user.Send(new(){op="hit",flag=true,epoch=user.epoch,hp=c.hp,x=n.X,z=n.Y,
      contactX=c.x,contactZ=c.z,impulse=impulse,speed=fresh?speed:0});
   }else{
    var bot=ai.First(x=>x.car==c);
    c.hp=Max(0,c.hp-loss);
    V result=velocity+n*impulse;
    var heading=Dir(c.yaw);
    c.speed=c.hp>0?System.Math.Clamp(V.Dot(result,heading),0,bot.speed):0;
    V slide=result-heading*c.speed;
    bot.slide=Unit(slide)*Min(slide.Length(),12);
   }
  }
  if(!shieldA)Hit(a,normal,va,shieldB);
  if(!shieldB)Hit(b,-normal,vb,shieldA);
  if(fresh&&(a.id>0||b.id>0))
   Log($"contact #{a.id} kind={a.kind} #{b.id} kind={b.kind} closing={speed:F1} hp={a.hp:F2}/{b.hp:F2} x={a.x:F1} z={a.z:F1}");
  return true;
 }
}
