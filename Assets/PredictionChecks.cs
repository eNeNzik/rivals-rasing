#if RR_VERIFY
using System.Collections;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 IEnumerator CheckPrediction(){
  BeginFrameSet("Prediction",1600,900,2);
  SelectCar(0);Drive();EmptyStreet();
  yield return SetScene(road[0],V.forward,0);
  V origin=loc;
  online=true;userId=613;clientLayers=RRTouch.All;LocalTrialTraffic();
  int n=0;float worst=0;
  foreach(int kind in new[]{0,1,2,3}){
   int model=kind==1?4:1;
   var c=new RRCar{id=kind==0?587:-901,model=model,kind=kind,x=origin.x,z=origin.z+6,yaw=0,hp=kind==3?0:1,name="Vela"};
   var b=kind==1?Make(civilTypes[model],2,civilianNames[model]):Make(model,2);
   remote[c.id]=b;
   b.netRole=kind;b.netModel=model;b.netPaint=c.paint;
   (kind==1?commuters:rivals).Add(b);
   foreach(int fps in new[]{12,25,60,144})foreach(int scenario in new[]{0,1,2,3}){
    bool cross=scenario==1,rear=scenario==2,driverIncoming=scenario==3;
    V f=V.forward,other=cross?V.right:driverIncoming?V.back:V.forward;
    var spec=Fleet[b.type];
    float half=kind==1?b.halfBody:spec.half+.06f,width=kind==1?b.sideBody:spec.width;
    float gap=CarSpec.half+.06f+(cross?width:half);
    V approach=rear?-f:f;
    V obstacle=origin+approach*(gap+1.9f);
    c.x=obstacle.x;c.z=obstacle.z;c.yaw=cross?90:driverIncoming?180:0;
    c.speed=driverIncoming?31:0;
    c.warp++;b.predictShift=V.zero;b.reportAt=b.soundAt=b.kickAt=0;
    loc=origin;angle=0;actual=rear?12:68;vel=approach*actual;
    damage=0;drawResidual=V.zero;nextImpactReport=0;
    HoldTrial(c);
    float dt=1f/fps;
    for(int i=0;i<CeilToInt((rear?.42f:.125f)*fps);i++){
     if(driverIncoming)c.z-=31*dt;
     playback.cursor+=dt;
     historyByCar[c.id].Add(c,playback.cursor);
     ShowNetwork(dt);
     DriveFrame(dt,0,0,false,false);
     float overlap=gap-V.Dot(b.position-loc,approach);
     worst=Max(worst,overlap);
     Ensure(overlap<.083f,$"online crossing kind={kind} scenario={scenario} fps={fps} overlap={overlap}");
     Ensure(damage==0&&b.hp==c.hp,"prediction must not submit a second health loss");
    }
    Ensure(V.Dot(vel,approach)<(rear?8:46),"impact did not slow local car");
    if(fps==60&&scenario==0){
     FrameAt(loc+new V(-8.5f,2.7f,-1.8f),loc+new V(0,.79f,2.2f),34);
     ReviewCapture("touch"+kind);
    }
    n++;
   }
   foreach(int option in new[]{0,1,2}){
    loc=origin;vel=V.forward*44;actual=44;c.speed=0;c.z=loc.z+4;c.yaw=0;c.warp++;
    c.ghost=option==1;clientLayers=option==2?0:RRTouch.All^RRTouch.Layer(0,0,0,kind,c.hp==0);
    if(c.ghost)clientLayers=RRTouch.All;
    HoldTrial(c);
    VisibleContacts(loc-V.forward*2,V.forward);
    Ensure(vel.z==44&&loc==origin,"disabled pair must not block "+option);
   }
   clientLayers=RRTouch.All;DropRemote(c.id,b);yield return null;
  }
  LocalTrialTraffic();clientLayers=0;ResetAt(0);CheckPlayback();CheckMenuCamera();online=false;
  Debug.Log("PREDICTION_PASS runs="+n+" max_overlap="+worst+" bypasses=12");
 }
 void HoldTrial(RRCar c){
  var buffer=new TrailBuffer();historyByCar[c.id]=buffer;playback.cursor=1;
  buffer.Add(c,1);netCars=new[]{c};ShowNetwork(.017f);
 }
 void LocalTrialTraffic(){
  trafficInReach.Clear();historyByCar.Clear();netCars=System.Array.Empty<RRCar>();
 }
}
#endif
