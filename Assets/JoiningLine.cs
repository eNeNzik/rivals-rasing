using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 // Arc-length paths keep the joining cars moving through bends instead
 // of translating sideways while they turn. One reusable track per slot.
 sealed class JoiningLine {
  readonly V[] nodes=new V[191];
  readonly float[] metres=new float[191];
  int last;
  public V endForward;
  public Q pose;
  public float length=>metres[last];
  public void Start(V p){
   last=0;nodes[0]=p;
  }
  public void Append(V p){
   float d=Flat(p-nodes[last]).magnitude;
   if(d<.002f)return;
   metres[last+1]=length+d;nodes[++last]=p;
  }
  public V At(float s){
   if(s>=length)return nodes[last]+endForward*(s-length);
   int a=0,b=last;
   while(a+1<b){int m=(a+b)/2;if(metres[m]<s)a=m;else b=m;}
   float t=InverseLerp(metres[a],metres[b],s);
   return V.Lerp(nodes[a],nodes[b],t);
  }
  public V Tangent(float s)=>Flat(At(s+1.28f)-At(s-1.28f)).normalized;
 }
 readonly JoiningLine[] joining={new JoiningLine(),new JoiningLine(),new JoiningLine(),new JoiningLine()};
 float shootSide;
 static float StationAt(Route r,V p){
  float best=float.MaxValue,at=0;
  for(int j=0;j<r.path.Length-1;j++){
   V start=r.path[j],line=Flat(r.path[j+1]-start);
   float u=Clamp01(V.Dot(p-start,line)/Max(.000001f,line.sqrMagnitude));
   float q=Flat(p-start-line*u).sqrMagnitude;
   if(q>=best)continue;
   best=q;at=Lerp(r.metres[j],r.metres[j+1],u);
  }
  return at;
 }
 void AssembleGrid(){
  var m=Current;
  Route before=routes[m.legs==null?(active==3?34:0):m.route];
  float origin=m.legs==null?StationAt(before,loc):m.legs[0].start;
  for(int i=0;i<rivals.Count;i++){
   var b=rivals[i];var line=joining[i];
   // The old Costa Verde T starts on the junction. Arrivals from
   // opposite arms turn into their respective lanes around the player.
   int sign=m.legs!=null?m.legs[0].sign:active==1?(b.lane>0?-1:1):active==5?-1:1;
   float side=Sign(b.lane)*2.96f;
   // Tramonto branches diagonally. The outer pair must finish turning
   // before reaching the stationary car in the middle of the fork.
   bool outer=active==5&&side<0;
   V Incoming(float d,out V dir){
    if(active==0){var p=Along(d,side,out var q);dir=Flat(q*V.forward).normalized;return p;}
    var center=StreetAt(before,origin+d*sign,sign,out dir,out _);
    return center+V.Cross(V.up,dir)*(active==1?.31f:outer?-5.26f:side);
   }
   bool junction=active==1||active==5;
   float reach=30+7.5f*(3-i);
   float start=outer?-16:junction?-11:-3.5f,finish=outer?0:junction?6.3f:2;
   line.Start(Incoming(-reach,out _));
   for(float d=.47f-reach;d<start;d+=.47f)line.Append(Incoming(d,out _));
   V a=Incoming(start,out var f);
   line.Append(a);
   V z=EventPoint(finish,side,out var qEnd,true);
   V g=Flat(qEnd*V.forward).normalized;
   V a1=a+f*(outer?9.15f:active==1?4.08f:-start*.65f);
   V z1=z-g*(outer?7.8f:active==1?3.23f:finish*.65f);
   for(int j=1;j<=35;j++){
    float u=j/35f,t=1-u;
    line.Append(a*t*t*t+3*a1*t*t*u+3*z1*t*u*u+z*u*u*u);
   }
   int count=CeilToInt((b.travel-finish)/.39f);
   for(int j=1;j<=count;j++){
    float u=(float)j/count;
    float offset=Lerp(side,b.lane,SmoothStep(0,1,outer?(u*b.travel-3.1f)/(b.travel-3.1f):u));
    line.Append(EventPoint(Lerp(finish,b.travel,u),offset,out line.pose,true));
   }
   line.endForward=Flat(line.pose*V.forward).normalized;
  }
  shootSide=OrbitSpace(1)>=OrbitSpace(-1)?1:-1;
 }
 int OrbitSpace(int sign){
  int clear=0;
  for(int i=1;i<=36;i++){
   V f=Q.Euler(0,angle+sign*4.6f*i,0)*V.forward;
   for(float r=4;r<=9;r+=.6f)
    if(!BlockedLane(loc-r*f,f,.48f,.39f,false))clear++;
  }
  return clear;
 }
 void PullUp(float dt){
  arrivalTime=Max(0,arrivalTime-dt);
  float t=Arrival-arrivalTime;
  for(int i=0;i<rivals.Count;i++){
   var b=rivals[i];var line=joining[i];
   float u=Clamp01((t-.26f*(3-i))/3.93f);
   float d=line.length*(1-Pow(1-u,1.84f));
   V p=line.At(d),f=line.Tangent(d);
   float end=SmoothStep(0,1,1-(line.length-d)/1.24f);
   f=V.Lerp(f,line.endForward,end).normalized;
   p=DrivenPoint(p,f,Lerp(.035f,active==0?0:.035f,end));
   float velocity=dt>0?Flat(p-b.position).magnitude/dt:0;
   float steer=Clamp(V.SignedAngle(f,line.Tangent(d+Fleet[b.type].axle*2),V.up),-26,26);
   b.Show(p,Q.Slerp(Incline(p,f),line.pose,end),velocity,steer,dt);
  }
  if(arrivalTime<=0)countdown=3;
 }
 void ArrivalCamera(){
  ChasePose(0,out V follow,out Q direction);
  float t=Arrival-arrivalTime;
  float sweep=SmoothStep(0,1,t/1.68f)-SmoothStep(0,1,(t-2.38f)/2.84f);
  float lift=Sin(PI*Clamp01((t-.9f)/4.35f));
  float yaw=angle+shootSide*sweep*Lerp(147,181,SmoothStep(0,1,(t-.76f)/2.18f));
  V f=Q.Euler(0,yaw,0)*V.forward;
  V p=loc-f*(7.32f+1.84f*sweep-2.24f*Sin(PI*sweep));
  p.y=Max(Ground(p).y+1.73f+lift*.44f,loc.y+2.37f+lift*1.54f);
  V look=loc+V.up*(.83f+.19f*lift)+f*Lerp(4.46f,-.385f,sweep);
  float mix=SmoothStep(0,1,Min(t,arrivalTime)/.98f);
  Q rot=Q.Slerp(direction,Q.LookRotation(look-p,V.up),mix);
  cam.transform.SetPositionAndRotation(TubeCamera(V.Lerp(follow,p,mix)),rot);
  cam.fieldOfView=54+mix*(1+3.37f*sweep+4.46f*Sin(PI*sweep));
 }
}
