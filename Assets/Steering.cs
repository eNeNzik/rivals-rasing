using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 // Resolve a single travelled distance into down-road and across-road
 // components. Lateral velocity must go to zero with the wheels at rest.
 float SteerLane(Vehicle b,float goal,float speed,float dt){
  if(b.cornering){b.laneAngle=0;return speed*dt;}
  bool urgent=b.escapeTime>0||b.attack>0||b.opponent!=null||b.passing&&Contesting(b);
  return TrafficPhysics.Steer(ref b.offset,ref b.laneAngle,goal,speed,dt,b.civil,b.passing,b.rejoining,urgent);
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
  Q pose=Q.RotateTowards(before,eased,dt*TrafficPhysics.YawRate(b.civil));
  float dy=V.SignedAngle(Flat(before*V.forward),Flat(pose*V.forward),V.up);
  float lockAngle=Atan(2*Fleet[b.type].axle*dy*Deg2Rad/Max(.02f,metres))*Rad2Deg;
  b.wheelSteer=MoveTowards(b.wheelSteer,Clamp(lockAngle-b.driftYaw,-33,33),dt*107);
  return pose;
 }
}
