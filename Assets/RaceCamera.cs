using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using U=UnityEngine.Vector2;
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
 void OpeningTitles(){
  float a=SmoothStep(0,1,Min(Arrival-arrivalTime,arrivalTime)*2.8f);
  float edge=68*a;
  Fill(-1800,-1800,5200,1800+edge,Deep);
  Fill(-1800,900-edge,5200,1800+edge,Deep);
  float x=62-84*(1-a);
  Color type=Status(active);
  Slab(x-3,840,64,50,Alpha(type,a),8);
  Icon(Glyph(active),x+30,865,31,Alpha(Deep,a));
  RaceText(x+82,833,494,60,Current.name.ToUpperInvariant(),34,Alpha(White,a));
  Label(892,840,419,49,FormatMeet(active),23,Alpha(type,a),true,Rt);
  Fill(1341,852,2,26,Alpha(Muted,a));
  RaceText(1367,839,153,51,Distance(Current.Length),26,Alpha(White,a),Rt);
  Fill(63,896,1474*(1-arrivalTime/Arrival),4,Alpha(type,a));
 }
 void StartLights(){
  float left=RemainingLights;
  int n=CeilToInt(left);
  float age=n-left;
  bool green=goFlash>0&&left<=0;
  float t=green?Clamp01(1-goFlash/1.12f):0;
  float lift=green?SmoothStep(0,1,(t-.49f)*1.98f):0;
  float a=1-lift;
  if(a<=0)return;
  float spring=1-SmoothStep(0,1,(green?t*6:age*3.47f));
  float y=Lerp(202,163,lift);
  float width=green?Lerp(284,354,spring):232;
  Color light=green?Mint:Fire;
  float x=800-width*.5f;
  Slab(x-2,y-44,width+4,104,Alpha(Deep,a*.968f),16);
  Slab(x+13,y-40,width-17,89,Alpha(Slate,a*.94f),14);
  Slab(x-2,y-44,19,104,Alpha(light,a),15);
  Slab(x+width-21,y-44,19,104,Alpha(light,a),15);
  for(int k=-1;k<=1;k+=2)for(int h=0;h<3;h++){
   float p=800+(width*.5f+14+17*h)*k;
   float glow=a*Clamp01((green?1:1-age*.69f)-h*.21f);
   Slab(p-12,y-30,24,75,Alpha(light,glow),16);
  }
  if(green){
   RaceText(x+8,y-41,width-22,94,T("СТАРТ","GO"),RoundToInt(62+spring*6),Alpha(Mint,a),M);
  }else{
   RaceText(x+34,y-54-spring*5,width-70,114,n.ToString(),RoundToInt(74+spring*17),White,M);
  }
  // Real-time clock interpolation is only for presentation. The
  // server still decides exactly when online input becomes live.
  Slab(713,y+68,174,48,Alpha(Deep,.975f*a),8);
  for(int j=0;j<3;j++){
   bool lit=green||j<=3-n;
   float p=753+j*47;
   Icon(Ball,p,y+92,35,Alpha(C(0x04080F),a));
   if(!lit){Icon(Ball,p,y+92,24,Alpha(Line,a));continue;}
   Icon(Ball,p,y+92,46+spring*8,Alpha(light,a*(.116f+.18f*spring)));
   Icon(Ball,p,y+92,27,Alpha(light,a));
   Icon(Ball,p,y+90,17,Alpha(White,a*(.28f+spring*.45f)));
  }
 }
 void SplitLegend(){
  bool end=checkpoint==Current.gates;
  float a=end?SmoothStep(0,1,InverseLerp(130,63,Flat(loc-Goal).magnitude)):gateAmount;
  if(a<.01f)return;
  V v=cam.WorldToViewportPoint(Goal+V.up*(.36f+2.02f*a));
  if(v.z<=0||v.x<.054f||v.x>.946f||v.y>.79f||v.y<.147f)return;
  float scale=Min(cam.pixelWidth/1600f,cam.pixelHeight/900f);
  float x=800+(v.x-.5f)*cam.pixelWidth/scale,y=450+(.5f-v.y)*cam.pixelHeight/scale;
  bool lap=!end&&Current.laps>1&&checkpoint%Current.gatesPerLap==0;
  Color c=end?Gold:Mint;
  Slab(x-102,y-45,204,38,Alpha(Deep,a*.857f),7);
  Icon(end||lap?Flag:Target,x-75,y-26,21,Alpha(c,a));
  string title=end?T("ФІНІШ","FINISH"):lap?T("КІНЕЦЬ КОЛА","LAP LINE"):T("ЧЕКПОІНТ","CHECKPOINT");
  Label(x-59,y-46,138,39,title,19,Alpha(c,a),true,M);
  Stroke(new U(x-6,y-5),new U(x,y),2.4f,Alpha(c,a));
  Stroke(new U(x+6,y-5),new U(x,y),2.4f,Alpha(c,a));
 }
 void RaceSignals(){
  if(!racing||!draw)return;
  if(arrivalTime>0)OpeningTitles();
  else if(countdown>0||goFlash>0)StartLights();
  else if(!netWaiting)SplitLegend();
 }
}
