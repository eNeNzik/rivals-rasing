using static System.MathF;
using System.Numerics;
using V=System.Numerics.Vector2;
sealed partial class Host {
 static V Pos(RRPoint p)=>new(p.x,p.z);
 static V Pos(RRCar p)=>new(p.x,p.z);
 static V Point(RRPath r,int i)=>new(r.x[i],r.z[i]);
 static V Dir(float yaw)=>new(Sin(yaw*PI/180),Cos(yaw*PI/180));
 static V Right(V f)=>new(f.Y,-f.X);
 static V Unit(V f)=>f.LengthSquared()<.00001f?V.UnitY:V.Normalize(f);
 static float Yaw(V f)=>Atan2(f.X,f.Y)*180/PI;
 static long Millis=>DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
 static float Cool(Peer a)=>Math.Clamp((a.p.cooldown-Millis)/1000f,0,5);
 bool Allowed(Peer a,V p){
  int zone=p.X>6800?2:p.X>3510||Abs(p.Y)>2100?1:0;
  return zone==0||(Mask(a)&1)!=0&&(zone==1||(Mask(a)&6)==6);
 }
 void Jump(Peer a,float x,float z,float yaw,string reason){
  var p=a.p;a.hold=-1;a.epoch++;a.lastMove=Now;a.credit=2;a.lateCredit=0;
  var floorDir=Dir(yaw);
  a.car.level=RRGrade.Floor(x,z,floorDir.X,floorDir.Y,reason=="correction"?a.car.level:0);
  p.x=a.car.x=x;p.z=a.car.z=z;p.yaw=a.car.yaw=yaw;a.car.speed=0;a.car.hp=p.hp;
  p.onRoad=a.driving;a.car.wear=p.wear;
  a.car.reverse=a.car.braking=a.car.boost=false;a.car.drift=a.car.steering=0;
  a.recoverUntil=a.boostUntil=0;
  a.lastInput=Now;a.pendingTouch=false;a.pendingImpulse=V.Zero;a.softDue=0;
  if(reason!="correction"){a.retryCourse=0;a.healthEpoch=a.epoch;a.car.warp++;a.nextSurvey=0;}
  if(reason!="correction"||Now-a.lastCorrectionLog>2){
   Log($"jump #{p.id} reason={reason} x={x:F1} z={z:F1}");
   if(reason=="correction")a.lastCorrectionLog=Now;
  }
  a.Send(new(){op="jump",tier=a.car.level,k=reason=="grid"?GridStripe(a.car.race):0,epoch=a.epoch,x=x,z=z,yaw=yaw,hp=p.hp,cool=Cool(a),nos=p.nos,home=p.home,
    amount=p.cash,n=p.car,wear=p.wear,text=reason,level=p.level,v=p.paint,race=a.car.race});
 }
 void ResetRoad(Peer a){
  V at=Pos(a.car),forward=Dir(a.car.yaw);
  float best=float.MaxValue;V choice=default,dir=default;
  foreach(var r in world.roads)for(int j=1;j<r.x.Length;j++){
   var p=Point(r,j-1);var segment=Point(r,j)-p;
   var f=Unit(segment);float len=segment.Length();
   var t=Math.Clamp(V.Dot(at-p,f),0,len);
   V mid=p+f*t;
   if(V.DistanceSquared(mid,at)>=best)continue;
   if(a.car.level!=0&&RRGrade.Different(a.car.level,RRGrade.Floor(mid.X,mid.Y,f.X,f.Y)))continue;
   if(V.Dot(forward,f)<0)f=-f;
   for(int k=-3;k<=3;k++){
    V q=mid+Right(f)*(k*r.width*.22f);
    float cost=V.DistanceSquared(at,q);
    if(cost>=best||!Allowed(a,q)||FallenAt(q,f,2.7f,1.1f)||Cars().Any(c=>c!=a.car&&!RRGrade.Different(a.car.level,c.level)&&V.DistanceSquared(Pos(c),q)<36)||Obstacles(q).Any(o=>!RRGrade.Different(a.car.level,o.level)&&!broken.ContainsKey(o.id)&&Touches(q,o,2.5f)))continue;
    best=cost;choice=q;dir=f;
   }
  }
  if(best==float.MaxValue){a.Tell("NO FREE ROAD");return;}
  a.p.cooldown=Millis+5000;Jump(a,choice.X,choice.Y,Yaw(dir),"reset");Persist(a);
 }
 void Handle(Peer a,RRPacket m){
  var p=a.p;
  if(m.op=="ping"){a.car.ms=Math.Clamp(m.n,0,9999);a.Send(new(){op="pong",seq=m.seq});return;}
  if(a.leaveBy>0)return;
  if(m.op=="chat"||m.op=="team"||m.op=="admin"||m.op=="friend"){Social(a,m);return;}
  if(!a.driving){
   if(m.op=="shop"&&!Local)Purchase(a,m);
   if(m.op!="drive"||m.home<0||m.home>=world.garages.Length||
      !Allowed(a,Pos(world.garages[m.home]))||!Allowed(a,Pos(world.exits[m.home]))||
      m.n<0||m.n>=world.racers.Length||!Local&&(p.garage.owned&(1<<m.n))==0)return;
   p.car=p.garage.car=a.car.model=m.n;p.home=m.home;
   p.level=Local?Math.Clamp(m.level,0,5):(p.garage.tune[p.car]>>6)&7;
   p.paint=a.car.paint=Local?m.v:p.garage.paint[p.car];
   a.car.parked=false;a.driving=true;a.shield=Now+3.6;
   V spawn=Pos(world.garages[p.home]),f=Unit(Pos(world.exits[p.home])-spawn);
   Jump(a,spawn.X,spawn.Y,Yaw(f),"drive");return;
  }
  // Contact acknowledgement advances the physics epoch while a command
  // is in flight. A withdrawal belongs to this grid, not to a pose.
  if(m.op=="cancel"){
   if(a.car.race!=0&&m.epoch>=a.entryEpoch&&m.epoch<=a.epoch)Cancel(a,true);
   return;
  }
  // A hit can cross an in-flight garage request. Never bank at a
  // stale pose, but explicitly release the client from its waiting UI.
  // A touch changes the movement epoch without invalidating a key
  // press from this trip. Neither type of request supplies a pose.
  // Create/Join use current conditions. A reset still checks sequence,
  // elapsed server time and cooldown, and picks the current free road.
  // A respawn, drive, resume or grid placement invalidates old intent.
  bool sameTrip=m.epoch>=a.healthEpoch&&m.epoch<=a.epoch&&
    m.op is "create" or "inviteStart" or "inviteAbort" or "join" or "begin" or "end" or "abort";
  if(m.epoch!=a.epoch&&!sameTrip){
   if(m.op=="depot")a.Send(new(){op="depotDenied"});
   if(m.op=="begin")a.Send(new(){op="reset",cool=Cool(a)});
   if(m.op=="abort"&&m.seq==a.holdId)a.hold=-1;
   if(m.op=="wreck"&&m.epoch>=a.healthEpoch&&m.epoch<a.epoch)Hurt(a,1);
   return;
  }
  if(m.op=="move"||m.op=="touch"&&!cfg.serverCollisionCheck){Move(a,m);return;}
  if(m.op=="wreck"){Hurt(a,1);return;}
  if(a.shield>Now||Waiting(a)){
   if(m.op=="depot")a.Send(new(){op="depotDenied"});
   return;
  }
  switch(m.op){
   case "begin":
    if(Cool(a)<=0&&m.seq>a.holdId){a.hold=Now;a.holdId=m.seq;}
    else a.Send(new(){op="reset",cool=Cool(a)});
    break;
   case "abort": if(m.seq==a.holdId)a.hold=-1;break;
   case "end":
    if(m.seq!=a.holdId||a.hold<0||Now-a.hold>7||Cool(a)>0){a.Send(new(){op="reset",cool=Cool(a)});return;}
    if(Now-a.hold<3){a.Send(new(){op="reset",sec=(float)(3-(Now-a.hold))});return;}
    a.hold=-1;ResetRoad(a);break;
   case "depot":
    if(a.car.race!=0){a.Send(new(){op="depotDenied"});return;}
    bool bank=m.flag;
    if(bank){
     int home=Array.FindIndex(world.doors,d=>V.Distance(Pos(d),Pos(a.car))<20);
     if(home<0||a.car.speed>5||!Allowed(a,Pos(world.doors[home]))){a.Send(new(){op="depotDenied"});return;}
     p.home=home;
    }
    int earned=bank?(int)Round(p.cash):0;
    if(!Local)p.garage.bank=(int)System.Math.Min(1000000000,(long)p.garage.bank+earned);
    ClearRun(a);Persist(a);EndTrip(a,"depot");
    Log($"depot #{p.id} garage={p.home} deposit={earned} disconnect={RoadOnly}");
    a.Send(new(){op="garage",n=earned,home=p.home,mask=Mask(a),flag=RoadOnly,garage=Local?null:p.garage});break;
   case "inviteStart":if(a.invited.Contains(m.n)&&a.car.race==0){a.inviteHold=Now;a.invitedAt=m.n;}break;
   case "inviteAbort":a.inviteHold=-1;break;
   case "join":if(a.invited.Contains(m.n)&&a.inviteHold>=0&&a.invitedAt==m.n&&Now-a.inviteHold>=3)Join(a,m.n);break;
   case "create":Create(a,m.n);break;
  }
 }
 void Purchase(Peer a,RRPacket m){
  var g=a.p.garage;
  if(m.n is <0 or >11)return;
  int id=m.n,k=m.k,cost=0;
  if(m.text=="buy"&&(g.owned&(1<<id))==0){
   cost=world.price[id];if(g.bank<cost)return;g.owned|=1<<id;
  }else if((g.owned&(1<<id))!=0&&k>=0&&k<=4){
   if(m.text=="tune"){
    int level=(g.tune[id]>>(k*3))&7;cost=350+200*level+80*id+45*k;
    if(level>=5||g.bank<cost)return;
    g.tune[id]+=1<<(3*k);
   }else if(m.text=="style"){
    if(m.v<0||m.v>new[]{8,4,3,4,4}[k])return;
    int part=1<<(5*k+m.v);
    if(k!=0&&m.v!=0&&(g.parts[id]&part)==0){
     cost=new[]{0,550,380,310,680}[k];if(g.bank<cost)return;g.parts[id]|=part;
    }
    g.paint[id]=(g.paint[id]&~(15<<(k*4)))|(m.v<<(k*4));
   }else return;
  }else return;
  g.bank-=cost;g.car=id;Persist(a);a.Send(new(){op="shop",garage=g});
 }
 void Move(Peer a,RRPacket m){
  if(m.seq<=a.seq||Waiting(a))return;
  a.seq=m.seq;var p=a.p;
  if(!float.IsFinite(m.x+m.z+m.yaw+m.speed+m.hp+m.nos+m.steering+m.drift)||m.speed<0||Abs(m.x)>12000||Abs(m.z)>10000||Abs(m.yaw)>100000)return;
  var old=Pos(a.car);V next=new(m.x,m.z);float distance=V.Distance(old,next);
  double stamp=Now;
  float elapsed=(float)System.Math.Clamp(stamp-a.lastMove,0,5.45);
  float dt=Min(elapsed,.65f);a.lastMove=stamp;
  float factor=cfg.antiCheat switch{"strict"=>1.06f,"normal"=>1.22f,"relaxed"=>1.55f,_=>10};
  bool nosAllowed=a.car.race==0||games[a.car.race].rules.allowNitro;
  // A nitro burst and a verified impact can leave momentum after
  // consumption has ended. Keep a short, decaying allowance only.
  if(nosAllowed&&p.nos>.001f&&m.boost)a.boostUntil=Now+1.05;
  float reserve=nosAllowed?Math.Clamp((float)(a.boostUntil-Now)*10,0,9):0;
  float maximum=(world.speed[p.car]*(1+.035f*p.level)+(nosAllowed&&p.nos>.001f?9:reserve))*factor;
  if(a.recoverUntil>Now)maximum=Max(maximum,a.contactCap-Max(0,.6f-(float)(a.recoverUntil-Now))*9);
  // Credit is charged on every accepted displacement. Packet flooding earns no extra metres.
  a.credit=Min(maximum*.65f+3,a.credit+maximum*dt);
  // A reliable stream can replay many small positions after a pause.
  // Preserve any time beyond the normal bucket for a short batch only.
  // No single sample can borrow a large jump, and each metre is paid
  // once, even when a client emits very small moves in a tight loop.
  if(stamp>a.lateUntil)a.lateCredit=0;
  if(elapsed>dt){
   a.lateCredit=(elapsed-dt)*maximum;a.lateUntil=stamp+.55;
  }
  float overdue=distance<=maximum*.13f+1?Min(a.lateCredit,Max(0,distance-a.credit)):0;
  bool exiting=a.shield>Now;
  if(!Allowed(a,next)||cfg.antiCheat!="off"&&(distance>a.credit+overdue+.0001f||m.speed>maximum+3)||
     exiting&&V.Distance(next,Pos(world.garages[p.home]))>34){
   Jump(a,old.X,old.Y,p.yaw,"correction");return;
  }
  a.credit=Max(0,a.credit-distance+overdue);a.lateCredit=Max(0,a.lateCredit-overdue);
  if(!exiting&&world.garages.Any(g=>V.DistanceSquared(next,Pos(g))<36)){Jump(a,old.X,old.Y,p.yaw,"correction");return;}
  if(!exiting&&m.hp<p.hp-.0001f){
   // Drivers may report their own scraped paint but never another car's
   // damage. A matching solid in the accepted sweep supplies the normal.
   TraceBodyDamage(a,old,next,m);
  }
  if(!exiting)p.hp=Math.Clamp(m.hp,0,p.hp);
  a.lastInput=Now;
  a.car.hp=p.hp;
  a.car.boost=m.boost&&nosAllowed&&p.nos>.001f;
  a.car.reverse=m.reverse;a.car.braking=m.braking;
  a.car.steering=Math.Clamp(m.steering,-38,38);a.car.drift=Math.Clamp(m.drift,-60,60);

  p.nos=nosAllowed?Math.Clamp(m.nos,0,Min(1,p.nos+dt*.35f)):0;
  a.car.yaw=p.yaw=m.yaw;
  a.car.speed=Math.Clamp(m.speed,0,maximum);
  a.heading=distance>.01f?Unit(next-old):Dir(m.yaw)*(m.reverse?-1:1);
  next=SweepDriver(a,old,next);
  if(!exiting&&a.driving&&m.op=="touch"&&a.epoch==m.epoch){
   ConfirmTouch(a,m,old,stamp);next=Pos(a.car);
  }
  if(!a.driving)return;
  distance=V.Distance(old,next);
  if(!exiting){
   if(distance>.01f)Props(old,next,a.car,Now);
   if(!a.driving)return;
   if(p.hp<=0){Hurt(a,1);return;}
   if(distance>0&&p.hp<1&&(a.car.race==0||games[a.car.race].rules.allowRepair)&&EnteredStation(old,next)){
    Service(a);
   }
   if(a.car.race!=0)CheckGate(a,old,next);
   else if(m.speed>9&&distance>.001f&&m.flag)p.cash=Min(10000000,p.cash+Min(distance,dt*m.speed*1.3f)*.053f);
  }
  a.car.hp=p.hp;
 }
 void Hurt(Peer a,float amount,bool contact=false){
  if(!a.driving||a.shield>Now)return;
  a.p.hp=a.car.hp=Max(0,a.p.hp-amount);
  if(!contact||a.p.hp<=0)a.Send(new(){op="hit",hp=a.p.hp});
  if(a.p.hp>0)return;
  Log($"wreck #{a.p.id} x={a.p.x:F1} z={a.p.z:F1} lost={a.p.cash:F0} disconnect={RoadOnly}");
  Wreck(a);Cancel(a,false);ClearRun(a);Persist(a);EndTrip(a,"wreck");
 }
}
