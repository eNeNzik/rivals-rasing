using System;
using static System.MathF;

// Shared by the Unity receiver and the deterministic network laboratory.
// Follow the server's monotonic time, never the wall-clock time on either PC.
internal sealed class PlaybackClock {
 public double cursor,latest,arrival;
 public float interval=.05f,jitter;
 public float Delay=>Min(.185f,Max(.062f,interval*1.36f+jitter*1.65f));
 public bool ready;
 public int resyncs;
 double estimate;
 public bool Frame(double stamp,double now){
  if(!double.IsFinite(stamp+now)||ready&&stamp<=latest)return false;
  if(!ready){
   cursor=stamp-Delay;estimate=stamp;ready=true;
  }else{
   float span=(float)(stamp-latest);
   double wait=Math.Max(0,now-arrival);
   if(span<.16f)interval+=.10f*(Min(.12f,Max(.025f,span))-interval);
   float error=Min(.18f,Abs((float)wait-span));
   jitter+=(error>jitter?.19f:.046f)*(error-jitter);
   // Fast packets move the time estimate ahead. A late packet cannot
   // rewind the playback. Ignore the wait time of a transport blackout.
   estimate=Math.Max(stamp,Math.Min(stamp+.17,estimate+Math.Min(wait,.22)));
   if(estimate>stamp)estimate-=Math.Min(estimate-stamp,.002);
  }
  latest=stamp;arrival=now;return true;
 }
 public void Step(float dt){
  if(!ready||dt<=0||!float.IsFinite(dt))return;
  double target=latest-Delay+interval*.5+Math.Min(.024,(estimate-latest)*.16);
  if(latest-cursor>.52){
   // Only a discontinuity in the transport (or a long suspension) can
   // exhaust the entire timeline. Rebase once after the batch, not for
   // each message, and never fast-forward every missing intermediate pose.
   cursor=latest-Delay;estimate=latest;resyncs++;
   return;
  }
  float pace=Min(1.14f,Max(.86f,1+(float)(target-cursor)*3));
  cursor=Math.Min(latest+.04,Math.Max(cursor,cursor+Math.Min(dt,.12f)*pace));
 }
}

internal struct NetworkPose {
 public double time;
 public float x,z,yaw,speed,steering,drift;
 public bool reverse,braking;
#if UNITY_5_3_OR_NEWER
 public UnityEngine.Vector3 point=>new UnityEngine.Vector3(x,0,z);
#endif
}

internal sealed class TrailBuffer {
 const int Size=20;
 readonly NetworkPose[] poses=new NetworkPose[Size];
 int count,head,warp;
 double correctedAt,correctionEnd;
 float residualX,residualZ,residualYaw;
 public int Cuts{get;private set;}
 public bool Contains(double time,int generation)=>count>0&&generation==warp&&
    time>=Back(count-1).time-.006&&time<=Back(0).time+.043;
 NetworkPose Back(int k)=>poses[(head-k+Size)%Size];
 static float Angle(float v)=>v-360*Floor((v+180)/360);
 static float Blend(float a,float b,float t)=>a+(b-a)*t;
 public void Add(RRCar car,double stamp,double cursor=double.NaN){
  if(!double.IsFinite(stamp)||!float.IsFinite(car.x+car.z+car.speed+car.yaw+car.steering+car.drift))return;
  NetworkPose next=new NetworkPose{x=car.x,z=car.z,time=stamp,yaw=car.yaw,speed=car.speed,
    steering=car.steering,drift=car.drift,reverse=car.reverse,braking=car.braking};
  if(count!=0){
   var prev=Back(0);
   float dt=(float)(stamp-prev.time);
   if(dt<=0)return;
   float limit=6+dt*Max(32,Max(prev.speed,next.speed)*1.65f);
   float x=next.x-prev.x,z=next.z-prev.z;
   if(warp!=car.warp||dt>.45f||x*x+z*z>limit*limit){count=0;Cuts++;}
  }
  // A late brake or gear change can replace a small prediction that
  // was already displayed. Reconcile from that exact visible pose.
  // With one known position Sample held that position even if the cursor
  // advanced. Use it as the origin for the very first correction too.
  bool reconcile=count>0&&cursor>Back(count==1?0:1).time;
  var shown=reconcile?Sample(cursor):default;
  if(count==0)correctionEnd=0;
  warp=car.warp;head=(head+1)%Size;poses[head]=next;count=Math.Min(count+1,Size);
  if(reconcile){
   var fresh=Interpolate(cursor);
   residualX=shown.x-fresh.x;residualZ=shown.z-fresh.z;
   residualYaw=Angle(shown.yaw-fresh.yaw);
   correctedAt=cursor;
   correctionEnd=next.speed<.01f&&stamp-cursor>.055?Math.Min(stamp,cursor+.09):cursor+.115;
  }
 }
 // Monotone cubic interpolation rounds normal bends. Velocity at a sign
 // reversal is zero, even for reverse gear or a bumper recoil.
 static float Tangent(float a,float b)=>a*b<=0?0:2*a*b/(a+b);
 static float Curve(float before,float start,float end,float after,float t,float left,float right,bool stop){
  float d=end-start;
  float first=left>0?Tangent((start-before)*left,d):d;
  float last=stop?0:right>0?Tangent(d,(after-end)*right):d;
  return start+t*(first+t*(3*d-2*first-last+t*(first+last-2*d)));
 }
 public NetworkPose Sample(double time){
  var p=Interpolate(time);
  if(p.speed>.001f&&time>=correctedAt&&time<correctionEnd){
   float u=(float)((correctionEnd-time)/(correctionEnd-correctedAt));
   p.x+=residualX*u;p.z+=residualZ*u;p.yaw+=residualYaw*u;
  }
  return p;
 }
 NetworkPose Interpolate(double time){
  if(count==0)return default;
  var next=Back(0);
  if(count<2)return next;
  if(time>=next.time){
   var prev=Back(1);
   if(next.speed>.1f&&!next.braking&&prev.reverse==next.reverse){
    float dt=Max(.001f,(float)(next.time-prev.time));
    float x=next.x-prev.x,z=next.z-prev.z;
    float distance=Sqrt(x*x+z*z);
    float advance=Min(1.25f,Min(distance/dt,next.speed)*Min((float)(time-next.time),.04f));
    float scale=advance/Max(.0001f,distance);
    next.x+=x*scale;next.z+=z*scale;
    next.yaw+=Min(2,Max(-2,Angle(next.yaw-prev.yaw)*scale));
   }
   return next;
  }
  for(int k=1;k<count;k++){
   var prev=Back(k);
   if(time>=prev.time){
    float gap=(float)(next.time-prev.time),t=Min(1,(float)(time-prev.time)/gap);
    var before=k+1<count?Back(k+1):prev;
    var after=k>1?Back(k-2):next;
    float left=k+1<count?gap/(float)(prev.time-before.time):0;
    float right=k>1?gap/(float)(after.time-next.time):0;
    bool stop=next.speed<.01f&&prev.speed>.1f;
    return new NetworkPose{
     x=Curve(before.x,prev.x,next.x,after.x,t,left,right,stop),
     z=Curve(before.z,prev.z,next.z,after.z,t,left,right,stop),
     yaw=prev.yaw+Angle(next.yaw-prev.yaw)*t,
     speed=Blend(prev.speed,next.speed,t),steering=Blend(prev.steering,next.steering,t),
     drift=Blend(prev.drift,next.drift,t),time=time,reverse=t<.5f?prev.reverse:next.reverse,
     braking=t<.5f?prev.braking:next.braking};
   }
   next=prev;
  }
  return next;
 }
}
