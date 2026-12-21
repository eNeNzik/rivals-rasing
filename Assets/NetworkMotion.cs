using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Rivals {
 // One monotonic playback clock for the whole field. Delay responds to
 // variation in frame arrivals, not to round-trip ping or frame rate.
 sealed class PlaybackClock {
  public double cursor,latest,arrival;
  public float interval=.06f,jitter;
  public float Delay=>Clamp(interval*1.55f+jitter*2,.065f,.20f);
  public bool ready;
  public bool Frame(double stamp,double now){
   if(double.IsNaN(stamp)||double.IsInfinity(stamp)||ready&&stamp<=latest)return false;
   if(!ready||stamp-latest>.6){
    cursor=stamp-Delay;ready=true;
   }else{
    float span=(float)(stamp-latest);
    interval=Lerp(interval,Clamp(span,.025f,.15f),.12f);
    float variation=Abs((float)(now-arrival)-span);
    jitter=Lerp(jitter,Min(variation,.2f),variation>jitter?.25f:.06f);
   }
   latest=stamp;arrival=now;return true;
  }
  public void Step(float dt){
   if(!ready)return;
   double target=latest-Delay+interval*.5f;
   float pace=Clamp(1+(float)(target-cursor)*3,.83f,1.18f);
   cursor=Math.Min(latest+.04,Math.Max(latest-.32,cursor+Math.Min(dt,.1f)*pace));
  }
 }
 struct NetworkPose {
  public double time;
  public V point;
  public float yaw,speed;
 }
 sealed class TrailBuffer {
  const int Size=14;
  readonly NetworkPose[] poses=new NetworkPose[Size];
  int count,head,warp;
  NetworkPose Back(int k)=>poses[(head-k+Size)%Size];
  public void Add(RRCar car,double stamp){
   NetworkPose next=new NetworkPose{point=XZ(car.x,car.z),time=stamp,yaw=car.yaw,speed=car.speed};
   if(count!=0){
    var prev=Back(0);
    float dt=(float)(stamp-prev.time);
    if(dt<=0)return;
    float limit=6+dt*Max(32,Max(prev.speed,next.speed)*1.65f);
    if(warp!=car.warp||dt>.45f||(next.point-prev.point).sqrMagnitude>limit*limit)count=0;
   }
   warp=car.warp;head=(head+1)%Size;poses[head]=next;count=Min(count+1,Size);
  }
  public NetworkPose Sample(double time){
   var next=Back(0);
   if(count<2)return next;
   if(time>=next.time){
    // Only coast briefly across one late update. Use actual displacement
    // for reverse and sliding cars. Never keep moving a stopped vehicle.
    var prev=Back(1);
    if(next.speed>.1f){
     float dt=(float)(next.time-prev.time);
     V velocity=V.ClampMagnitude((next.point-prev.point)/Max(.001f,dt),next.speed);
     next.point+=V.ClampMagnitude(velocity*Clamp((float)(time-next.time),0,.04f),1.25f);
    }
    return next;
   }
   for(int k=1;k<count;k++){
    var prev=Back(k);
    if(time>=prev.time){
     float t=(float)((time-prev.time)/(next.time-prev.time));
     return new NetworkPose{point=V.Lerp(prev.point,next.point,t),yaw=LerpAngle(prev.yaw,next.yaw,t),
      speed=Lerp(prev.speed,next.speed,t),time=time};
    }
    next=prev;
   }
   return next;
  }
 }
 PlaybackClock playback=new PlaybackClock();
 readonly Dictionary<int,TrailBuffer> historyByCar=new Dictionary<int,TrailBuffer>();
 void BufferTraffic(RRPacket frame){
  if(!playback.Frame(frame.stamp,Time.realtimeSinceStartupAsDouble))return;
  netCars=frame.cars??Array.Empty<RRCar>();
  visibleIds.Clear();
  foreach(var car in netCars){
   if(car.id==userId||car.parked||!float.IsFinite(car.x+car.z+car.yaw+car.speed))continue;
   visibleIds.Add(car.id);
   if(!historyByCar.TryGetValue(car.id,out var buffer))historyByCar[car.id]=buffer=new TrailBuffer();
   buffer.Add(car,frame.stamp);
  }
  expiredIds.Clear();
  foreach(var id in historyByCar.Keys)if(!visibleIds.Contains(id))expiredIds.Add(id);
  foreach(var id in expiredIds)historyByCar.Remove(id);
 }
 V MapPosition(RRCar c)=>historyByCar.TryGetValue(c.id,out var h)?h.Sample(playback.cursor).point:XZ(c.x,c.z);
}
