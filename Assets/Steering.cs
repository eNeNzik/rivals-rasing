using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 // Resolve a single travelled distance into down-road and across-road
 // components. Lateral velocity must go to zero with the wheels at rest.
 float SteerLane(Vehicle b,float goal,float speed,float dt){
  if(b.cornering){b.laneAngle=0;return speed*dt;}
  if(speed<.001f)return 0;
  bool urgent=b.escapeTime>0||b.attack>0||b.opponent!=null||b.passing&&Contesting(b);
  float error=goal-b.offset;
  float peak=urgent?8.2f:b.passing?(b.civil?5.2f:6.2f):b.civil?4.3f:5.3f;
  float rate=urgent?11.5f:b.civil?6.5f:8.4f;
  bool pullOut=(b.passing||b.rejoining)&&speed<5&&Abs(error)>3.2f;
  float curvature=Min(pullOut?1/3.45f:1/4.1f,rate/(speed*speed));
  float yawRate=Min(1.04f,speed*curvature);
  // Bound the angle by available distance to straighten out again.
  float maxSin=Min(pullOut?.81f:.72f,peak/speed);
  float desired=Asin(Clamp(error* (urgent?3.3f:2.15f)/speed,-maxSin,maxSin));
  float stopAngle=Acos(1-Clamp(Abs(error)*curvature*.9f,0,.4f));
  float previous=b.laneAngle;
  b.laneAngle=MoveTowards(previous,Clamp(desired,-stopAngle,stopAngle),yawRate*dt);
  float mid=(previous+b.laneAngle)*.5f;
  b.offset+=speed*dt*Sin(mid);
  return speed*dt*Cos(mid);
 }
 // The car points along the path it actually traverses. Steering is the
 // wheel angle for that curvature, including the opposite lock on return.
 Q SteeringPose(Vehicle b,V point,Q tangent,float dt){
  Q before=b.body.rotation*Q.Inverse(b.correction);
  V moved=Flat(point-b.position);
  float metres=moved.magnitude;
  if(metres<.00015f||dt<=0)return before;
  Q facing=metres>.003f?Incline(point,moved):tangent*Q.Euler(0,b.laneAngle*Rad2Deg,0);
  if(b.driftYaw!=0)facing*=Q.Euler(0,b.driftYaw,0);
  // At walking speed the difference of two large world coordinates can
  // oscillate between frames. Trust the road tangent at sub-centimetre steps.
  if(metres<.036f&&b.driftYaw==0)
   facing=Q.Slerp(tangent*Q.Euler(0,b.laneAngle*Rad2Deg,0),facing,InverseLerp(.004f,.036f,metres));
  Q eased=Q.Slerp(before,facing,1-Exp(-dt*38));
  Q pose=Q.RotateTowards(before,eased,dt*(b.civil?74:86));
  float dy=V.SignedAngle(Flat(before*V.forward),Flat(pose*V.forward),V.up);
  float lockAngle=Atan(2*Fleet[b.type].axle*dy*Deg2Rad/Max(.02f,metres))*Rad2Deg;
  b.wheelSteer=MoveTowards(b.wheelSteer,Clamp(lockAngle-b.driftYaw,-33,33),dt*107);
  return pose;
 }
}
