using static System.MathF;
using V=System.Numerics.Vector2;

sealed partial class Host {
 void Place(RRCar car,V pos){
  if(RRGrade.Near(pos.X,pos.Y)>=0){
   var dir=Dir(car.yaw);
   car.level=RRGrade.Floor(pos.X,pos.Y,dir.X,dir.Y,car.level);
  }else car.level=0;
  car.x=pos.X;car.z=pos.Y;
  if(car.id>0){var p=peers[car.id].p;p.x=pos.X;p.z=pos.Y;}
 }
 // Match Unity's three circles but allow a narrow margin for differences
 // between simulation steps. Moving out of an existing overlap is legal.
 static float Separation(V at,RRPoint o,out V normal){
  V d=at-Pos(o);
  if(o.h>0){
   V g=Dir(o.yaw),r=Right(g);
   d-=g*Math.Clamp(V.Dot(d,g),-o.h,o.h)+r*Math.Clamp(V.Dot(d,r),-o.w,o.w);
  }
  normal=Unit(d);
  return d.Length()-(o.h>0?0:o.w);
 }
 bool WallContact(V before,V point,V f,RRSpec spec,out V normal,out float axle,int level=0){
  normal=V.Zero;axle=0;
  float depth=.93f;
  foreach(var o in Obstacles(point)){
   if(!string.IsNullOrEmpty(o.kind))continue;
   if(o.level!=0&&RRGrade.Different(o.level,RRGrade.Floor(point.X,point.Y,f.X,f.Y,level)))continue;
   for(int k=-1;k<=1;k++){
    float ax=k*spec.wheelbase*.5f;
    float dist=Separation(point+f*ax,o,out var n);
    if(dist>=depth||V.Dot(point-before,n)>=0||Separation(before+f*ax,o,out _)<=dist)continue;
    depth=dist;normal=n;axle=ax;
   }
  }
  return normal!=V.Zero;
 }
 V SweepDriver(Peer driver,V from,V to){
  var car=driver.car;
  if(driver.shield>Now){Place(car,to);return to;}
  WakePath(from,to);
  // Test every accepted segment, including batched movement after TCP loss.
  int n=Math.Max(1,(int)Ceiling(V.Distance(from,to)/.6f));
  V prev=from,f=Dir(car.yaw);
  for(int k=1;k<=n;k++){
   V pt=V.Lerp(from,to,k/(float)n);
   if(WallContact(prev,pt,f,Specs(car),out var normal,out float axle,car.level)){
    Place(car,prev);
    float speed=Max(0,-V.Dot(normal,Velocity(car)));
    float loss=speed>=3.8f&&Now-driver.lastStatic>.45?TrafficPhysics.ImpactLoss(speed):0;
    if(loss>0){
     driver.lastStatic=Now;
     Stamp(car,normal,axle,Math.Clamp((speed-2)/32,0,1),Max(0,driver.p.hp-loss));
     Hurt(driver,loss,true);
    }
    if(driver.driving)ResolveDriver(driver,normal,speed*1.13f,speed,Now);
    return prev;
   }
   Place(car,pt);
   foreach(var a in peers.Values){
    if(a==driver||!a.driving||V.DistanceSquared(pt,Pos(a.car))>=36)continue;
    if(CrashFrom(car,a.car,Now,prev-Pos(a.car)))return Pos(car);
   }
   foreach(var b in ai){
    if(V.DistanceSquared(pt,Pos(b.car))>=36)continue;
    if(CrashFrom(car,b.car,Now,prev-Pos(b.car)))return Pos(car);
   }
   prev=pt;
  }
  return to;
 }
 V Velocity(RRCar c){
  if(c.id>0){
   V heading=peers[c.id].heading;
   return (heading.LengthSquared()>.5f?heading:Dir(c.yaw))*c.speed;
  }
  var bot=OwnerOf(c);
  return Dir(c.yaw)*(c.reverse?-c.speed:c.speed)+(bot?.slide??V.Zero);
 }
 bool Protected(RRCar c)=>c.id>0&&(peers[c.id].shield>Now||Waiting(peers[c.id]))||
    c.id<0&&c.race!=0&&games.TryGetValue(c.race,out var game)&&game.start>Now;
 void ResolveDriver(Peer user,V normal,float impulse,float closing,double t){
  var c=user.car;
  V result=Velocity(c)+normal*impulse;
  c.speed=Min(110,result.Length());user.heading=Unit(result);
  user.pendingImpulse+=normal*impulse;user.pendingTouch=true;
  if(closing>2||impulse>1.5f||t>=user.softDue)FlushContact(user,t,closing);
 }
 void FlushContact(Peer user,double t,float closing=0){
  V change=user.pendingImpulse;
  user.pendingTouch=false;user.pendingImpulse=V.Zero;user.softDue=t+.14;
  if(!user.driving)return;
  var c=user.car;
  float impulse=change.Length();V normal=Unit(change);
  if(impulse>.35f||closing>2){
   user.recoverUntil=t+.8;user.contactCap=Math.Clamp(c.speed+7,10,115);
  }
  // Discard old predicted positions in flight. The client immediately
  // applies this physical pose; only its visual offset is eased out.
  user.epoch++;user.lateCredit=0;user.credit=Max(2,Min(10,c.speed*.13f+1));user.lastMove=t;
  V settled=Velocity(c);
  user.Send(new(){op="hit",flag=true,epoch=user.epoch,hp=c.hp,x=normal.X,z=normal.Y,
    after=new(){x=settled.X,z=settled.Y},
    contactX=c.x,contactZ=c.z,impulse=impulse,speed=closing,wear=c.wear});
 }
 void Nudge(RRCar car,V step){
  V p=Pos(car),f=Dir(car.yaw);
  if(!WallContact(p,p+step,f,Specs(car),out var n,out _,car.level))Place(car,p+step);
  else{
   V slide=step-n*Min(0,V.Dot(n,step));
   if(!WallContact(p,p+slide,f,Specs(car),out _,out _,car.level))Place(car,p+slide);
  }
 }
 bool Crash(RRCar a,RRCar b,double t)=>CrashFrom(a,b,t,V.Zero);
 bool CrashFrom(RRCar a,RRCar b,double t,V previous,float oldA=float.NaN,float oldB=float.NaN,NetworkPose? display=null){
  if(a.parked||b.parked||!Collision(a,b))return false;
  V target=display is { } frame?new V(frame.x,frame.z):Pos(b);
  V delta=Pos(a)-target,f=Dir(a.yaw),g=Dir(display?.yaw??b.yaw);
  var sa=Specs(a);var sb=Specs(b);
  float depth=float.MaxValue,entered=-1;V normal=default;
  var oldF=float.IsNaN(oldA)||oldA==a.yaw?f:Dir(oldA);
  var oldG=float.IsNaN(oldB)||oldB==b.yaw?g:Dir(oldB);
  ReadOnlySpan<V> axes=[f,g,Right(f),Right(g)],prior=[oldF,oldG,Right(oldF),Right(oldG)];
  for(int i=0;i<axes.Length;i++){
   var axis=axes[i];
   float reach=Extent(f,sa.half,sa.width,axis)+Extent(g,sb.half,sb.width,axis);
   // Account for frame quantisation only when the two current boxes
   // have missed one another and a short, verified trail is available.
   if(display.HasValue)reach+=.14f;
   float gap=V.Dot(delta,axis),penetration=reach-Abs(gap);
   if(penetration<=0)return false;
   // The last separating plane crossed in this substep determines
   // the impact face. A fast head-on hit can already overlap farther
   // lengthwise than across the car by the end of the substep.
   // Rotating the original boxes to the final yaw before testing can
   // eliminate the last few millimetres of free space and lose the face.
   V before=prior[i];
   float startGap=V.Dot(previous,before);
   float space=Abs(startGap)-Extent(oldF,sa.half,sa.width,before)-Extent(oldG,sb.half,sb.width,before);
   if(space>=0){
    float side=startGap<0?-1:1;
    float entry=space/(space+(reach-side*gap));
    if(entry>entered){
     entered=entry;normal=side*axis;depth=reach-side*gap;
    }
   }else if(entered<0&&penetration<depth){
    // Initially overlapping or already in sustained contact.
    depth=penetration;normal=gap<0?-axis:axis;
   }
  }
  if(display.HasValue&&depth>1.75f)return false;
  bool shieldA=Protected(a),shieldB=Protected(b);
  if(shieldA&&shieldB)return false;
  V va=Velocity(a),vb=Velocity(b);
  float speed=Max(0,V.Dot(vb-va,normal));
  bool deadA=a.hp<=0,deadB=b.hp<=0;
  float share=shieldA?0:shieldB?1:deadA==deadB?.5f:deadA?.64f:.36f;
  V start=Pos(a),other=Pos(b);
  if(display.HasValue){
   // A historical contact can apply an impulse at the current poses.
   // Never pull the other car back to its previous position.
   if(speed<=1||impacts.GetValueOrDefault((Math.Min(a.id,b.id),Math.Max(a.id,b.id)))>t)return false;
  }else{
  V push=normal*(depth+.045f);
  if(!shieldA)Nudge(a,push*share);
  if(!shieldB)Nudge(b,-push*(1-share));
  // If a car is pinned by a wall, give the free car the unspent offset.
  float remainder=depth+.02f-V.Dot(Pos(a)-start-Pos(b)+other,normal);
  if(remainder>.01f){
   if(!shieldA&&Pos(a)!=start)Nudge(a,normal*remainder);
   else if(!shieldB)Nudge(b,-normal*remainder);
  }
  }
  var key=(Math.Min(a.id,b.id),Math.Max(a.id,b.id));
  bool fresh=speed>2&&impacts.GetValueOrDefault(key)<=t;
  if(fresh||impacts.ContainsKey(key))impacts[key]=t+.55;
  bool hurt=a.kind!=0||b.kind!=0||(a.race==0&&b.race==0?cfg.damageFree:a.race==b.race?cfg.damageSame:a.race==0||b.race==0?cfg.damageMixed:cfg.damageCross);
  float frontA=-V.Dot(f,normal),frontB=V.Dot(g,normal);
  bool head=V.Dot(f,g)<-.68f&&frontA>.43f&&frontB>.43f;
  bool ram=!deadA&&!deadB&&!head&&a.kind!=1&&b.kind!=1&&a.race!=0&&a.race==b.race&&
    games.TryGetValue(a.race,out var match)&&match.rules.allowRamming;
  bool noseA=frontA>.56f&&V.Dot(va,f)>2.4f,noseB=frontB>.56f&&V.Dot(vb,g)>2.4f;
  float shoveA=-V.Dot(va,normal),shoveB=V.Dot(vb,normal);
  bool strikeA=ram&&!noseB&&(noseA||Abs(frontA)<.71f&&shoveA>Max(1.05f,shoveB));
  bool strikeB=ram&&!noseA&&(noseB||Abs(frontB)<.71f&&shoveB>Max(1.05f,shoveA));
  void Hit(RRCar c,V n,V velocity,bool protectedOther,bool strike,bool dead){
   float loss=0;
   if((hurt||protectedOther)&&!strike&&fresh&&!dead){
    loss=c.id>0?TrafficPhysics.ImpactLoss(speed):Min(1,(.1f+speed*.022f)*(c.kind==1?1.28f:1));
    if(head)loss+=Math.Clamp((speed-34)/36,0,1)*.64f;
    var direction=Dir(c.yaw);
    float half=Specs(c).wheelbase*.5f;
    float axle=Math.Clamp(V.Dot(c==a?-delta:delta,direction),-half,half);
    if(traceField)TraceDamage(c,head?"head":(c==a?deadB:deadA)?"wreck":"vehicle",speed,Max(0,c.hp-loss),c==a?b.id:a.id);
    Stamp(c,n,axle,Math.Clamp((speed-2)/32,0,1),Max(0,c.hp-loss));
   }
   float approach=Max(0,-V.Dot(velocity,n));
   float impulse=RRTouch.Kick(speed,approach,protectedOther,head);
   if(c.id>0){
    var user=peers[c.id];
    if(loss>0)Hurt(user,loss,true);
    if(!user.driving)return;
    // A resting pair may be constrained by the same wall for several
    // solver passes. A zero impulse and no displacement need no epoch.
    if(impulse>.0001f||loss>0||V.DistanceSquared(Pos(c),c==a?start:other)>.000001f)
     ResolveDriver(user,n,impulse,fresh?speed:0,t);
   }else{
    var bot=OwnerOf(c);
    c.hp=Max(0,c.hp-loss);
    if(c.hp<=0){
     WriteOff(bot,t);
     V motion=velocity*(dead?1:.52f)+n*(impulse*(speed<2.5f?1:.5f));
     if(speed<2.5f)bot.pressure=.09f;
     bot.slide=Unit(motion)*Min(motion.Length(),15.5f);
     bot.tumble=Math.Clamp(bot.tumble+V.Dot(Right(c==a?delta:-delta),n)*impulse*2.5f,-72,72);
     return;
    }
    V result=velocity+n*impulse;
    var heading=Dir(c.yaw);
    c.speed=Math.Clamp(V.Dot(result,heading),0,bot.speed);
    V slide=result-heading*c.speed;
    bot.slide=Unit(slide)*Min(slide.Length(),c.kind==1?8:12);
    bot.planIn=0;
   }
  }
  if(!shieldA)Hit(a,normal,va,shieldB,strikeA,deadA);
  if(!shieldB)Hit(b,-normal,vb,shieldA,strikeB,deadB);
  if(fresh&&(a.id>0||b.id>0))
   Log($"contact #{a.id} kind={a.kind} #{b.id} kind={b.kind} closing={speed:F1} hp={a.hp:F2}/{b.hp:F2} x={a.x:F1} z={a.z:F1}");
  return true;
 }
}
