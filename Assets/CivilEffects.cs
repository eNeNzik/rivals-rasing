using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Rivals {
 static float WreckSkid(Vehicle b)=>InverseLerp(.25f,6,b.drift.magnitude+Abs(b.tumble)*.022f);

 // Capture the actual hubs before Show moves the vehicle. The direction of
 // each mark follows that wheel's motion, including a sideways spin.
 void CivilSkid(Vehicle b,V next,Q pose,float start,float end){
  if(start<=0&&end<=0)return;
  Q turn=pose*b.correction*Q.Inverse(b.body.rotation);
  foreach(var wheel in b.wheels){
   V a=wheel.position,c=next+turn*(a-b.position);
   V travel=Flat(c-a);
   if(travel.sqrMagnitude<.000004f||travel.sqrMagnitude>9)continue;
   V side=V.Cross(V.up,travel).normalized;
   bool dirt=LooseRoad((a+c)*.5f);
   Stripe(a,c,side,side,dirt,start,end);
  }
 }

#if RR_VERIFY || RR_BOT
 void CheckCivilEffects(){
  V savedLoc=loc,savedVel=vel;
  float savedTime=tipTime,savedTimer=spawnTimer;
  string savedTip=tip;
  var state=Random.state;
  V f=V.right,r=V.back;
  Ensure(Lane(XZ(456,0),out Edge e,out _)&&e.id==1,"traffic check road");
  var b=Make(civilTypes[0],0,civilianNames[0]);
  b.hp=.51f;b.pace=14;
  Place(b,e,1,2.5f,Ground(e.a+r*2.5f,.04f),f);
  V at=b.position;
  loc=at-r*1.55f;vel=f*14+r*4;
  ContactBot(b,Flat(loc-at),f,r,f,f*14);
  Ensure(b.hp>0&&b.hp<.51f&&b.burn==0&&Abs(b.push)<=1.25f&&b.position==at,"traffic glancing hit");
  loc=at-f*30;
  int first=streakCount;
  Civilian(.02f,b,f,r);
  Ensure(streakCount-first==4,"traffic locked tires");
  b.cool=0;loc=b.position-f*3.55f+r*.44f;vel=f*68;
  ContactBot(b,Flat(loc-b.position),f,r,f,f*14);
  Ensure(b.hp<=0&&b.burn==20&&!b.charred&&b.drift.magnitude<=15.51f,"traffic ignition and impulse");
  at=b.position;loc=at-f*30;
  commuters.Add(b);spawnTimer=1;
  TrafficStep(.02f,f,r);
  Ensure(salvage.Contains(b)&&!commuters.Contains(b),"traffic salvage");
  first=streakCount;
  MoveWreck(b,.02f,f,r);
  Ensure(streakCount-first==4,"wreck skid tracks");
  for(int i=1;i<100;i++)MoveWreck(b,.02f,f,r);
  float distance=Flat(b.position-at).magnitude;
  Ensure(distance>1&&distance<11.3f&&b.drift.sqrMagnitude<.001f,"traffic slide distance");
  loc=at-f*260;
  Burn(b,17.8f);
  Ensure(!b.charred&&b.burn>0,"traffic fire duration");
  Burn(b,.3f);
  Ensure(b.burn==0&&b.charred&&b.rig.burn==1&&b.body.gameObject.activeSelf,"charred civilian body");
  var shell=b.rig.panels.transform.GetComponent<MeshRenderer>();
  Ensure(shell&&shell.GetComponent<MeshFilter>().sharedMesh!=null,"persistent wreck geometry");
#if RR_VERIFY
  // The simulator skips assignment of display materials. The graphical
  // build additionally verifies the material and the per-car burn uniform.
  var soot=new MaterialPropertyBlock();shell.GetPropertyBlock(soot);
  Ensure(vehicleFinish&&System.Array.IndexOf(shell.sharedMaterials,vehicleFinish)>=0&&soot.GetVector("_Condition").w==1,"charred body shader");
#endif
  at=b.position;loc=at-f*3.55f;vel=f*18;b.cool=.2f;
  ContactBot(b,Flat(loc-at),f,r,b.heading,V.zero);
  loc=at-f*30;MoveWreck(b,.02f,f,r);
  Ensure(b.position!=at&&b.charred&&b.hp==0&&b.burn==0,"push charred body");
  // Reproduce Porto Lume: a damaged car resting nose-to-nose with a
  // stopped civilian wreck must be able to move it under sustained throttle.
  foreach(int hz in new[]{30,50,60,120}){
   float dt=1f/hz;
   b.drift=V.zero;b.tumble=b.bumperPressure=0;b.heading=-f;
   b.Show(at,Incline(at,-f),0,0);
   loc=at-f*(CarSpec.half+Fleet[b.type].half+.12f);vel=V.zero;
   V start=loc;
   for(int i=0;i<2*hz;i++){
    vel+=f*(3.6f*dt);loc+=vel*dt;
    MoveWreck(b,dt,f,r);
   }
   float travel=V.Dot(b.position-at,f);
   Ensure(travel>1.35f&&travel<4&&Abs(V.Dot(loc-start,f)-travel)<.05f,"sustained wreck pressure "+hz+" moved "+travel);
   loc=at-f*30;
   for(int i=0;i<hz;i++)MoveWreck(b,dt,f,r);
   Ensure(b.drift.sqrMagnitude<.001f&&b.bumperPressure==0&&b.burn==0,"release wreck pressure");
   Debug.Log($"PUSH_PASS hz={hz} meters={travel:F2}");
  }
  Record("push_pass","nose to nose 30/50/60/120 Hz");
  RemoveAt(salvage,salvage.IndexOf(b));
  Repair();loc=savedLoc;vel=savedVel;tip=savedTip;tipTime=savedTime;spawnTimer=savedTimer;Random.state=state;
  Debug.Log($"CIVIL_EFFECTS_PASS distance={distance:F2} fourTracks=true burn=20 charredPush=true");
  Record("civil_effects_pass","distance="+distance.ToString("F2")+" four wheel marks, 20 s, push");
 }
#endif
#if RR_VERIFY
 Vehicle StageCivilWreck(){
  PutCar(Ground(XZ(704,0),.042f),V.right);cameraMode=0;
  var b=Make(civilTypes[3],2,civilianNames[3]);b.hp=.51f;
  V p=Ground(loc+V.right*5.3f+V.forward*2.4f,.04f);
  V dir=(V.back+V.right*.42f).normalized;
  b.Show(p,Incline(p,dir),0,0);
  HitBot(b,V.right,dir,26);
  b.drift=V.right*5+V.back*10;b.tumble=57;
  salvage.Add(b);tipTime=0;
  return b;
 }
#endif
}
