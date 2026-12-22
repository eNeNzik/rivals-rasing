using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Rivals {
 // Local hubs are captured before any steering or suspension displacement.
 readonly V[] hubs=new V[4];
 float trackHalf,axleHalf;
 V lastRide,rideGrade;
 Q rideRotation;
 void MeasureChassis(){
  for(int j=0;j<hubs.Length;j++)hubs[j]=car.wheels[j].localPosition;
  trackHalf=Abs(hubs[0].x);axleHalf=Abs(hubs[0].z);
 }
 void RestSuspension(){
  car.rig.dynamics=default;car.rig.driveSpeed=0;
  for(int j=0;j<hubs.Length;j++)car.wheels[j].localPosition=hubs[j];
 }
 // Four contact patches define one gently damped plane for the sprung mass.
 // Carry the previous slope forward so a fast climb never leaves the body
 // trailing below the hill. The damper only sees the residual step.
 void SettleRide(V forward,float dt,bool snap=false){
  V f=Flat(forward).normalized,r=V.Cross(V.up,f);
  V front=loc+f*axleHalf,rear=loc-f*axleHalf,side=r*trackHalf;
  float fl=SurfaceHeight(front-side),fr=SurfaceHeight(front+side);
  float rl=SurfaceHeight(rear-side),rr=SurfaceHeight(rear+side);
  float pitch=(fl+fr-rl-rr)/ (4*axleHalf);
  float bank=(fr+rr-fl-rl)/ (4*trackHalf);
  V grade=f*pitch+r*bank;
  float y=(fl+fr+rl+rr)*.25f+.016f;
  V travel=Flat(loc-lastRide);
  if(snap||travel.sqrMagnitude>36){
   car.rig.dynamics=default;
   rideGrade=grade;
  }else{
   float predicted=lastRide.y+V.Dot(travel,rideGrade);
   float weight=1-Exp(-dt*16f);
   y+=Clamp(predicted-y,-.084f,.084f)*(1-weight);
   rideGrade=V.Lerp(rideGrade,grade,weight);
  }
  loc.y=y;lastRide=loc;
  rideRotation=Q.LookRotation(f+V.up*V.Dot(rideGrade,f),V.up-rideGrade);
 }
 void ShowOnWheels(float speed,float steering,float dt){
  var rotation=rideRotation;
  car.rig.driveSpeed=exitTimer>0?actual:V.Dot(vel,rideRotation*V.forward);
  if(online){EasePose(dt);rotation=Q.Euler(0,yawResidual,0)*rotation;}
  car.Show(loc+drawResidual,rotation,speed,steering,dt);
#if !RR_BOT
  // Separate wheel travel keeps inside and outside tyres on the same
  // triangles the player sees, even while the body is rolling.
  var pose=rotation*car.correction;
  float lift=Max(.5f,(pose*V.up).y);
  for(int j=0;j<hubs.Length;j++){
   V mount=hubs[j];
   V foot=loc+pose*Flat(mount);
   float offset=(SurfaceHeight(foot)+.006f-foot.y)/lift;
   float liftHub=car.rig.dynamics.rise;
   mount.y+=Max(liftHub-.073f,Clamp(offset,-.107f,.107f));
   car.wheels[j].localPosition=mount;
   if(car.rig.brakes[j])car.rig.brakes[j].localPosition=mount;
  }
#endif
 }
}
