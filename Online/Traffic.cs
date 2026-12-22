using static System.MathF;
using V=System.Numerics.Vector2;

sealed partial class Host {
 // Project into the actual road including the planned bend. Each sightline
 // ends at a crest or a solid obstruction, even if an empty lane extends on.
 readonly record struct Block(float ahead,float side,float radius,float reach,float speed,
   bool wreck,RRCar car,V pos,V front,V velocity,RRSpec size);
 readonly List<Block> traffic=new();
 readonly V[] preview=new V[73];
 readonly float[] heights=new float[73];
 int projected;
 void LookAhead(Bot b,V p,V along,RRCar[] cars){
  traffic.Clear();projected=0;
  preview[0]=Ahead(b,0,out _,out heights[0]);
  var size=Specs(b.car);
  float look=Math.Clamp(118+b.car.speed*3.2f,118,275);
  foreach(var o in Neighbours(cars,p,look)){
   if(o==b.car||o.parked||!Collision(b.car,o))continue;
   V q=Pos(o),d=q-p;
   float range=d.LengthSquared();
   if(range>look*look||range>625&&V.Dot(d,along)<-20)continue;
   int needed=Math.Clamp((int)(Sqrt(range)*.31f)+3,1,preview.Length-1);
   while(projected<needed){
    projected++;
    preview[projected]=Ahead(b,projected*4,out _,out heights[projected]);
   }
   float best=float.MaxValue,dist=0,lane=0;
   V direction=along;
   for(int j=0;j<needed;j++){
    V segment=preview[j+1]-preview[j];
    float u=Math.Clamp(V.Dot(q-preview[j],segment)/Max(.01f,segment.LengthSquared()),j==0?-6:0,1);
    V delta=q-(preview[j]+segment*u);
    if(delta.LengthSquared()>=best)continue;
    best=delta.LengthSquared();direction=Unit(segment);dist=4*(j+u);lane=V.Dot(delta,Right(direction));
   }
   if(best>Pow(b.Breadth+7,2))continue;
   if(dist>23&&OutsideView(p,d,dist))continue;
   V other=Dir(o.yaw),v=other*(o.reverse?-o.speed:o.speed);
   if(o.id>0&&peers.TryGetValue(o.id,out var a)&&a.heading.LengthSquared()>.5f)v=a.heading*o.speed;
   if(o.id<0&&botsById.TryGetValue(o.id,out var who)&&who.car==o)v+=who.slide;
   var box=Specs(o);
   float radius=Extent(other,box.half,box.width,Right(direction))+size.width;
   float reach=Extent(other,box.half,box.width,direction)+size.half;
   traffic.Add(new(dist,lane,radius,reach,V.Dot(v,direction),o.hp<=0,o,q,other,v,box));
  }
 }
 bool OutsideView(V p,V d,float dist){
  int n=Math.Min(projected,(int)(dist/4));
  float h=heights[n]-heights[0];
  for(int i=2;i<n;i+=2){
   float u=i/(float)n;
   if(heights[i]>heights[0]+h*u+1.45f)return true;
   V sight=p+u*d;
   if(V.DistanceSquared(sight,preview[i])>6*6&&Solid(sight))return true;
  }
  return false;
 }
 static float ClearanceMargin(RRCar car)=>car.race!=0?.09f:.27f;
 bool OpenLine(Bot b,float lane,float length,float seconds,float gap){
  if(b.car.race==0&&b.offset>.3f&&lane<0){
   // Empty beyond a blind curve is unknown, not an overtaking gap.
   // Cover the exit as well as the return, even with no visible cars.
   int count=Math.Min(preview.Length-1,(int)Ceiling((length+Math.Clamp(9*seconds,24,82))/4));
   while(projected<count){
    projected++;
    preview[projected]=Ahead(b,projected*4,out _,out heights[projected]);
   }
   V eye=Pos(b.car);
   var tangent=Unit(preview[1]-preview[0]);
   for(int i=6;i<=count;i+=3){
    V course=Unit(preview[i]-preview[i-1]);
    if(V.Dot(course,tangent)<.46f||OutsideView(eye,preview[i]+Right(course)*lane-eye,i*4))return false;
   }
  }
  // A leader already committed to this same merge slot takes priority.
  // The guard remains until it is aligned even if its predicted ETA slipped.
  foreach(var other in nearbyClaims){
   if(other.road!=b.road||other.sign!=b.sign||Abs(b.lane-other.lane)>2.6f)continue;
   V delta=Pos(other.car)-Pos(b.car);
   if(V.Dot(delta,Dir(b.car.yaw))> -6&&delta.LengthSquared()<28*28)return false;
  }
  foreach(var o in traffic){
   if(o.ahead< -6&&o.speed<=b.car.speed)continue;
   bool approaching=o.speed< -1;
   float closing=Max(0,-o.speed);
   // A low speed just after a queue dissolves is not a promise to stay
   // still. Project a visible oncoming driver along their lane through
   // the entire pass, with a finite acceleration and a cruising cap.
   float travel=closing*seconds;
   if(o.ahead>0&&!o.wreck&&lane<0&&o.speed<.35f){
    Ahead(b,o.ahead,out var tangent,out _);
    if(V.Dot(tangent,o.front)<-.68f){
     float accel=o.car.kind==1?3.4f:5.4f;
     float top=o.car.kind==1?19:29;
     float ramp=Math.Clamp((top-closing)/accel,0,seconds);
     travel+=accel*ramp*(seconds-.5f*ramp);
     approaching=true;
    }
   }
   if(o.ahead>length+7+travel)continue;
   // Never count on the oncoming vehicle stopping for us.
   if(approaching&&o.ahead>=0&&Abs(o.side-lane)<o.radius+.25f)return false;
   if(Abs(o.speed)<1&&o.ahead>0&&o.ahead<length&&Abs(o.side-lane)<o.radius+ClearanceMargin(b.car)+.1f)return false;
   // A stationary follower offset behind the car may leave room to
   // pull out. The swept footprint below still checks
   // its actual corners, any predicted motion and every other car.
   if((lane-o.side)*(b.offset-o.side)<0&&o.ahead<6&&o.ahead> -6&&
      (b.response.stopped<1.75f&&b.response.pullOutUntil<=b.response.now||
       Abs(o.speed)>.15f||o.ahead> -Min(o.reach,2.7f)))return false;
   if((lane-o.side)*(b.lane-o.side)<0&&Abs(o.ahead-length)<6)return false;
  }
  return Corridor(b,lane,length,seconds,gap,false);
 }
 // In a two-wide queue the driver in the through lane has priority
 // over a car next to it, and a second returner follows the first.
 // Include the current lane as well as the common target. Testing
 // only the destination lets two cars accelerate into the same gap.
 // Keep the second column on a parallel heading until an entire car
 // fits ahead or behind. Braking while steering toward its neighbour
 // can strand both cars with their front corners touching.
 void MergeFromGrid(Bot b,V along,ref float aim){
  if(Abs(b.offset-b.lane)<1.75f||b.response.evade>0||b.backUp>0)return;
  foreach(var o in traffic){
   if(o.wreck||o.car.kind!=2||o.car.id>=0||!botsById.TryGetValue(o.car.id,out var other)||
      other.road!=b.road||other.sign!=b.sign||V.Dot(o.front,along)<.52f||
      Abs(o.side-b.lane)>=Abs(b.offset-b.lane)-.55f)continue;
   float later=o.ahead+Math.Clamp((o.speed-b.car.speed)*.6f,-4,6);
   if(Min(later,o.ahead)>o.reach+1.8f||Max(later,o.ahead)<-o.reach-1.2f)continue;
   float limit=Max(.5f,b.Breadth-Specs(b.car).width-.16f);
   aim=Math.Clamp(b.offset,-limit,limit);
   if(o.ahead>-1.7f)b.limit=Min(b.limit,Max(0,o.speed-3.5f));
   return;
  }
 }
 void MergeSpacing(Bot b,V along){
  var c=b.car;
  if(c.race!=0||b.passing||b.trip.bending||b.backUp>0||b.response.evade>0)return;
  float outside=Abs(b.offset-b.lane);
  if(outside<2.15f)return;
  foreach(var o in traffic){
   if(o.ahead< -24||o.ahead>25||o.wreck||o.car.id>=0||
      !botsById.TryGetValue(o.car.id,out var other)||other.car!=o.car||
      other.road!=b.road||other.sign!=b.sign||other.passing||
      Abs(other.lane-b.lane)>.9f||V.Dot(o.front,along)<.25f)continue;
   float adjacent=Abs(o.side-b.lane);
   if(o.ahead<0&&o.speed<.35f)continue;
   float stagger=outside>adjacent+.45f?3.7f:adjacent>outside+.45f?-3.7f:0;
   float delta=o.ahead+stagger;
   if(delta<0){
    // A successful pass already moving away is safe to finish.
    // At walking speed leave a margin for a follower accelerating.
    float closing=o.speed-c.speed;
    if(c.speed>6||adjacent>2.15f||o.speed<.55f||o.ahead+Max(0,closing)*1.4f< -o.reach-2.9f)continue;
    b.limit=0;return;
   }
   float required=Max(6.5f,o.reach+1.65f);
   float cap=Max(0,(o.ahead-required)*1.15f+Max(0,o.speed));
   b.limit=Min(b.limit,cap);
  }
 }
 void PlanLane(Bot b,RRCar[] cars,V p,V along){
  RRCar c=b.car;bool racing=c.race!=0,civil=c.kind==1;
  var r=b.response;var spec=Specs(c);
  LookAhead(b,p,along,cars);
  b.limit=b.speed;
  if(b.passing&&b.clear<=0){
   bool mergeFree=true;
   foreach(var o in traffic){
    float at=o.ahead+Math.Clamp((o.speed-c.speed)*.72f,-6,12);
    if(Min(o.ahead,at)<10&&Max(o.ahead,at)> -9&&Abs(o.side-b.lane)<o.radius+.5f)mergeFree=false;
   }
   if(mergeFree){b.passing=false;r.mergeWait=0;}
   else r.mergeWait+=.1f;
  }
  float line=b.passing?b.avoid:b.lane;
  // When pushed onto the shoulder the nose can point across the lane.
  // Wait for cars already in it to clear the front corners. Following a
  // lead car at its full speed is unsafe until aligned behind it.
  if(!racing&&!b.passing&&!b.trip.bending&&r.pullOutUntil<=r.now&&c.speed<2.5f&&
     Abs(b.offset)>b.Breadth&&Abs(b.offset-line)>spec.width+1.1f){
   foreach(var o in traffic){
    if(o.wreck||Abs(o.side-line)>.1f+o.radius||Abs(o.side-line)+.5f>Abs(b.offset-line)||
       Abs(b.offset-o.side)>o.radius+4)continue;
    float future=o.ahead+Math.Clamp(o.speed-c.speed,-20,14);
    if(Min(o.ahead,future)>o.reach+1.4f||Max(o.ahead,future)< -o.reach-1)continue;
    // A vehicle waiting behind our rear axle can block a projection
    // onto the lane without blocking the actual turn. Only enter ahead
    // of it if the two bodies have clear longitudinal separation, the
    // lane car is still, and our nose is already pointing downstream.
    if(o.ahead< -2.7f&&o.velocity.LengthSquared()<.0225f&&
       V.Dot(Dir(c.yaw),along)>.3f&&V.Dot(o.front,along)>.6f){
     float rear=Extent(Dir(c.yaw),spec.half,spec.width,along);
     float nose=Extent(o.front,o.size.half,o.size.width,along);
     if(V.Dot(p-o.pos,along)>rear+nose+.14f)continue;
     bool mergeRoom=true;
     for(float distance=0;distance<6;distance+=.45f){
      float arc=Math.Clamp(Turn(Yaw(along),c.yaw),-distance*14,distance*14);
      var projected=p+Dir(c.yaw+arc*.5f)*distance;
      if(BoxesMeet(projected-o.pos,Dir(c.yaw+arc),spec.half+.15f,spec.width+.12f,o.front,o.size.half,o.size.width)){mergeRoom=false;break;}
     }
     if(mergeRoom)continue;
    }
    if(o.speed<.1f&&o.ahead>o.reach+.4f)continue;
    b.limit=0;return;
   }
  }
  float gap=float.MaxValue,speed=0,reach=spec.half+1.5f;
  float range=Max(24,c.speed*1.4f+c.speed*c.speed/(racing?40:19));
  RRCar leader=null;bool trackBlock=false;
  foreach(var o in traffic){
   // Do not fill space that a stationary leader has just made to
   // turn away from a wreck. Expire the courtesy if it cannot pull out.
   if(!racing&&!b.passing&&c.speed<2&&o.ahead>0&&o.ahead<16&&o.car.id<0&&!o.wreck&&
      botsById.TryGetValue(o.car.id,out var pathOwner)&&pathOwner.response.pullOutUntil>r.now&&
      pathOwner.road==b.road&&pathOwner.sign==b.sign&&o.speed<3.6f){
    b.limit=0;return;
   }
   if(o.car==b.skill.target||o.ahead<=0||o.ahead>range+(!racing&&o.speed< -2?o.speed*o.speed/19:0)||o.ahead>=gap||Abs(o.side-line)>o.radius+ClearanceMargin(c))continue;
   // A crossing car that has cleared the lane by arrival is not a queue.
   if(o.ahead>9&&Abs(V.Dot(o.velocity,Right(along)))>2.5f&&Abs(V.Dot(o.front,along))<.64f){
    float dt=Math.Clamp(o.ahead/Max(3,c.speed),.15f,2);
    if(Abs(o.side-line+V.Dot(o.velocity,Right(along))*dt)>o.radius+1.6f)continue;
   }
   gap=o.ahead;speed=o.speed;reach=o.reach;leader=o.car;
  }
  // A driver knocked into a pole may find the shaft already under
  // the nose, too close even to steer away. After trying to pass,
  // a free-roaming racer can gently displace it. Continue checking
  // the full lane for walls, vehicles and wrecks during that crawl.
  // A pole may fall across a lane that was clear when we committed.
  // Keep the reservation and wait longer before moving it in a pass.
  if(!civil&&!racing&&r.leader==int.MinValue&&r.stopped>(b.passing?3.45f:2.6f)+r.cautious)
   r.looseUntil=r.now+3.7;
  bool crawl=!civil&&!racing&&r.looseUntil>r.now;
  for(float s=2;s<Min(gap,Min(75,range));s+=2.2f){
   V center=Ahead(b,p,s,out var f);
   V sample=center+Right(f)*line;
   if(crawl?!SolidCar(sample,f,spec):!StaticBlock(b,sample,f))continue;
   gap=s+spec.half;reach=spec.half+.55f;speed=0;trackBlock=true;leader=null;break;
  }
  int observed=leader?.id??(trackBlock?int.MinValue:0);
  if(r.leader!=observed){r.leader=observed;r.react=0;}
  else r.react+=racing?.055f:.1f;
  if(b.passing&&r.reservation.until-r.now<1.2){
   // A delayed manoeuvre keeps the lane reserved until the car is back.
   float remaining=Max(13,b.clear+12);
   Corridor(b,b.avoid,remaining,TrafficPhysics.PassingTime(civil,c.speed,remaining,b.speed),9,true);
  }
  if(gap==float.MaxValue){
   // Wait for the rear axle to clear a stopped car before accelerating.
   if(Abs(b.offset-line)>.16f||Abs(b.laneAngle)>.06f){
    foreach(var o in traffic){
     if(o.ahead< -5||o.ahead>30||o.speed>3||Abs(o.side-b.offset)>o.radius+1.15f)continue;
     b.limit=Min(b.limit,Max(4,(o.ahead-2)*.65f));
    }
    if(!b.passing)b.limit=Min(b.limit,12);
   }
   return;
  }
  bool waiting=leader?.hp>0&&botsById.TryGetValue(leader.id,out var ahead)&&ahead.car==leader&&
    (ahead.approach.speedLimit<4||ahead.approach.node>=0&&ahead.approach.toGate<24);
  Bot cross=null;
  bool facing=!racing&&leader!=null&&leader.hp>0&&botsById.TryGetValue(leader.id,out cross)&&
    cross.road!=b.road&&cross.car==leader&&V.Dot(Dir(c.yaw),Dir(leader.yaw))<-.55f;
  float spacing=Max(reach+1.2f,(racing?5.8f:civil?7.95f:7.71f)+r.cautious*.84f);
  if(waiting)spacing=reach+1.15f+r.cautious*.79f;
  // Before two acute forks meet head-on, save enough room for a real
  // steering arc. The car still behind its stop line yields to the exit.
  if(facing){
   if(cross.backUp>0||leader.reverse){b.limit=0;return;}
   // Each driver needs braking space. A retreat by the opposing car is
   // an invitation to hold, not a lead vehicle accelerating away.
   spacing=Max(spacing,reach+5.7f);
   if(speed<0)spacing+=Min(45,speed*speed/(leader.kind==1?20:26));
  }
  if(speed<.15f&&c.speed<.3f&&gap<=8.2f)spacing=Max(spacing,gap);
  float braking=civil?9:racing?20:12;
  float room=Max(0,gap-spacing),leadSpeed=Max(0,speed);
  b.limit=Min(b.speed,Min(leadSpeed+room*1.24f,Sqrt(leadSpeed*leadSpeed+2*braking*room)));
  // In a scattered two-wide pack, the leading car may be accelerating
  // across our front corner. Its longitudinal speed is not usable room
  // until both cars are aligned and the rear corner has cleared.
  if(!racing&&!facing&&leader!=null&&leader.hp>0&&speed>.15f&&gap<reach+1.35f&&
     (V.Dot(Dir(leader.yaw),Dir(c.yaw))<.89f||Abs(b.offset-line)>1.05f)){
   b.limit=Min(b.limit,Max(0,(gap-reach-.55f)*1.6f));
   return;
  }
  if(speed< -1||speed>(racing?b.speed*.89f:2.8f))return;
  if(racing&&leader!=null&&leader.hp>0&&leader.race==c.race&&speed>2&&
     (c.speed<12||c.speed-speed<1.3f&&speed>b.speed*.72f))return;
  // A lead car that just started accelerating is still clearing the lane.
  if(!racing&&speed>.35f&&r.react<.85f&&leader!=null&&V.Dot(Dir(leader.yaw),along)>.55f)return;
  bool blockedFace=facing&&leader.speed<.4f&&cross.backUp<=0&&gap<15&&r.react>.23f&&c.speed<4;
  bool invited=blockedFace&&cross.response.offeredTo==c.id&&cross.response.offeredUntil>r.now;
  if(blockedFace){
   // Give a car already leaving the shared pavement room to get out.
   // A driver on the approach cannot pass through an occupied junction.
   bool MustWait(Bot car){
    var a=car.approach;
    return a.node>=0&&!a.inside&&(a.speedLimit<4||junctions[a.node].Blocking(car)!=null||
      !a.admitted&&a.toGate<a.line+gap+12);
   }
   bool wait=MustWait(b),theyWait=MustWait(cross);
   bool yield=wait!=theyWait?wait:b.trip.bending!=cross.trip.bending?b.trip.bending:c.id<leader.id;
   // A lane change cannot override a closed junction. A car partway
   // through a lane change may itself be waiting for our exit.
   if(!b.passing&&(cross.passing&&!theyWait||r.offeredTo==leader.id&&r.offeredUntil>r.now&&!theyWait||
      yield&&(!invited||wait))){b.limit=0;return;}
   if(gap<8.75f&&OrderReverse(b,cars,10.5f-gap))return;
  }
  // A pass starting bumper-to-bumper can never clear its first
  // footprint. Make room for the steering arc first, then plan again
  // with current sightlines. Only back up once, with rear clearance.
  if(leader?.hp<=0&&gap<reach+1.4f&&r.stopped>1.9f+r.cautious&&r.attempts==0&&
     !b.trip.bending&&Abs(b.offset)<b.Breadth+.3f&&c.speed<.25f){
   float projection=V.Dot(along,Dir(c.yaw));
   if(projection>.54f&&OrderReverse(b,cars,Math.Clamp((reach+3.3f-gap)/projection,1.3f,5.2f))){
    r.pullOutUntil=r.now+9.5;
    b.passing=false;b.clear=0;r.reservation.Release();b.planIn=0;return;
   }
  }
  if(b.trip.bending&&r.frustration<3&&!blockedFace)return;
  var entry=b.approach;
  // A closed gate must limit *movement*, but never prevent planning.
  // Otherwise the wreck blocks entry and entry forbids a lane change.
  bool beforeGate=!racing&&entry.node>=0&&!entry.inside&&!b.trip.bending&&entry.toGate<entry.line+27;
  bool bypass=beforeGate&&leader?.hp<=0&&!entry.red&&gap<19&&
   (r.stopped>.27f||c.speed<6&&r.react>.48f);
  if(bypass&&entry.turning){
   // The front axle cannot reach the turn-in point. Only abandon this
   // turn if there is an actual through street past the junction.
   if(DuplicateArm(b.trip.road,entry.node,b.sign)||
      Room(b.trip.road,b.trip.metres,b.sign)<entry.toGate+entry.sharedLength+26)return;
   SelectBranch(b,entry.node);entry.turning=false;entry.scan=0;
   b.planIn=0;return;
  }
  if(!racing&&!blockedFace&&!bypass&&b.approach.node>=0&&!b.approach.inside&&
    (b.approach.speedLimit<4||waiting||b.approach.toGate<b.approach.line+gap+5&&leader?.hp>0&&leader.id<0))return;
  if(!racing&&!blockedFace&&waiting&&r.stopped<5)return;
  if(b.passing&&gap>12&&b.clear+6<gap)return;
  if(r.react<((racing?.10f:civil?.27f:.18f)+r.cautious*.14f)&&gap>reach+1.35f)return;
  if(r.checking>r.now)return;
  r.checking=r.now+(racing?.11f:.2f+r.cautious*.12f);
  float last=gap;
  for(bool extend=true;extend&&last<100;){
   extend=false;
   foreach(var o in traffic){
    if(o.ahead<=last||o.ahead>last+16||Abs(o.side-b.lane)>o.radius+.45f)continue;
    last=o.ahead;extend=true;
   }
  }
  if(last>=100)return;
  if(civil&&!racing&&!b.passing&&!b.approach.inside&&
     !RRCrossing.PassWindow(b.approach.signal,r.now,b.approach.toGate-b.approach.line,last,c.speed))return;
  if(!racing&&!blockedFace&&!bypass&&b.approach.node>=0&&b.approach.toGate<last+12&&r.frustration<4.5f)return;
  if(!racing&&!blockedFace&&last>gap+6&&leader!=null&&leader.hp>0&&botsById.ContainsKey(leader.id)&&
    r.stopped<(r.fromMiddle?1.2f:4.6f+r.cautious))return;
  float length=last+7+Max(9,c.speed*1.25f);
  if(!racing&&!blockedFace&&!b.approach.inside&&b.approach.node>=0&&leader!=null&&leader.hp>0&&
     botsById.TryGetValue(leader.id,out var lineHead)&&lineHead.approach.node==b.approach.node&&
     b.approach.toGate<b.approach.line+length+5)return;
  float seconds=TrafficPhysics.PassingTime(civil,c.speed,length,b.speed);
  float edge=b.Breadth-spec.width-.28f;
  if(blockedFace&&b.trip.bending)edge=Max(edge,3.6f);
  NearbyReservations(b,p);
  float choice=0,best=float.MaxValue;
  void Try(float candidate){
   float shift=Abs(candidate-b.offset);
   if(Abs(candidate-line)<(racing?2.05f:2.76f))return;
   // A car could turn out from behind the shelter of the crossroads.
   // Keep to the near side of a wide approach when passing the wreck.
   if(beforeGate&&!blockedFace&&b.lane>3.02f&&candidate<-.58f)return;
   float cost=shift+.28f*Abs(candidate-b.lane)+(candidate*b.lane<0?2:0);
   if(cost>=best||!OpenLine(b,candidate,length,seconds,gap))return;
   best=cost;choice=candidate;
  }
  foreach(int side in (ReadOnlySpan<int>)[-1,1]){
   if(beforeGate){Try(Math.Clamp(line+side*3.14f,-edge,edge));Try(Math.Clamp(line+side*3.72f,-edge,edge));}
   Try(Math.Clamp(line+side*3.65f,-edge,edge));
   Try(side*edge);
   Try(side*b.Breadth*.49f);
   if(blockedFace){Try(Math.Clamp(line+side*3.1f,-edge,edge));Try(side*1.4f);}
   if(racing){Try(Math.Clamp(line+side*2.55f,-edge,edge));Try(side*.2f);}
  }
  // Use the shoulder for a genuine obstruction, never to overtake
  // another accelerating row on an otherwise open course.
  if(best==float.MaxValue&&racing&&(leader==null||leader.hp<=0||leader.race!=c.race||
      speed<3&&r.react>.55f&&(b.trip.metres>95||r.stopped>1.1f))){
   // Prefer straddling the white line. Leave at least one tyre on
   // pavement if a narrow opening is enough to get past.
   Try(b.Breadth+.32f);Try(-b.Breadth-.32f);
   if(b.road.gates is {Length:>1} gates&&b.checkpoint<gates.Length&&
      b.trip.road.distance[gates[b.checkpoint]]-b.trip.metres<length+Max(15,c.speed*.84f)){
    // A pass which would force the car to miss the gate cannot
    // be completed in time. Follow until a safe line opens.
    if(best==float.MaxValue)return;
   }else{
    Try(b.Breadth+1.6f);Try(-b.Breadth-1.6f);
    Try(b.Breadth+3.6f);Try(-b.Breadth-3.6f);
   }
  }
  if(best==float.MaxValue){
   // Right of way cannot help a driver whose own escape is blocked.
   // Offer the opposing driver one uninterrupted planning window.
   // Both still check actual clearances and make a normal reservation.
   if(blockedFace&&!invited&&!b.passing&&r.stopped>1.65f&&r.now>r.offeredUntil+1.25){
    r.offeredTo=leader.id;r.offeredUntil=r.now+3.25;
   }
   return;
  }
  if(gap<7.35f)OrderReverse(b,cars,8.15f-gap);
  if(gap<6.45f&&b.backUp<=0)return;
  Corridor(b,choice,length,seconds,gap,true);
  b.passing=true;b.avoid=choice;b.clear=last+6.3f;
  if(bypass){entry.scan=0;entry.open=false;entry.speedLimit=0;}
  if(speed>1)b.clear+=speed*Min(seconds,4);
  b.limit=Min(b.speed,Max(3.6f,(gap-3)*.68f));
 }
}
