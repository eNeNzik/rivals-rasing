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
 public static float RacePace(int difficulty,int slot,float topSpeed){
  int i=slot%4;
  return difficulty>0?topSpeed*(difficulty==1?.84f+i*.037f:1.025f+i*.041f):
   (29.5f+i*1.75f)*(1+Max(0,topSpeed-48)*.014f);
 }
 // The same resource, eligibility and cooldown in a solo and a network race.
 // Returns true only on ignition so presentation can emit its sound once.
 public static bool Expert(float dt,float speed,float corner,int model,float elapsed,float left,
   bool aligned,bool staggered,bool allowed,ref float drift,ref float fuel,ref float burst,
   ref float delay,ref float extra){
  delay=Max(0,delay-dt);
  float turn=speed>16&&aligned&&!staggered?Sign(corner)*Clamp((Abs(corner)-6)/18,0,1):0;
  drift=MoveTowards(drift,turn*17,dt*41);
  if(Abs(drift)>4)fuel=Min(1,fuel+.11f*dt);
  bool start=false;
  if(!allowed||speed<20||Abs(corner)>8||staggered)burst=0;
  else if(fuel>.21f&&burst<=0&&delay<=0&&elapsed>6+2*model%7&&left>50){
   burst=1.36f;delay=9.8f+.62f*model;start=true;
  }
  if(burst>0){burst=Max(0,burst-dt);fuel=Max(0,fuel-dt*.15f);}
  extra=MoveTowards(extra,burst>0?6.9f:0,dt*12);
  return start;
 }
 // True positions on both sides of the physics tick. A marker is a
 // disc. The last one also requires reaching the painted chequered line.
 public static bool GateSweep(float px,float pz,float x,float z,float cx,float cz,
    float radius,bool finish,float dx,float dz){
  float vx=x-px,vz=z-pz,rx=cx-px,rz=cz-pz;
  float ss=vx*vx+vz*vz;
  float t=ss>.000001f?Clamp((vx*rx+vz*rz)/ss,0,1):0;
  float ux=rx-t*vx,uz=rz-t*vz;
  if(ux*ux+uz*uz>radius*radius)return false;
  if(!finish)return true;
  // Allow the front of the car to arrive before its centre, including
  // low-rate snapshots which land several metres past the stripe.
  float reach=1.64f*Sqrt(dx*dx+dz*dz);
  return Min(rx*dx+rz*dz,(cx-x)*dx+(cz-z)*dz)<=reach;
 }
 public static float ImpactLoss(float speed){
  float s=Clamp((speed-2)/32,0,1);
  return .02f+.12f*s+.27f*s*s;
 }
 public static float YawRate(bool civil)=>civil?74:86;
}
