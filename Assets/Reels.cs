#if RR_VERIFY
using UnityEngine;
using System.Collections;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 // Camera sweeps are scripted. Vehicle movement, wheel speeds, contact effects,
 // grip and acceleration are sampled from the live client with fixed delta time.
 IEnumerator RoadFilm(){
  BeginFrameSet("Run",1600,900,4);
  owned=(1<<Fleet.Length)-1;
  int counter=0;
  Time.captureFramerate=30;
  for(int j=0;j<4;j++){
   if(driving)ToGarage();
   SelectCar(new[]{0,8,11,3}[j]);Drive();EmptyStreet();
   int sky=new[]{4,3,1,0}[j];
   V origin=new[]{XZ(335,-3),XZ(523,-2),XZ(-172,-2.94f),XZ(620,-2.91f)}[j];
   V dir=V.right;
   yield return SetScene(origin,dir,sky,7);
   float speed=j==0?12:j==1?29:j==2?27:23;
   car.rig.VisibleDriver(true,false);vel=dir*speed;actual=speed;
   Vehicle opponent=null;
   if(j==3){
    opponent=Make(0,1);
    opponent.detail.ForceLOD(0);
    opponent.Show(Ground(origin+dir*19,.014f),Incline(origin,-dir),0,0,0);
    opponent.heading=-dir;opponent.trackDir=-dir;
    opponent.hp=.253f;salvage.Add(opponent);
   }
   const float dt=1/30f;
   for(int i=0;i<105;i++){
    float t=i/104f;
    if(j==3&&i==0)opponent.drift=V.zero;
    DriveFrame(dt,j==3&&i>21?0:j==2&&i>62?-1:j==1?.5f:1,j==2&&i>62&&i<81?-.24f:0,j==2&&i>=65&&i<=78,j==0&&i>=9&&i<89);
    AdvanceLoose(dt);
    yield return null;
    var q=Q.Euler(0,angle,0);
    V center=car.rig.frame.position;
    if(j==0){
     FrameAt(center+q*new V(-3.337f+3.207f*t,.86f+1.35f*t,-5.65f-t*1.62f),
      center+q*new V(0,.84f,t*3.8f),Lerp(29,47,t));
    }else if(j==1){
     float sweep=t*1.587f;
     FrameAt(center+q*new V(-6*Cos(sweep-.719f),1.026f,6*Sin(sweep-.719f)),
      center+q*new V(0,.615f,.25f),33);
    }else if(j==2){
     FrameAt(center+q*new V(4.16f-7.641f*t,1.26f+1.02f*t,-6.78f),center+V.up*.746f,32.9f);
    }else{
     V between=V.Lerp(center,opponent.body.position,.58f);
     V pos=between+V.forward*(-9+.98f*t)+V.up*(1.83f+1.72f*t)+V.right*4.17f*t;
     FrameAt(pos,between+V.up*.757f,Lerp(46,35,t));
    }
    ReviewCapture((counter++).ToString("D4"),true);
   }
   if(opponent!=null)Ensure(opponent.hp==0&&opponent.burn>0,"captured ignition hp="+opponent.hp+" lost="+damage);
   Debug.Log($"RR_RUN {selected} kmh={actual*3.6f:F1} hp={1-damage:F3}");
  }
  Time.captureFramerate=0;
 }
}
#endif