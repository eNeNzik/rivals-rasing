using static System.MathF;
using V=System.Numerics.Vector2;

sealed partial class Host {
 // Four bytes per impact, up to two impacts in each local quadrant.
 // Angles stay relative to the vehicle, so replay survives rotation, late
 // joins, garage reconnection and loading a saved car on another machine.
 void Stamp(RRCar c,V normal,float axle,float strength,float hp){
  if(c.hp<=0||strength<=0)return;
  Span<byte> buf=stackalloc byte[36];
  int size=0;
  if(c.wear!=null&&(!Convert.TryFromBase64String(c.wear,buf,out size)||size>32||size%4!=0))size=0;
  byte angle=(byte)(int)Round((Turn(Yaw(normal),c.yaw)+180)*255/360);
  int quadrant=(angle+32)/64%4;
  int count=0,index=-1;
  for(int i=0;i<size;i+=4)if((buf[i]+32)/64%4==quadrant){
   if(index<0||buf[i+2]<buf[index+2])index=i;
   count++;
  }
  if(count>=2||size==32){
   if(index<0)index=0;
   strength=Min(1,strength+buf[index+2]/510f);
   buf[(index+4)..size].CopyTo(buf[index..]);
   size-=4;
  }
  buf[size]=angle;buf[size+1]=(byte)Math.Clamp((int)Round(axle*60)+128,0,255);
  buf[size+2]=(byte)Math.Clamp((int)Round(strength*255),1,255);
  buf[size+3]=(byte)Math.Clamp((int)Round((1-hp)*255),0,255);
  c.wear=Convert.ToBase64String(buf[..(size+4)]);
  if(c.id>0)peers[c.id].p.wear=c.wear;
 }
 void TraceBodyDamage(Peer a,V begin,V end,RRPacket m){
  V heading=Dir(m.yaw);
  var spec=Specs(a.car);
  float best=2.1f;
  V normal=V.Zero;float axle=0;
  int n=Math.Max(1,(int)Ceiling(V.Distance(begin,end)));
  for(int i=0;i<=n;i++){
   var p=V.Lerp(begin,end,i/(float)n);
   foreach(var o in Obstacles(p)){
    if(!string.IsNullOrEmpty(o.kind))continue;
    if(o.level!=0&&RRGrade.Different(a.car.level,o.level))continue;
    for(int j=-1;j<=1;j++){
     float ax=spec.wheelbase*j*.5f;
     V point=p+heading*ax;
     V d=point-Pos(o);
     if(o.h>0){
      V f=Dir(o.yaw),r=Right(f);
      d-=f*Math.Clamp(V.Dot(d,f),-o.h,o.h)+r*Math.Clamp(V.Dot(d,r),-o.w,o.w);
     }
     float dist=d.Length()-(o.h>0?0:o.w);
     if(dist>=best)continue;
     best=dist;axle=ax;normal=Unit(d);
    }
   }
  }
  if(normal==V.Zero)return;
  a.lastStatic=Now;
  float severity=Max(.05f,(-.12f+Sqrt(.0144f+1.08f*Max(0,a.p.hp-m.hp-.02f)))/.54f);
  Stamp(a.car,normal,axle,severity,m.hp);
 }
 void Wreck(Peer a){
  var from=a.car;var now=Now;
  // Keep a separate non-player identity. It must stay after the player
  // leaves or drives another car, and must not remain on the scoreboard.
  var body=new RRCar{kind=3,id=--serial,level=from.level,x=from.x,z=from.z,yaw=from.yaw,paint=from.paint,model=from.model,
    hp=0,wear=from.wear,burnUntil=now+20,name=from.name};
  V v=Velocity(from);float speed=v.Length();
  var wreck=new Bot{car=body,slide=Unit(v)*Min(speed*.52f,15.5f),wreckSince=now};
  pendingWrecks.Add(wreck);
 }
 readonly List<Bot> pendingWrecks=new();
 void WriteOff(Bot bot,double now){
  if(bot.car.burnUntil>0)return;
  bot.car.burnUntil=now+20;bot.wreckSince=now;
  bot.response.reservation.Retire();bot.trip.arc=null;
  bot.car.boost=bot.car.reverse=bot.car.braking=false;
  bot.car.drift=0;bot.car.speed=0;
 }
 void CoastWreck(Bot b,float dt,double now){
  var c=b.car;
  WriteOff(b,now);
  c.speed=0;
  float speed=b.slide.Length();
  if(speed<.005f&&Abs(b.tumble)<.05f){b.slide=V.Zero;b.tumble=0;return;}
  float drag=b.pressure>0?1.1f+9.7f*Math.Clamp((speed-2)/3,0,1):10.8f;
  b.pressure=Max(0,b.pressure-dt);
  b.slide*=speed<.001f?0:Max(0,1-drag*dt/speed);
  V p=Pos(c),end=p+b.slide*dt;
  float yaw=c.yaw+b.tumble*dt;
  b.tumble=CopySignSafe(Max(0,Abs(b.tumble)-104*dt),b.tumble);
  if(SolidCar(end,Dir(yaw),Specs(c))&&!SolidCar(p,Dir(c.yaw),Specs(c))){
   b.tumble*=.1f;b.slide=V.Zero;return;
  }
  c.yaw=yaw;
  Props(p,end,c,now);Place(c,end);
 }
 bool SolidCar(V p,V f,RRSpec box){
  foreach(var o in Obstacles(p))if(string.IsNullOrEmpty(o.kind)&&BodyMeets(p,f,box,o))return true;
  return false;
 }
 // Slab test for a complete transit, even if a single TCP movement sample
 // enters and leaves the service lane between two positions.
 static bool ClipSlab(float s,float v,float half,ref float lo,ref float hi){
  if(Abs(v)<1e-6f)return Abs(s)<=half;
  float a=(-half-s)/v,b=(half-s)/v;
  lo=Max(lo,Min(a,b));hi=Min(hi,Max(a,b));return lo<=hi;
 }
 bool EnteredStation(V from,V to){
  float limit=6+V.Distance(from,to);
  foreach(var o in world.pumps){
   if(V.DistanceSquared(to,Pos(o))>limit*limit||Inside(from,o,1.87f,4.85f))continue;
   V f=Dir(o.yaw),r=Right(f),d=from-Pos(o),v=to-from;
   float lo=0,hi=1;
   if(ClipSlab(V.Dot(d,f),V.Dot(v,f),4.85f,ref lo,ref hi)&&ClipSlab(V.Dot(d,r),V.Dot(v,r),1.87f,ref lo,ref hi))return true;
  }
  return false;
 }
 void Service(Peer a){
  if(a.p.hp>=1&&a.car.wear==null)return;
  a.p.hp=a.car.hp=1;a.p.wear=a.car.wear=null;
  // Packets already en route before the service cannot reapply old wear.
  a.epoch++;a.healthEpoch=a.epoch;a.lateCredit=0;a.credit=Max(a.credit,5);
  a.Send(new(){op="repaired",epoch=a.epoch,hp=1});
  Log($"repair #{a.p.id} x={a.car.x:F1} z={a.car.z:F1}");
 }
}
