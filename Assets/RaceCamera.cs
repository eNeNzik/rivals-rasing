using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 const float Arrival=5.25f;
 int cameraFollow=50;
 float arrivalTime,goFlash,gateAmount,orbitOffset,viewY,eyeAim;
 bool chaseReady,nitroLock;
 GameObject startingGrid;
 Transform mast;
 void ClearStart(){
  arrivalTime=goFlash=0;
  if(startingGrid)startingGrid.SetActive(false);
 }
 void Grid(bool cinematic,float lineMetres=0){
  ClearStart();chaseReady=false;
  startingGrid.SetActive(true);
  var p=EventPoint(lineMetres>0?lineMetres:rivals.Count>0?22:4,0,out Q q);
  startingGrid.transform.SetPositionAndRotation(p,q);
  if(echo)echo.SetActive(false);pulse=0;gateAmount=0;
#if !RR_BOT
  startTile.Fit(this,Current.WidthAt(lineMetres>0?lineMetres:4)-.21f,2.03f);
#endif
  cameraMode=0;boost=false;resetHold=0;
  if(!cinematic||rivals.Count==0)return;
  arrivalTime=Arrival;countdown=0;PullUp(0);
 }
 void PullUp(float dt){
  arrivalTime=Max(0,arrivalTime-dt);float t=Arrival-arrivalTime;
  for(int i=0;i<rivals.Count;i++){
   var b=rivals[i];
   int order=i==3?0:i==2?1:i==1?2:3;
   float u=Clamp01((t-.32f*order)/3.78f);
   float d=Lerp(-33-8*order,b.travel,1-Pow(1-u,1.84f));
   float lane=Lerp(Sign(b.lane)*2.8f,b.lane,SmoothStep(0,1,(d-2)/(b.travel-2)));
   Q rot;V pt;
   if(d<0&&active!=0){
    V f=Flat(Current.path[1]-Current.path[0]).normalized;
    pt=Ground(Current.path[0]+f*d+V.Cross(V.up,f)*lane,.04f);rot=Incline(pt,f);
   }else pt=EventPoint(d,lane,out rot);
   V step=Flat(pt-b.body.position);
   float turn=step.sqrMagnitude>.00001f&&dt>0?Clamp(V.SignedAngle(rot*V.forward,step,V.up),-24,24):0;
   b.Show(pt,rot*Q.Euler(0,turn,0),dt>0?step.magnitude/dt:0,turn,dt);
  }
  if(arrivalTime<=0)countdown=3;
 }
 void ArrivalCamera(){
  float t=Arrival-arrivalTime;
  float sweep=SmoothStep(0,1,t/1.42f)-SmoothStep(0,1,(t-2.73f)/2.52f);
  float yaw=angle+167*sweep;
  V p=loc-Q.Euler(0,yaw,0)*V.forward*(7.32f+1.2f*sweep);
  p.y=Max(Height(p.x,p.z)+1.17f,loc.y+2.69f+1.34f*Sin(t*PI/Arrival));
  var lens=cam.transform;lens.position=p;
  lens.LookAt(loc+V.up*.83f+Q.Euler(0,yaw,0)*V.forward*Lerp(5.7f,2,sweep));
  cam.fieldOfView=54+7*sweep;
 }
 float CornerOffset(){
  // Follow changes only the chase camera's yaw. The midpoint retains the original 17° swing.
  float sweep=(100-cameraFollow)*.34f;
  return -sweep*Clamp(spin/56,-1,1)*InverseLerp(2,12,actual);
 }
 float jetLevel;
 void ChasePose(float dt,out V cameraPos,out Q cameraRotation){
  bool snap=!chaseReady;
  float w=snap?1:1-Exp(-dt*9.3f);
  chaseReady=true;
  orbitOffset=cameraFollow==100?0:Lerp(orbitOffset,CornerOffset(),snap?1:1-Exp(-dt*6.3f));
  V f=Q.Euler(0,angle+orbitOffset,0)*V.forward;
  float flight=car.rig.dynamics.rise;
  V p=loc-f*(7.32f+jetLevel*.436f);
  float ground=Ground(p).y;
  float horizon=Ground(loc+f*6).y;
  float dest=loc.y+2.69f+flight*.51f+jetLevel*.11f+Clamp((ground-loc.y)*.76f,-1.8f,2.5f);
  if(Abs(viewY-dest)>4)w=1;
  viewY=Lerp(viewY,dest,w);
  p.y=Max(ground+1.15f,viewY,loc.y+1.04f);
  eyeAim=Lerp(eyeAim,loc.y+.83f+flight*.62f+Clamp((horizon-loc.y)*.62f,-1.28f,1.66f),w);
  cameraPos=p+V.up*shake*Sin(Time.time*89);
  cameraRotation=Q.LookRotation(Flat(loc)+V.up*eyeAim+f*5.7f-p,V.up);
 }
 float ChaseStep(float scaled,float real){
  if(online)return Min(.075f,real);
  return paused||mapOpen||settings?0:Min(.075f,scaled);
 }
 void ChaseCamera(float dt){
  ChasePose(dt,out V p,out Q rotation);
  cam.transform.SetPositionAndRotation(TubeCamera(p+drawResidual),rotation);
  cam.fieldOfView=Lerp(cam.fieldOfView,54+actual*.15f+jetLevel*7.64f,1-Exp(-dt*7.9f));
 }
 void MarkerMotion(){
  if(!racing){ClearStart();return;}
  if(startingGrid.activeSelf&&elapsed>5)startingGrid.SetActive(false);
#if !RR_BOT
  if(startingGrid.activeSelf)startTile.Set(markStamp,Clamp01(5-elapsed));
  if(checkpoint==Current.gates)finishTile.Set(markStamp,1);
#endif
  if(checkpoint>=Current.gates)return;
  gateAmount=SmoothStep(0,1,InverseLerp(89,32,Flat(Goal-loc).magnitude));
  mast.localScale=new V(gateAmount,gateAmount,gateAmount);
#if !RR_BOT
  circle.Set(markStamp,gateAmount);
#endif
 }
 void RaceSignals(){
  if(!racing)return;
  if(arrivalTime>0){
   float u=SmoothStep(0,1,Min(Arrival-arrivalTime,arrivalTime)*3);
   Fill(0,0,1600,61*u,Ink);Fill(0,900-61*u,1600,61*u,Ink);
   RaceText(90,811-34*u,730,70,Current.name.ToUpper(),43,Alpha(White,u));
   Fill(92,851-4*u,473*(1-arrivalTime/Arrival),5,Fire);return;
  }
  if(countdown>0){
   int n=CeilToInt(countdown);
   float t=n-countdown,k=1-SmoothStep(0,1,t*3.8f);
   float d=149+51*k;float y=301-17*k;
   Icon(Ball,800,y,d,Ink);Icon(Hoop,800,y,d+4,Fire);
   Icon(Hoop,800,y,d+24+58*t,Alpha(Gold,1-t));
   RaceText(673,y-82,254,164,n.ToString(),RoundToInt(91+34*k),White,M);
   for(int i=0;i<3;i++)Slab(729+50*i,427,43,10,i<=3-n?Fire:Line,3);
  }else if(goFlash>0){
   float u=1-goFlash/1.12f;
   float a=1-SmoothStep(0,1,(u-.56f)/.44f);
   float x=800-290*(1-SmoothStep(0,1,u*6))+140*(1-a);
   Slab(x-158,232,316,90,Alpha(Mint,a),20);
   for(int i=0;i<3;i++)Slab(x-204+i*14,232,12,90,Alpha(White,a*(.35f+.23f*i)),6);
   RaceText(x-148,224,296,103,T("СТАРТ","GO"),67,Alpha(Deep,a),M);
  }else if(checkpoint<Current.gates&&gateAmount>.01f){
   V v=cam.WorldToViewportPoint(mast.position+V.up*(2.15f*gateAmount+.29f));
   if(v.z<=0||v.x<.04f||v.x>.96f||v.y>.83f||v.y<.13f)return;
   float scale=Min(cam.pixelWidth/1600f,cam.pixelHeight/900f);
   float x=800+(v.x-.5f)*cam.pixelWidth/scale,y=450+(.5f-v.y)*cam.pixelHeight/scale;
   Slab(x-93,y-46,186,39,Alpha(Ink,.9f*gateAmount),8);
   Label(x-92,y-47,184,39,T("ЧЕКПОІНТ","CHECKPOINT"),20,Alpha(Mint,gateAmount),true,M);
  }
 }
}
