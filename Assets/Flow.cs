using UnityEngine;
using V=UnityEngine.Vector3;
using U=UnityEngine.Vector2;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 float resetVisible,siteHold,resultTime,resetHold,resetCool,exitTimer,pulse;
 V exitDir;
 GameObject poles,finishBand,echo;
 Transform Piece(Transform parent,string style,V position,V scale,Mesh shape=null){
  var g=new GameObject(style,typeof(MeshFilter),typeof(MeshRenderer));
  var t=g.transform;t.SetParent(parent,false);t.localPosition=position;t.localScale=scale;
  g.GetComponent<MeshFilter>().sharedMesh=shape??cube;g.GetComponent<MeshRenderer>().sharedMaterial=Mat(style);return t;
 }
 void CloseDoor(){
  exitTimer=0;LiftDoor(home,0);
  if(echo)echo.SetActive(false);pulse=0;
 }
 const float ExitDuration=3.35f;
 void ExitGarage(){
  exitDir=Flat(exits[home]-garages[home]).normalized;
  chaseReady=false;vel=V.zero;spin=steer=0;
  exitTimer=ExitDuration;AnimateExit(0);
 }
 void AnimateExit(float dt){
  dt=Min(exitTimer,dt);exitTimer-=dt;float t=ExitDuration-exitTimer;
  float lift=SmoothStep(0,1,t/1.08f)*(1-SmoothStep(0,1,(t-2.47f)/.88f));
  LiftDoor(home,lift);
  // Distance along a straight, a tangent quarter circle, then a short
  // straight on the lane. The last pose is also the physics start pose.
  const float radius=4f,arc=radius*PI*.5f,runout=.6f;
  V end=exits[home],along=V.Cross(V.up,exitDir);
  float straight=Flat(end-garages[home]).magnitude-1.9f-radius;
  float duration=ExitDuration-.62f,u=Clamp01((t-.62f)/duration);
  float length=straight+arc+runout;
  float d=length*SmoothStep(0,1,u)-straight;
  float theta=Clamp(d,0,arc)/radius;
  float sn=Sin(theta),cs=Cos(theta);
  V dir=exitDir*cs+along*sn;
  V point=end+exitDir*(Min(0,d)+radius*(sn-1))+along*(radius*(1-cs)+Max(0,d-arc));
  float steerAngle=32*SmoothStep(0,1,(d+1)/2)*SmoothStep(0,1,(arc+runout-d)/1.85f);
  float step=dt>0?Flat(point-loc).magnitude:0;
  loc=point;angle=Q.LookRotation(dir).eulerAngles.y;
  actual=length*6*u*(1-u)/duration;
  SettleRide(dir,dt,dt==0);
  ShowOnWheels(dt>0?step/dt:0,steerAngle,dt);
  MotorSound(actual,actual>.6f?1:0,dt);
  if(exitTimer<=0){CloseDoor();FindSites();cam.fieldOfView=54;index=Near(loc);}
 }
 void ExitCamera(float dt){
  float u=SmoothStep(0,1,(ExitDuration-exitTimer-.48f)/(ExitDuration-.48f));
  // Begin at fascia height and move towards the car as the shutter rises.
  float establish=1-SmoothStep(0,1,(ExitDuration-exitTimer)/1.45f);
  V offset=Q.Euler(0,Lerp(14,-90,u),0)*V.forward*(Lerp(8.6f,7.32f,u)+10.65f*establish);
  V pos=loc+Incline(loc,exitDir)*offset+V.up*(Lerp(1.82f,2.69f,u)+Sin(u*PI)*1.35f+1.23f*establish);
  pos.y=Max(pos.y,Height(pos.x,pos.z)+1.08f);
  Q rot=Q.LookRotation(loc+rideRotation*new V(0,.83f+3.57f*establish,5.7f*Pow(u,6))-pos,V.up);
  // Warm the same dampers throughout the shot. Already following the
  // live camera for the last 0.18 seconds, before accepting any input.
  ChasePose(dt,out V follow,out Q heading);
  float blend=SmoothStep(0,1,(.98f-exitTimer)/.8f);
  cam.transform.SetPositionAndRotation(V.Lerp(pos,follow,blend),Q.Slerp(rot,heading,blend));
  cam.fieldOfView=Lerp(Lerp(44,54,u),54,blend);
 }
 void ResetInput(float dt,bool held){
  if(online){OnlineReset(dt,held);return;}
  if(resetCool>0){resetCool=Max(0,resetCool-dt);resetHold=0;return;}
  if(!held||countdown>0){resetHold=0;return;}
  resetHold+=dt;
  if(resetHold>=3){resetHold=0;resetCool=5;ReturnToRoad();}
 }
 void DriverUI(){
  if(racing){
   if(!online&&ActionButton(42,151,191,42,Retry,T("Заново","Restart")+(hints?"  "+BindName(KeyCode.F5):"")))Race();
   if(ActionButton(243,151,212,42,Cross,T("Скасувати","Cancel")+(hints?"  "+BindName(KeyCode.F6):"")))CancelRace();
  }else if(finished){
   float x=1130+475*(1-SmoothStep(0,1,Min(6-resultTime,resultTime)*4));
   Slab(x,151,423,170,Ink);Slab(x,151,10,170,passed?Mint:Fire);
   Icon(passed?Flag:Watch,x+48,195,32,passed?Mint:Fire);
   Label(x+78,167,310,50,Current.name+(Current.seconds>0?"":"    P"+rank),25,White,true);
   Label(x+34,214,350,45,Clock(finishTime)+"    +"+award+" CR",23,Gold,true);
   Label(x+35,260,370,43,resultNote!=""?resultNote:T("Фініш","Finish"),18,Mint,true);
   Fill(x+18,315,391*resultTime/6,3,Ice);
  }
  if(resetVisible>0){
   U p=new U(800,814+131*Pow(1-resetVisible,3));Icon(Ball,p.x,p.y,73,Ink);
   float u=resetCool>0?resetCool/5:resetHold/3;
   if(draw){Use(null);GL.Begin(GL.QUADS);
    for(int j=0;j<60;j++){
     float a=j*PI/30,b=a+.09f;
     Segment(p+new U(Sin(a),-Cos(a))*31,p+new U(Sin(b),-Cos(b))*31,3,j<u*60?(resetCool>0?Gold:Mint):Line);
    }GL.End();
   }
   Label(772,p.y-18,56,36,resetCool>0?CeilToInt(resetCool)+" s":BindName(KeyCode.R),18,White,true,M);
  }
 }
 void BuildMarkers(){
  checkpointArch=new GameObject("Target");poles=new GameObject("Bollards");finishBand=new GameObject("Finish");
  poles.transform.SetParent(checkpointArch.transform,false);finishBand.transform.SetParent(checkpointArch.transform,false);
  echo=new GameObject("Checkpoint pulse");echo.SetActive(false);
  mast=new GameObject("Approach").transform;mast.SetParent(poles.transform,false);
  Piece(mast,"50FFE2/light",V.up*.99f,new V(.14f,1.98f,.14f),pipe);
  Piece(mast,"FAFFFF/light",V.up*2,new V(.26f,.22f,.26f),pipe);
  Piece(mast,"F5FFFE/light",V.up*.18f,new V(.31f,.36f,.31f),pipe);
  for(int i=0;i<44;i++){
   float a=i*PI/22;
   V p=new V(Sin(a)*2.43f,.118f,Cos(a)*2.43f);
   Piece(poles.transform,"45EFCE/light",p,new V(.36f,.044f,.18f)).localRotation=Q.Euler(0,a*Rad2Deg,0);
   Piece(echo.transform,"FFF9AC/light",p,new V(.32f,.13f,.13f)).localRotation=Q.Euler(0,a*Rad2Deg,0);
  }
  for(int i=0;i<24;i++)for(int j=0;j<4;j++)
   Piece(finishBand.transform,(i+j)%2==0?"0C1117":"FFFFFF/light",new V(i*.5f-5.75f,.112f,j*.5f-.75f),new V(.502f,.041f,.502f));
  startingGrid=Instantiate(finishBand);startingGrid.name="Race start";startingGrid.SetActive(false);
 }
 void PulseGate(){
  pulse=.62f;echo.SetActive(true);echo.transform.SetPositionAndRotation(Goal,checkpointArch.transform.rotation);
  if(checkpoint<Current.gates)Cue(5,.28f);
 }
 void WorldMotion(){
  if(!driving||!online&&(paused||mapOpen||settings))return;
  if(pulse>0){
   pulse=Max(0,pulse-Time.deltaTime);float u=1-pulse/.62f;
   echo.transform.localScale=new V(1+u*3,1-u,1+u*3);
   echo.transform.position+=V.up*Time.deltaTime*3.7f;
   if(pulse<=0)echo.SetActive(false);
  }
  Countryside();
 }
}
