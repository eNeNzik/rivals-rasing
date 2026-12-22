using static System.MathF;
using V=System.Numerics.Vector2;

sealed partial class Host {
 sealed class Approach {
  public int node=-1,blockId,partner,signal;
  public float toGate,line,wait,scan,held,retry,nextStop,reroute;
  public bool turning,open,admitted,inside,linked,red;
  public float sharedLength;
  public float speedLimit=float.MaxValue;
  public void Reset(int id){
   node=id;blockId=partner=0;linked=false;sharedLength=0;wait=scan=held=retry=reroute=0;open=admitted=turning=inside=false;
  }
 }
 readonly record struct Throat(Street incoming,int sign);
 readonly record struct Departure(Bot bot,V centre,Dictionary<Throat,float> room);
 sealed class Crossing {
  public Bot first;
  readonly List<Departure> exiting=new(2);
  public void Reserve(Bot b,V centre,Dictionary<Throat,float> room){
   var claim=new Departure(b,centre,room);
   for(int i=0;i<exiting.Count;i++){
    if(exiting[i].bot!=b)continue;
    exiting[i]=claim;return;
   }
   exiting.Add(claim);
  }
  public Bot Blocking(Bot b){
   var approach=new Throat(b.trip.road,b.sign);
   foreach(var item in exiting){
    if(item.bot==b||!item.room.TryGetValue(approach,out float release))continue;
    if(V.DistanceSquared(item.centre,Pos(item.bot.car))<release*release)return item.bot;
   }
   return null;
  }
  public float score;
  public void Clear(Dictionary<int,Bot> current){
   first=null;score=float.MaxValue;
   for(int i=exiting.Count-1;i>=0;i--){
    var item=exiting[i];
    if(!current.TryGetValue(item.bot.car.id,out var alive)||alive!=item.bot||item.bot.car.hp<=0||item.bot.response.stopped>=1.4f||item.bot.car.race!=0||
       V.DistanceSquared(item.centre,Pos(item.bot.car))>110*110)exiting.RemoveAt(i);
   }
  }
 }
 Crossing[] junctions;
 readonly Dictionary<(RRTurn,int),float> stopLines=new();
 readonly Dictionary<(int node,Street road,int sign),Dictionary<Throat,float>> clearance=new();
 // Where two inbound streets converge before their intersection, the
 // stopping line belongs before the shared stretch of pavement. Project
 // lane centres rather than applying a longer headway to all traffic.
 static float ConvergingLanes(Street entry,float at,int sign,Street branch,float other,int direction){
  float extent=Min(56,Min(Room(entry,at,-sign),Room(branch,other,-direction)));
  float conflict=0;
  for(float d=11;d<extent;d+=1.5f){
   var a=entry.At(at-sign*d,sign,out var u,out _)+Right(u)*entry.path.width*.49f;
   var b=branch.At(other-direction*d,direction,out var v,out _)+Right(v)*branch.path.width*.49f;
   float dist=(a-b).LengthSquared();
   if(dist<=3.6f*3.6f)conflict=d;
   if(d-conflict>7)break;
  }
  // Do not block a whole neighbourhood when lanes run in parallel
  // through the next crossing. These are handled by the lane planner.
  return conflict>0&&extent-conflict>=4?conflict+5.5f:0;
 }
 void IndexSignals(){
  var arms=world.roads.SelectMany(r=>r.options.Select(t=>(road:streets[r],t.node,t.enter))).Distinct().ToLookup(p=>p.node);
  junctions=Enumerable.Range(0,arms.Max(n=>n.Key)+1).Select(_=>new Crossing()).ToArray();
  // Roads which share two distinct crossings over a short distance
  // also share pavement between them. Give the entire short block one
  // arbiter, so neither end sends a car towards an occupied throat.
  var pairs=new Dictionary<(int,int),RRPath>();
  foreach(var r in world.roads)foreach(var a in r.options)foreach(var b in r.options){
   if(a.node>=b.node||Abs(a.enter-b.enter)>=44)continue;
   var key=(a.node,b.node);
   if(pairs.TryGetValue(key,out var first)&&first!=r)junctions[b.node]=junctions[a.node];
   else pairs[key]=r;
  }
  foreach(var r in world.roads)foreach(var item in r.options)foreach(int sign in (ReadOnlySpan<int>)[-1,1]){
   // A shared node may contain arms without a direct turn between them.
   // Project every crossing exit onto the incoming lane. Both the waiting
   // distance and the distance to clear on departure depend on that pair.
   Street incoming=streets[r];float stop=14,merge=0;
   var center=incoming.At(item.enter,sign,out var f,out _);
   foreach(var arm in arms[item.node]){
    if(arm.road==incoming)continue;
    Street next=arm.road;
    foreach(int side in (ReadOnlySpan<int>)[-1,1]){
     var span=Room(next,arm.enter,side);
     var origin=next.At(arm.enter,side,out var exit,out _);
     // An incoming branch occupies the interval on the other side of
     // its travel direction. Its outbound arm can be shared independently.
     if(V.Dot(f,exit)>.75f&&!DuplicateArm(next,item.node,-side))
      merge=Max(merge,ConvergingLanes(incoming,item.enter,sign,next,arm.enter,side));
     if(V.Dot(f,exit)>-.4f||span<6||DuplicateArm(next,item.node,side))continue;
     var key=(item.node,next,side);
     float clear=8;
     for(float x=5;x<=Min(92,Room(incoming,item.enter,-sign));x+=1.5f){
      V lane=incoming.At(item.enter-sign*x,sign,out var u,out _)+Right(u)*r.width*.49f;
      float s=Math.Clamp(V.Dot(lane-origin,exit),0,span);
      var onRoad=next.At(arm.enter+side*s,side,out var g,out _);
      s=Math.Clamp(s+V.Dot(lane-onRoad,g),0,span);
      V across=next.At(arm.enter+side*s,side,out g,out _)+Right(g)*next.path.width*.49f;
      if(V.DistanceSquared(lane,across)>15.21f)continue;
      stop=Max(stop,x+8.5f);clear=Max(clear,s+6);
     }
     if(clear<10)continue;
     if(!clearance.TryGetValue(key,out var map))clearance[key]=map=new();
     var throat=new Throat(incoming,sign);
     map[throat]=Max(clear,map.GetValueOrDefault(throat));
    }
   }
   // A shallow fork can still share a lane beyond the old fixed
   // cut-off. Keep the measured stop line when the lanes separate
   // within the scan and there is room for a queue before this block.
   const float queueRoom=24; // turn-out and two car lengths
   float available=Room(incoming,item.enter,-sign);
   bool separated=stop-8.5f<92;
   foreach(var prev in r.options){
    var room=(item.enter-prev.enter)*sign;
    if(prev.node!=item.node&&room>15){
     available=Min(available,room);
     stop=Min(stop,Max(12,room-12));merge=Min(merge,Max(12,room-12));
    }
   }
   // A near-parallel street can share pavement with another across
   // several blocks. Do not stop two opposing queues in the middle of
   // their common lane. The driving planner arbitrates that overlap.
   bool shared=stop>58&&(!separated||available<stop+queueRoom);
   stopLines[(item,sign)]=Max(merge,shared?22:stop);
  }
 }
 // The nearest node stays current until the rear clears it. On a short
 // block its successor may already be inside the braking distance. Limit
 // speed using road geometry only, without seeing any hidden traffic.
 float NextStop(Street road,RRTurn active,int direction){
  float distance=float.MaxValue;
  foreach(var turn in road.path.options){
   if(turn.node==active.node)continue;
   float span=(turn.enter-active.enter)*direction;
   if(span>0&&span<95)distance=Min(distance,span-stopLines[(turn,direction)]);
  }
  return distance;
 }
 void RetainExit(Crossing gate,Bot b){
  // Clear() releases stopped departures. Re-registering the same
  // stationary car here would block the whole fork every single tick.
  // Static occupants are already tested against the swept exit above.
  if(b.response.stopped>=1.4f)return;
  var j=b.trip;
  var output=j.bending?j.next:j.road;
  int side=j.bending?j.direction:b.sign;
  if(!clearance.TryGetValue((b.approach.node,output,side),out var room))return;
  var centre=j.bending?output.At(j.exit-side*11,side,out _,out _):j.road.At(j.metres+b.approach.toGate*side,side,out _,out _);
  // Only the streets crossed by this exit remain closed. A long acute
  // merge cannot hold unrelated approaches after the central box clears.
  gate.Reserve(b,centre,room);
 }
 bool ClearExit(Bot b,RRCar[] cars,float distance,float end){
  b.approach.blockId=0;
  var spec=Specs(b.car);
  // Only cars at or near rest are fixed blockers. Moving traffic competes
  // for the same node in the priority pass and is tracked by the lane scan.
  var nearby=Neighbours(cars,Pos(b.car),end+9);
  for(float s=Max(1,distance);s<=end;s+=1.6f){
   // Re-check the reserved detour through the intersection, including
   // the move back to the home lane. The blocked lane is not the
   // driver's swept path when two roads temporarily share pavement.
   float side=b.lane;
   if(b.passing&&!b.approach.turning){
    float across=b.offset+(b.avoid-b.offset)*Ease(s/5f);
    side=across+(b.lane-across)*Ease((s-b.clear)/6f);
   }
   var p=Ahead(b,s,out var f,out _)+Right(f)*side;
   // A stopped car leaving a two-wide grid still occupies its actual
   // pose. Sampling from the centre of its eventual lane can project
   // the leading car back through a neighbour beside its rear wheel.
   // Sweep from the bumper heading into the turn instead.
   bool pulling=s<8&&!b.passing&&b.car.speed<1.5f&&b.response.stopped>.65f;
   if(pulling){
    var nose=Dir(b.car.yaw);
    if(V.Dot(nose,f)>.35f){
     p=V.Lerp(Pos(b.car)+nose*s,p,Ease((s-3)/5));
     f=Unit(V.Lerp(nose,f,Ease((s-3)/5)));
    }
   }
   if(SolidCar(p,f,spec)||FallenAt(p,f,spec.half,spec.width))return false;
   foreach(var c in nearby){
    if(c==b.car||c.parked||c.speed>2&&c.hp>0||V.DistanceSquared(Pos(c),p)>49||!Collision(c,b.car))continue;
    var other=Specs(c);
    if(!BoxesMeet(p-Pos(c),f,spec.half+.38f,spec.width+.18f,Dir(c.yaw),other.half,other.width))continue;
    // Two side-by-side cars may already be closer than the normal
    // approach buffer. At walking pace the leading one can move away
    // along its current heading if its actual footprint stays clear.
    if(pulling&&c.speed<.1f&&c.hp>0&&botsById.TryGetValue(c.id,out var rear)&&
       rear.approach.node==b.approach.node&&rear.road==b.road&&b.sign==rear.sign&&
       rear.approach.toGate>b.approach.toGate+1&&V.DistanceSquared(p,Pos(c))>V.DistanceSquared(Pos(b.car),Pos(c))&&
       !BoxesMeet(p-Pos(c),f,spec.half,spec.width,Dir(c.yaw),other.half,other.width))continue;
    b.approach.blockId=c.id;return false;
   }
  }
  return true;
 }
 // Only free-roam drivers choose an alternative. Keep the current
 // approach, braking distance and right-of-way arbitration. Inspect
 // every exit through and beyond its curve, never just the first gap.
 bool Detour(Bot b,RRCar[] cars,float from){
  var j=b.trip;var a=b.approach;
  if(a.inside||j.bending||b.passing||b.backUp>0||a.toGate>a.line+1||b.car.speed>.8f||
     b.response.stopped<2.5f+b.response.cautious||a.reroute>0)return false;
  a.reroute=2.8f+b.response.cautious;
  var old=(j.node,j.next,j.direction,j.entry,j.exit,j.remaining,j.cornerLimit,a.blockId);
  var current=j.road;
  bool turning=a.turning;
  if(turning&&!DuplicateArm(current,a.node,b.sign)&&Room(current,j.metres,b.sign)>a.toGate+a.sharedLength+24){
   j.node=-1;j.next=null;j.remaining=j.cornerLimit=float.MaxValue;
   if(ClearExit(b,cars,from,a.toGate+a.sharedLength+14)){
    // SelectBranch ignores the current turn within the last 23 m.
    // Keep a legal exit at a future end of the road.
    SelectBranch(b,a.node);
    a.turning=false;b.planIn=0;return true;
   }
  }
  foreach(var arm in current.path.options){
   if(arm.node!=a.node)continue;
   var next=streets[world.roads[arm.target]];
   current.At(arm.enter,b.sign,out var forward,out _);
   for(int i=0;i<2;i++){
    next.At(arm.exit,1,out var plus,out _);
    int right=V.Dot(Right(forward),plus)>0?1:-1;
    int direction=i==0?right:-right;
    if(old.next==next&&old.direction==direction||Room(next,arm.exit,direction)<22||DuplicateArm(next,a.node,direction))continue;
    float cos=V.Dot(forward,plus*direction);
    if(cos<-.56f||cos>.96f)continue;
    float extra=Max(0,-cos)*6;
    float before=Min(a.toGate-1,Min(11.5f,current.path.width+4.7f)+extra);
    float after=Min(11.5f,next.path.width+4.7f)+extra;
    if(before<5)continue;
    j.node=a.node;j.next=next;j.direction=direction;
    j.entry=arm.enter-b.sign*before;j.exit=arm.exit+direction*after;
    j.remaining=(j.entry-j.metres)*b.sign;
    if(j.remaining<.3f)continue;
    BuildCorner(b);
    if(!ClearExit(b,cars,from,j.remaining+j.arc.length+9))continue;
    a.turning=true;b.planIn=0;return true;
   }
  }
  (j.node,j.next,j.direction,j.entry,j.exit,j.remaining,j.cornerLimit,a.blockId)=old;
  if(j.next!=null)BuildCorner(b);
  return false;
 }
 static RRTurn Nearest(Journey j,int sign,out float gap){
  gap=999;if(j.road.id<0)return null;
  var options=j.road.path.options;int lo=0,hi=options.Length;
  while(lo<hi){
   int mid=(lo+hi)/2;
   if(sign>0?options[mid].enter<j.metres-4:options[mid].enter<=j.metres+4)lo=mid+1;else hi=mid;
  }
  int i=sign>0?lo:lo-1;
  if(i<0||i>=options.Length)return null;
  gap=(options[i].enter-j.metres)*sign;
  return gap<160?options[i]:null;
 }
 // Respect the actual approach, not just the road id. At a split road
 // the continuation of an avenue can have a different number. Only
 // straight and near-side paths from opposite directions can overlap.
 static bool NearSide(Bot b,out V entry){
  var a=b.approach;var j=b.trip;
  entry=default;
  if(a.partner!=0||a.line>14.05f||a.sharedLength>0||a.linked||a.toGate>20||b.passing||
     (!j.bending&&(b.lane<2.83f||Abs(b.offset-b.lane)>.4f)))return false;
  if(j.bending){
   j.arc.At(0,1,out entry,out _);
   if(j.arc.path.width<5.85f*.64f||Abs(b.offset)>.4f)return false;
  }else j.road.At(j.metres+b.sign*a.toGate,b.sign,out entry,out _);
  if(!a.turning)return true;
  if(j.next==null||j.next.path.width<5.85f)return false;
  j.next.At(j.exit,j.direction,out V exit,out _);
  return V.Dot(entry,exit)>.998f||V.Dot(Right(entry),exit)>.998f;
 }
 static bool OncomingSlot(Bot b,Bot first){
  return first!=null&&first!=b&&b.approach.node==first.approach.node&&NearSide(b,out var f)&&NearSide(first,out var g)&&V.Dot(f,g)<-.998f;
 }
 // A two-phase selection considers every car from the same tick. Age wins
 // ties; a blocked exit must not monopolise the intersection indefinitely.
 void SignalPass(RRCar[] cars,float dt,double time){
  foreach(var gate in junctions)gate.Clear(botsById);
  foreach(var b in ai){
   var a=b.approach;a.speedLimit=float.MaxValue;a.red=false;a.signal=0;
   if(b.car.hp<=0||b.car.race!=0||b.road==null){a.Reset(-1);continue;}
   Navigate(b,Pos(b.car));var j=b.trip;
   if(!j.bending){
    var t=Nearest(j,b.sign,out a.toGate);
    if(t==null){a.Reset(-1);continue;}
    if(a.node!=t.node){
     bool clearing=a.node>=0&&junctions[t.node]==junctions[a.node]&&a.inside;
     a.Reset(t.node);a.line=stopLines[(t,b.sign)];a.nextStop=NextStop(j.road,t,b.sign);
     a.linked=clearing;
     foreach(var next in j.road.path.options){
      float span=(next.enter-t.enter)*b.sign;
      if(next.node!=a.node&&span>0&&span<44&&junctions[next.node]==junctions[a.node])a.sharedLength=span;
     }
    }
    a.turning=j.node==a.node&&j.next!=null;
    // The decision is made before the turn-in point, including the
    // extra approach length of an acute turn.
    if(a.turning)a.line=Max(a.line,a.toGate-j.remaining+1.45f);
    a.signal=t.signal;
    if(b.car.kind==1&&t.signal!=0)
     a.red=RRCrossing.Wait(t.signal,time,a.toGate-a.line,b.car.speed,a.admitted);
    if(!a.turning&&a.nextStop<65&&a.sharedLength==0){
     float space=Max(1.5f,a.toGate+a.nextStop-.7f);
     a.speedLimit=Max(4.8f,Sqrt(14*space));
    }
   }else{
    if(a.node!=j.node){a.Reset(j.node);a.line=14;}
    a.turning=true;
   }
   if(a.node<0)continue;
   a.inside=j.bending||a.linked||a.toGate<5||a.toGate<a.line-2&&(a.admitted||a.inside);
   if(j.bending?j.metres>j.arc.length*.72f:a.toGate< -1&&a.sharedLength==0){
    RetainExit(junctions[a.node],b);continue;
   }
   if(!a.inside){
    a.retry=Max(0,a.retry-dt);a.reroute=Max(0,a.reroute-dt);a.scan-=dt;
    if(a.toGate>a.line+52)continue;
    if(b.car.speed<3&&a.toGate<a.line+10)a.wait+=dt;
    if(a.red){a.admitted=false;continue;}
    if(a.scan<=0){
     float from=a.toGate-Min(24,a.line)+2;
     float end=a.turning?j.remaining+j.arc.length+6:a.toGate+12+a.sharedLength;
     a.open=ClearExit(b,cars,from,end)||Detour(b,cars,from);
     a.scan=a.open?.16f:.29f;
    }
    if(!a.open||a.retry>0)continue;
    // Once a driver has waited at the head, let them reserve the NEXT
    // slot while a preceding car is still clearing the shared section.
    // Without that gap a continuous stream of departures can starve this
    // approach. The second pass still demands actual physical clearance.
    if(junctions[a.node].Blocking(b)!=null&&(a.wait<4||a.toGate>a.line+1))continue;
   }
   // A vehicle can already be beyond the line on entry from a nearby
   // merge. If it cannot move, it must let the vehicle in front clear.
   // Other paths still need a swept, unobstructed outlet.
   if(b.response.stopped>.65f&&b.response.leader!=0&&b.limit<.4f){
    // A departing car crosses the waiting driver's sight line briefly.
    // Preserve the next slot until its rear clears, even if the local
    // braking controller also sees it. A stationary blocker still yields.
    var leaving=junctions[a.node].Blocking(b);
    if(leaving==null||leaving.car.id!=b.response.leader||leaving.car.speed<1)continue;
   }
   var gate=junctions[a.node];
   float score=a.inside?-500:a.admitted?-400:a.toGate-a.line-Min(340,a.wait*3);
   if(score>gate.score||score==gate.score&&gate.first!=null&&b.car.id<gate.first.car.id)continue;
   gate.score=score;gate.first=b;
  }
  foreach(var b in ai){
   var a=b.approach;
   if(a.node<0||a.inside||a.toGate>a.line+52)continue;
   var first=junctions[a.node].first;
   bool compatible=first!=null&&!first.passing&&!b.passing&&!first.approach.turning&&!a.turning&&first.road==b.road&&first.approach.node==a.node;
   bool clear=!a.red&&a.open&&a.retry<=0&&junctions[a.node].Blocking(b)==null;
   // A long approach can take several seconds to reach the turning
   // point. Share that time with one waiting follower from the same
   // lane, but only after the leader has moved and both paths are open.
   // Turning leaders have exclusive use of the junction. No opposing
   // straight-through privilege applies while such a pair is entering.
   if(clear&&first!=null&&first!=b&&first.approach.turning&&first.approach.node==a.node&&
      first.road==b.road&&first.sign==b.sign&&!first.passing&&!b.passing&&
      first.car.speed>2&&first.approach.inside&&a.toGate<=a.line+10&&
      (a.partner==first.car.id||a.partner==0&&first.approach.partner==0&&a.wait>1.2f)){
    float gap=a.toGate-first.approach.toGate;
    if(gap>6.9f&&gap<16&&Abs(b.offset-first.offset)<1.25f){
     if(a.partner!=0||b.response.leader==first.car.id){
      first.approach.partner=b.car.id;a.partner=first.car.id;
      compatible=true;
     }
    }
   }
   bool ready=clear&&(first==b||compatible||OncomingSlot(b,first));
   a.held=ready&&b.car.speed<.25f?a.held+dt:0;
   if(a.held>1.15f){a.retry=.7f;a.wait=0;ready=false;}
   a.admitted=ready;
   if(ready)continue;
   float space=Max(0,a.toGate-a.line);
   a.speedLimit=Min(a.speedLimit,space<.09f?0:Min(space*2,Sqrt(14*space)));
  }
 }
}
