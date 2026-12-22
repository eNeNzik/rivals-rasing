using static System.MathF;
using V=System.Numerics.Vector2;

sealed partial class Host {
 // A claim describes a passing corridor, including both transitions. The
 // samples use the server clock, not a client's visual playback delay.
 readonly record struct Slot(V point,V forward,double time);
 sealed class Claim {
  Slot[] memory;
  public Slot[] slots=>memory??=new Slot[96];
  public void Retire(){Release();memory=null;}
  public int count;
  public double until;
  public void Release(){count=0;until=0;}
 }
 sealed class Reflex {
  public readonly Claim reservation=new();
  public float stopped,reverseLock,frustration,react,evade,evadeTarget,mergeWait;
  public double checking,looseUntil,pullOutUntil;
  public int leader,stops,attempts,threat,offeredTo;
  public double offeredUntil;
  public float service;
  public double alert;
  public float cautious;
  public bool fromMiddle,initialized;
  public V mark;
  public double now;
  public void Setup(int id,V p){
   initialized=true;mark=p;
   cautious=((uint)(id*2654435761L)%97)/96f;
  }
 }
 readonly Claim candidateLine=new();
 static float Ease(float v){v=Math.Clamp(v,0,1);return v*v*(3-2*v);}
 bool StaticBlock(Bot b,V q,V f){
  var size=Specs(b.car);
  bool civil=b.car.kind==1;
  foreach(var o in Obstacles(q)){
   if(!string.IsNullOrEmpty(o.kind)&&(!civil||broken.ContainsKey(o.id)))continue;
   if(BodyMeets(q,f,size,o))return true;
  }
  return b.car.race==0&&FallenAt(q,f,size.half,size.width);
 }
 bool SlotTaken(Bot b,V p,V along,double t){
  var spec=Specs(b.car);
  foreach(var other in nearbyClaims){
   var reservation=other.response.reservation;
   for(int i=0;i<reservation.count;i++){
    ref readonly var sample=ref reservation.slots[i];
    if(sample.time>t+1.3)break;
    if(sample.time<t-1.3||V.DistanceSquared(p,sample.point)>49)continue;
    var otherSize=Specs(other.car);
    if(BoxesMeet(p-sample.point,along,spec.half+.6f,spec.width+.22f,sample.forward,otherSize.half,otherSize.width))return true;
   }
  }
  return false;
 }
 readonly List<Bot> nearbyClaims=new();
 void NearbyReservations(Bot b,V p){
  nearbyClaims.Clear();
  foreach(var other in ai){
   if(other==b||other.car.hp<=0||other.response.reservation.until<=b.response.now||!Collision(b.car,other.car))continue;
   if(V.DistanceSquared(Pos(other.car),p)<215*215)nearbyClaims.Add(other);
  }
 }
 // Build and test a candidate without changing any other driver's claim.
 // Predicted times use the same launch acceleration as the actual cars.
 bool Corridor(Bot b,float lane,float length,float seconds,float gap,bool commit){
  var c=b.car;
  var spec=Specs(c);
  bool racing=c.race!=0;
  float blend=Math.Clamp(gap-2.45f,4.2f,Max(7,c.speed*.88f));
  float back=Math.Clamp(length*.24f,5,Max(7,c.speed));
  int count=Math.Clamp((int)Ceiling(length/1.65f)+1,3,candidateLine.slots.Length);
  int k=0;
  for(int i=0;i<count;i++){
   float s=i*length/(count-1);
   V center=Ahead(b,s,out var f,out _);
   float u=Ease(s/blend),v=Ease(1-(length-s)/back);
   float offset=b.offset+(lane-b.offset)*u+(b.lane-lane)*v;
   V p=center+Right(f)*offset;
   float progress=s/Max(1,length);
   float horizon=seconds*(c.speed>7?progress:progress*.58f+.42f*Sqrt(progress));
   double at=b.response.now+horizon;
   if(!commit){
    if(i>0&&StaticBlock(b,p,f))return false;
    if(SlotTaken(b,p,f,at))return false;
    foreach(var o in traffic){
     if(o.ahead< -6&&o.speed<=c.speed)continue;
     // Sample zero is the current pose, not a move. The rear
     // follower may be touching the stationary car. Projecting our
     // body onto the road tangent here creates a fictitious overlap.
     // Require separation motion, then check every future sample.
     if(i==0&&o.ahead< -2.7f&&c.speed<.3f&&o.velocity.LengthSquared()<.0225f&&
        V.Dot(Pos(c)-o.pos,Dir(c.yaw))>spec.half)continue;
     float x=o.ahead+o.speed*horizon;
     if(Abs(x-s)>o.reach+.35f)continue;
     // Use an oriented footprint in tight gaps, including transverse wrecks.
     if(Abs(offset-o.side)>o.radius+.45f)continue;
     if(o.speed< -1&&o.ahead>0)return false;
     if(BoxesMeet(p-(o.pos+o.velocity*horizon),f,spec.half+.06f,spec.width+(racing?.05f:.12f),o.front,o.size.half,o.size.width))return false;
    }
   }else candidateLine.slots[k++]=new(p,f,at);
  }
  if(commit){
   var claim=b.response.reservation;
   Array.Copy(candidateLine.slots,claim.slots,k);
   claim.count=k;claim.until=b.response.now+seconds+.75;
  }
  return true;
 }
 // A vehicle will not repeatedly reverse into a queue or ignore an
 // oncoming car. Clearance behind is checked again at every wheel step.
 void ObserveDelay(Bot b,float dt,double now){
  var r=b.response;var c=b.car;var p=Pos(c);
  if(!r.initialized)r.Setup(c.id,p);
  r.now=now;r.reverseLock=Max(0,r.reverseLock-dt);r.evade=Max(0,r.evade-dt);
  if(c.speed<.45f&&!c.reverse){
   if(r.stopped==0){r.stops++;r.fromMiddle=((c.id*5+r.stops*3)&7)==0;}
   r.stopped+=dt;
  }else if(c.speed>1.5f&&!c.reverse)r.stopped=0;
  if(V.DistanceSquared(r.mark,p)>10*10){
   r.mark=p;r.frustration=0;r.attempts=0;
  }else r.frustration+=dt;
  if(!b.passing&&Abs(b.lane-b.offset)<.3f)r.reservation.Release();
 }
}
