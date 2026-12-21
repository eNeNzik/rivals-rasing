using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Rivals {
 // Velocity stays in world space. Work on its tyre-frame components, then
 // integrate yaw separately so turning the wheels cannot rotate momentum.
 const float LooseLimit=.62f;
 float breakaway,spinOut,spinStart;
 void Tyres(float dt,float gas,float turn,bool brake,bool dirt,float grade,V f,V r,ref float longitudinal,ref float lateral){
  var state=new TireMotion{vel=vel,angle=angle,spin=spin,steer=steer,slip=slip,
   spinStart=spinStart,spinOut=spinOut,breakaway=breakaway};
  state.Step(dt,gas,turn,brake,dirt,grade,f,r,ref longitudinal,ref lateral,
   Acceleration,Braking,TopSpeed,Handling,damage,frontWear,rearWear,boost,weather);
  vel=state.vel;angle=state.angle;spin=state.spin;steer=state.steer;slip=state.slip;
  spinStart=state.spinStart;spinOut=state.spinOut;breakaway=state.breakaway;slide=lateral;
 }
 // One integrator for the player and for a race car on a loose surface.
 // The controller supplies inputs, never a replacement ground speed.
 struct TireMotion {
  public V vel;
  public float angle,spin,steer,slip,spinStart,spinOut,breakaway;
  public void Step(float dt,float gas,float turn,bool brake,bool dirt,float grade,V f,V r,
   ref float longitudinal,ref float lateral,float Acceleration,float Braking,float TopSpeed,
   float Handling,float damage,float frontWear,float rearWear,bool boost,int weather){
   float speed=Abs(longitudinal),pace=vel.magnitude;
   float cross=Abs(lateral)/Max(4,pace);
   float skid=InverseLerp(.115f,.72f,cross)*InverseLerp(4,12,pace);
   slip=MoveTowards(slip,skid,dt*(skid>slip?6:4.2f));
   float scrub=Max(skid,slip*.74f);
   // Steering toward the direction of travel catches the rear. A short
   // impulse from a bump, a parking turn or a straight stop cannot latch.
   bool catchSlide=turn*lateral>1.5f;
   bool loose=pace>10&&longitudinal>1&&cross>(dirt?.53f:.59f)&&-spin*lateral>100;
   if(spinOut==0){
    breakaway=MoveTowards(breakaway,loose&&!catchSlide?1:0,dt*(loose&&!catchSlide?10:18));
    if(breakaway>=.999f){spinOut=-Sign(lateral);spinStart=angle;breakaway=0;}
   }else if(pace<4||spinOut*turn<-.25f||Abs(angle-spinStart)>120||spinOut*lateral>=0){
    spinOut=0;spin*=.52f;
   }
   steer=MoveTowards(steer,turn,dt*(turn==0?5.2f:catchSlide?8.6f:3.2f)*(1-.2f*slip));
   bool stopping=gas*longitudinal<0;
   bool looseReverse=dirt&&gas<0&&!stopping&&!brake;
   float accel=gas*(stopping?Braking:gas>0?Acceleration:5.45f);
   // Reverse has a short fixed gear. The forward wheelspin curve used to
   // halve its starting torque before grass resistance and grade were applied.
   if(dirt)accel*=stopping?.78f:looseReverse?.84f:Lerp(.5f,.77f,InverseLerp(0,22,speed));
   if(!stopping)accel*=1-.75f*scrub;
   float drag=longitudinal*speed*(dirt?.85f:1)*Min(.00183f,(Acceleration-1.1f)/(TopSpeed*TopSpeed));
   float roll=dirt?(gas==0?6.5f+.04f*speed:1.36f):gas==0?2.65f:.69f;
   float drive=accel*(1-.18f*damage-.15f*frontWear)+(boost?7*(1-scrub):0)-drag+grade*6.7f;
   // Fade hill-start torque once the car can manoeuvre. The handbrake
   // and the separate loss of speed in a slide still take precedence.
   if(gas!=0&&!stopping&&!brake){
    float need=roll+(looseReverse?2.45f:1.2f)-Sign(gas)*drive;
    float fade=looseReverse?InverseLerp(3,6,pace):InverseLerp(1.5f,4,pace);
    drive+=gas*Max(0,need)*(1-fade);
   }
   longitudinal+=dt*drive;
   // Opposite pedal first brakes to zero. The next step uses engine
   // torque in the new gear, so a long frame cannot launch on brake force.
   if(stopping&&gas*longitudinal>0)longitudinal=0;
   float slow=(brake?Braking*(dirt?.73f:.56f):roll)+(dirt?13.5f:10.5f)*scrub;
   longitudinal=MoveTowards(longitudinal,0,dt*slow);
   float response=Handling*(dirt?.83f:1)*Clamp01(speed/5)*Sign(longitudinal);
   float desired=steer*response*(brake?108:Lerp(85,30,speed/48))*(1-.33f*slip);
   if(spinOut!=0)desired=spinOut*Lerp(110,198,InverseLerp(4,25,pace));
   spin=Lerp(spin,desired,1-Exp(-dt*(spinOut!=0?10:catchSlide?11:Lerp(7.7f,5.5f,slip))));
   if(turn==0&&steer==0&&spinOut==0)spin=MoveTowards(spin,0,dt*150);
   angle+=spin*dt;
   float grip=brake?(dirt?10:7.4f):dirt?25:weather==3?27:32;
   grip+=(spinOut!=0?6:brake?2:8)*scrub+(catchSlide?9:0);
   lateral=MoveTowards(lateral,0,dt*grip*(1-.14f*rearWear));
   vel=f*longitudinal+r*lateral;
   // Bleed off excess entry speed instead of clipping the first grass frame.
   float cap=TopSpeed*(1-.17f*damage)*(dirt?LooseLimit:1)+(boost&&!dirt?9:0);
   if(longitudinal<0)cap=Max(12.5f,Abs(lateral));
   float allowed=Max(cap,pace-dt*(dirt?17:10));
   if(vel.sqrMagnitude>allowed*allowed){
    float factor=allowed/vel.magnitude;
    vel*=factor;longitudinal*=factor;lateral*=factor;
   }
  }
 }
}
