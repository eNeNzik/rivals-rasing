using System.Numerics;
using System.Runtime.CompilerServices;
using static System.Math;
using V=System.Numerics.Vector2;

sealed partial class Host {
 // The picture sent to the driver has a short interpolation delay. Keep the
 // very same samples, per physical car, for validating that visible contact.
 readonly ConditionalWeakTable<RRCar,TrailBuffer> contactTrails=new();
 void RememberPose(RRCar c,double t){
  if(cfg.serverCollisionCheck||c.ghost||c.parked||c.hp<=0)return;
  contactTrails.GetValue(c,static _=>new TrailBuffer()).Add(c,t);
 }
 bool ConfirmTouch(Peer sender,RRPacket m,V from,double now){
  if(cfg.serverCollisionCheck||m.n==0||m.n==sender.car.id||sender.car.ghost||
     !double.IsFinite(m.stamp)||m.stamp<now-.46||m.stamp>now+.045||
     !float.IsFinite(m.contactX+m.contactZ)||sender.shield>now||Waiting(sender))return false;
  RRCar other=null;
  if(m.n>0){
   if(peers.TryGetValue(m.n,out var p)&&p.driving)other=p.car;
  }else if(botsById.TryGetValue(m.n,out var b)&&ai.Contains(b)){
   other=b.car;
  }
  if(other==null||other.parked||other.hp<=0||other.warp!=m.k||!Collision(sender.car,other)||
     !contactTrails.TryGetValue(other,out var trail)||!trail.Contains(m.stamp,m.k))return false;
  NetworkPose sample=trail.Sample(m.stamp);
  V observed=new(sample.x,sample.z);
  // No damage, force, normal, or remote motion is read from a report.
  // The driver's own pose has passed Move/SweepDriver, including walls.
  // Adjacent overpass levels, chicanes, warps and duplicate hits remain
  // separate even if the same vehicle ID was visible very recently.
  if(V.DistanceSquared(observed,new(m.contactX,m.contactZ))>1.45f*1.45f||
     V.DistanceSquared(observed,Pos(sender.car))>36||
     V.Distance(observed,Pos(other))>2+Max(other.speed,sample.speed)*(float)Max(0,now-m.stamp))return false;
  if(RRGrade.Different(sender.car.level,RRGrade.Floor(sample.x,sample.z,Dir(sample.yaw).X,Dir(sample.yaw).Y,other.level)))return false;
  return CrashFrom(sender.car,other,now,from-observed,display:sample);
 }
}
