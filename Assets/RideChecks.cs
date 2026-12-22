#if RR_BOT || RR_VERIFY
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Rivals {
 void CheckRide(){
  CheckSprings();
  int oldHome=home;bool oldBots=bots,oldTraffic=traffic;
  bots=traffic=false;ClearRivals();ClearTraffic();
  Ensure(DragRate(1,.02f)>0&&DragRate(-1,.02f)<0&&DragRate(0,.02f)==0,"mouse direction");
  float bodyJump=0,cameraJump=0,maxAngle=0;
  for(home=0;home<garages.Length;home++){
   foreach(int hz in new[]{30,60,120}){
    float dt=1f/hz;
    FromHome();ExitGarage();float alpha=0;
    Ensure(ExitHudAlpha==0,"hidden HUD");
    while(exitTimer>0){
     AnimateExit(dt);
     Ensure(ExitHudAlpha>=alpha&&ExitHudAlpha<=1,"HUD curve");
     alpha=ExitHudAlpha;
     if(exitTimer>0)ExitCamera(dt);
     else ChaseCamera(dt);
    }
    V root=car.body.position,eye=cam.transform.position;
    Q facing=car.body.rotation,lens=cam.transform.rotation;
    Ensure(Clearance(loc)<0&&alpha==1&&actual<.001f&&vel.sqrMagnitude==0,"exit endpoint "+home);
    Ensure(!Penetration(loc,Q.Euler(0,angle,0)*V.forward,out _,out _,out _),"blocked endpoint "+home);
    Sim(dt,0,0,false,false);ChaseCamera(dt);
    bodyJump=Max(bodyJump,(car.body.position-root).magnitude);
    cameraJump=Max(cameraJump,(cam.transform.position-eye).magnitude);
    maxAngle=Max(maxAngle,Max(Q.Angle(lens,cam.transform.rotation),Q.Angle(facing,car.body.rotation)));
    Ensure(Flat(loc-root).sqrMagnitude<.000001f&&damage==0,"handoff displacement "+home);
   }
  }
  Debug.Log($"HANDOFF_PASS garages={garages.Length} rates=30/60/120 bodyMM={bodyJump*1000:F3} cameraMM={cameraJump*1000:F3} degrees={maxAngle:F3}");
  Ensure(bodyJump<.004f&&cameraJump<.022f&&maxAngle<.18f,"first input frame");
  home=oldHome;
  // Traverse real edge triangles in both directions, including a wheel
  // pair arriving ahead of the other. No collision or AI impulses here.
  int streets=0,shoulders=0;
  float residual=0,maxTilt=0,maxRoll=0;
  foreach(var e in edges){
   bool city=UrbanRoad(e.a.x,e.a.z)>.98f;
   if(city?streets>=12:shoulders>=12)continue;
   V side=V.Cross(V.up,e.dir);
   V at=e.a+side*e.width;
   if(Clearance(at+side*8)<7||Abs(Clearance(at))>.05f)continue;
   if(city)streets++;else shoulders++;
   foreach(int sign in new[]{1,-1}){
    V dir=side*sign;
    for(int mode=0;mode<2;mode++){
     V faceDir=mode==0?dir:e.dir;
     for(int i=0;i<=120;i++){
      V old=loc,grade=rideGrade;
      loc=at+dir*(i*.1f-4)+side*2;
      SettleRide(faceDir,1f/60,i==0);
      if(i>0)residual=Max(residual,Abs(loc.y-old.y-V.Dot(grade,Flat(loc-old))));
      V normal=rideRotation*V.up;
      if(mode==0)maxTilt=Max(maxTilt,Abs(V.Dot(normal,dir)));
      else maxRoll=Max(maxRoll,Abs(V.Dot(normal,dir)));
     }
    }
   }
   if(streets==12&&shoulders==12)break;
  }
  Debug.Log($"RIDE_PASS streets={streets} shoulders={shoulders} residualMM={residual*1000:F2} pitch={maxTilt:F3} roll={maxRoll:F3}");
  Ensure(streets>=8&&shoulders>=8&&residual<.022f&&maxRoll>.01f&&maxTilt>.01f,"curb ride");
  bots=oldBots;traffic=oldTraffic;ResetAt(80);chaseReady=false;
  Record("ride_pass","garages, corners, pavement, shoulder, mouse, HUD");
 }
}
#endif
