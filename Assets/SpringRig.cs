using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 // The server and the tyre solver operate on the contact frame. The shell,
 // driver, mirrors, plates and cockpit all move relative to it together.
 // This prevents a change of pitch from becoming an extra steering input.
 struct Damper {
  public float value,rate;
  public void Follow(float goal,float w,float damping,float dt){
   rate+=((goal-value)*w*w-2*damping*w*rate)*dt;
   value+=rate*dt;
  }
 }
 struct SpringRig {
  public Damper roll,pitch,bounce;
  public float rise,fallSpeed,airTime,landing;
  public V point;
  float previous,vertical;
  V front;
  bool initialized;
  public void Step(V p,V f,float speed,float dt,float wheelBase){
   V run=p-point;
   if(!initialized||dt<=0||dt>.235f||run.sqrMagnitude>Max(6,Abs(speed)*dt*1.76f)*Max(6,Abs(speed)*dt*1.76f)){
    this=default;point=p;front=f;previous=speed;initialized=true;return;
   }
   // Longitudinal dive under braking, roll toward the outside of the bend.
   float a=Clamp((speed-previous)/dt,-23,19);
   float side=Clamp(speed*(front.z*f.x-front.x*f.z)/dt,-17,17);
   float targetPitch=-a*.079f*Clamp(2.65f/wheelBase,.82f,1.26f);
   float targetRoll=side*.135f;
   float ds=Flat(run).magnitude;
   float expected=V.Dot(Flat(run),Flat(front))*front.y;
   float slopeSpeed=Clamp(expected/dt,-20,20);
   float vStep=Clamp(run.y/dt,-23,23);
   float bump=Clamp((slopeSpeed-vStep)*.005f,-.032f,.031f);
   // Ignore noise on flat ground and discontinuities after network corrections.
   // On a genuine crest let the body and wheels fall until the road catches up.
   landing=MoveTowards(landing,0,dt*5);
   if(ds<.001f&&rise<.0001f)vertical=slopeSpeed;
   bool lift=Abs(speed)>17&&ds>.024f&&vertical-vStep>1.04f&&run.y<vertical*dt-.002f;
   if(rise>0||lift){
    float before=rise;
    fallSpeed=vertical-vStep;
    rise+=vertical*dt-4.905f*dt*dt-run.y;
    vertical-=9.81f*dt;
    airTime+=dt;
    if(rise<=.0001f||rise>2.4f||ds>10){
     if(rise>2.4f){rise=2.4f;vertical=Min(vertical,vStep);}
     else{
      if(before>.001f&&airTime>.085f){
       landing=InverseLerp(1.12f,6.7f,-fallSpeed);
       bounce.rate-=landing*1.99f;
       pitch.rate+=landing*15;
      }
      airTime=rise=0;vertical=slopeSpeed;
     }
    }else{
     targetRoll*=.44f;targetPitch+=Clamp((slopeSpeed-vertical)*.394f,-5.57f,4.85f);
     bump=0;
    }
   }else vertical=Lerp(vertical,slopeSpeed,1-Exp(-dt*21));
   int n=Max(1,CeilToInt(dt*125));
   for(int i=0;i<n;i++){
    float h=dt/n;
    pitch.Follow(targetPitch,13.6f,.659f,h);
    roll.Follow(targetRoll,13f,.711f,h);
    bounce.Follow(bump,18.86f,.548f,h);
   }
   point=p;front=f;previous=speed;
  }
 }
 static void MountChassis(Vehicle v){
  var g=v.rig;
  g.frame=new GameObject("Sprung chassis").transform;
  g.frame.SetParent(v.body,false);g.frame.gameObject.layer=g.panels.gameObject.layer;
  for(int i=v.body.childCount-1;i>=0;i--){
   Transform part=v.body.GetChild(i);
   if(part==g.frame||part.name.StartsWith("Wheel")||part.name.StartsWith("Brake"))continue;
   part.SetParent(g.frame,false);
  }
  for(int i=0;i<4;i++)g.rest[i]=v.wheels[i].localPosition;
 }
 static void RideArt(Vehicle v,float speed,float dt){
  var g=v.rig;
  V f=v.body.forward;
  if(!v.forwardZ)f=-f;
  g.dynamics.Step(v.position,f,speed,dt,2*Abs(g.rest[0].z));
  float y=g.dynamics.rise+Clamp(g.dynamics.bounce.value,-.062f,.047f);
  Q tilt=Q.Euler(g.dynamics.pitch.value,0,g.dynamics.roll.value);
  V pivot=V.up*.415f;
  g.frame.SetLocalPositionAndRotation(pivot-tilt*pivot+V.up*y,tilt);
  if(!g.local){
   float lift=Max(0,g.dynamics.rise-.069f);
   if(lift>0||g.raised){
    for(int i=0;i<4;i++)v.wheels[i].localPosition=g.rest[i]+V.up*lift;
   }
   g.raised=lift>0;
  }
 }
}
