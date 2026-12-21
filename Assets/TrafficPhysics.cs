using static System.MathF;

// Shared by Unity and the standalone server. Angles are radians, speeds
// in m/s. The return value is longitudinal travel, not total wheel travel.
internal static class TrafficPhysics {
 static float Clamp(float value,float lo,float hi)=>Max(lo,Min(hi,value));
 static float MoveTowards(float value,float goal,float step)=>value+Clamp(goal-value,-step,step);
 public static float Steer(ref float offset,ref float laneAngle,float goal,float speed,float dt,
   bool civil,bool passing,bool rejoining,bool urgent){
  if(speed<.001f)return 0;
  float error=goal-offset;
  float peak=urgent?8.2f:passing?(civil?5.2f:6.2f):civil?4.3f:5.3f;
  float rate=urgent?11.5f:civil?6.5f:8.4f;
  bool pullOut=(passing||rejoining)&&speed<5&&Abs(error)>3.2f;
  float curvature=Min(pullOut?1/3.45f:1/4.1f,rate/(speed*speed));
  float yawRate=Min(1.04f,speed*curvature);
  // Bound the angle by available distance to straighten out again.
  float maxSin=Min(pullOut?.81f:.72f,peak/speed);
  float desired=Asin(Clamp(error* (urgent?3.3f:2.15f)/speed,-maxSin,maxSin));
  float stopAngle=Acos(1-Clamp(Abs(error)*curvature*.9f,0,.4f));
  float previous=laneAngle;
  laneAngle=MoveTowards(previous,Clamp(desired,-stopAngle,stopAngle),yawRate*dt);
  float mid=(previous+laneAngle)*.5f;
  offset+=speed*dt*Sin(mid);
  return speed*dt*Cos(mid);
 }
 public static float PassingTime(bool civil,float roadSpeed,float distance,float cruise){
  float cap=Max(3,Min(cruise,10)),v=Clamp(roadSpeed,0,cap);
  float accel=civil?3.4f:5.4f;
  float ramp=Min((cap-v)/accel,(Sqrt(v*v+2*accel*distance)-v)/accel);
  return ramp+Max(0,distance-ramp*(v+accel*ramp*.5f))/cap+2.15f;
 }
 public static float AdvanceSpeed(float current,float wanted,bool civil,bool contest,float dt){
  float accel=contest?16:civil?3.4f:5.4f;
  float decel=contest?24:civil?11:14;
  return MoveTowards(current,wanted,(wanted<current?decel:accel)*dt);
 }
 public static float ImpactLoss(float speed){
  float s=Clamp((speed-2)/32,0,1);
  return .02f+.12f*s+.27f*s*s;
 }
 public static float YawRate(bool civil)=>civil?74:86;
}
