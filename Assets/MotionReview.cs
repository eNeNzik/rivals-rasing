#if RR_VERIFY
using UnityEngine;
using System.Collections;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 IEnumerator ReviewMotion(){
  CheckSprings();
  BeginFrameSet("Dynamics",1600,900,4);
  owned=(1<<Fleet.Length)-1;
  float dt=1f/60;
  foreach(int id in new[]{0,3,11,1}){
   if(driving)ToGarage();
   SelectCar(id);Drive();EmptyStreet();
   V axis=Forward(1);
   string model=Fleet[id].asset;
   int mode=id==0?4:id==3?0:id==11?1:3;
   yield return SetScene(road[1],axis,mode);
   vel=axis*41;actual=41;boost=true;jetLevel=1;
   var g=car.rig;
   car.rig.VisibleDriver(true,false);
   for(int tick=0;tick<21;tick++){
    loc+=vel*dt;SettleRide(axis,dt);ShowOnWheels(41,1,dt);
    TireEffects(dt,false,1,false,axis,V.Cross(V.up,axis));
    RigTick();AtmosphereTick();FlameLights();
    Ensure(activeJets==PortCount(g)&&usedLights==2,"torch count "+model+" "+activeJets+"/"+usedLights);
    yield return null;
   }
   V eye=car.rig.frame.position;
   Q q=car.rig.frame.rotation;
   FrameAt(eye+q*new V(-3.83f,1.16f,-5.84f),eye+V.up*.524f,28.5f);
   ReviewCapture(model+"-jet");
   FrameAt(eye+q*new V(1.68f,.653f,-4.28f),eye+q*new V(.33f,.37f,-CarSpec.half),32);
   ReviewCapture(model+"-ports");
   V pipe=Outlet(g,0);
   Dent(car,ref panel,ref undamaged,axis,axis,-CarSpec.axle,.962f,.689f,false);
   Ensure(V.Distance(pipe,Outlet(g,0))>.007f,"outlet follows bumper "+model);
   Repair();
   Ensure(V.Distance(pipe,Outlet(g,0))<.001f,"outlet restored");
   boost=false;jetLevel=0;FlameLights();
   Ensure(activeJets==0&&usedLights==0,"boost release");
  }
  ToGarage();SelectCar(5);Drive();EmptyStreet();
  foreach(var ground in new[]{Rut.Dirt,Rut.Mud,Rut.Sand,Rut.Water,Rut.Rubber}){
   foreach(var sys in new[]{mud,wash,vapour,chips,splash})sys.Clear();
   Repair();
   bool wet=ground==Rut.Mud||ground==Rut.Water;
   bool loose=ground!=Rut.Rubber&&ground!=Rut.Water;
   V start=loose?(ground==Rut.Sand?XZ(Shore(127)+22,112):XZ(-986,49)):XZ(335,-2.95f);
   V dir=loose?V.forward:V.right;
   yield return SetScene(start,dir,wet?3:0);
   car.rig.VisibleDriver(true,false);
   float v=21;
   if(loose)Soil(car.rig,ground,514);
   else Soil(car.rig,ground,15);
   vel=dir*v;actual=v;
   var sub=car.rig;
   int marks=streakCount;
   for(int tick=0;tick<43;tick++){
    loc+=vel*dt;SettleRide(dir,dt);ShowOnWheels(v,6,dt);
    TireEffects(dt,!loose&&!wet,1,loose,dir,V.Cross(V.up,dir));
    foreach(var sys in new[]{mud,wash,vapour,chips,splash})sys.Simulate(dt,false,false,false);
    yield return null;
   }
   V eye=sub.frame.position;
   Q q=sub.frame.rotation;
   FrameAt(eye+q*new V(-3.97f,1.64f,-6.31f),eye+q*new V(0,.61f,-1),33.5f);
   ReviewCapture("tyres"+ground);
   FrameAt(eye+q*new V(-4.7f,1.24f,3.49f),eye+q*new V(.1f,.53f,-.66f),35);
   ReviewCapture("front"+ground);
   if(loose)Ensure(sub.soil>.654f&&mud.particleCount>0,"spray "+ground);
   if(ground==Rut.Water)Ensure(splash.particleCount>0&&wash.particleCount>0,"wake");
   if(ground==Rut.Rubber)Ensure(streakCount-marks>20&&(streakCount-marks)%4==0&&vapour.particleCount>0,"skid");
   Debug.Log($"RR_WAKE {ground} dirt={sub.soil:F3} vapour={vapour.particleCount} water={splash.particleCount} solids={chips.particleCount}");
  }
  Ensure(SurfaceRut(new V(7060,396,6010),true)==Rut.Snow,"snow in peaks");
  Repair();Ensure(car.rig.soil==0,"clean after service");
  Debug.Log("RR_MOTION_PASS pitch roll takeoff landing outlets tyres wash");
 }
}
#endif
