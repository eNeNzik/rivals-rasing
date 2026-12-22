using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 V[] garages=new V[4],doors=new V[4],exits=new V[4];
 string[] depots={"Porto","Centro","Riva","Sierra"};
 long completed;int active,home,award,nearMeet=-1,nearGarage=-1,marked=-1;
 bool passed,mapOpen;string resultNote="";
 GameObject checkpointArch;
 Meet Current=>meets[active];
 V Goal=>Current.path[Current.Gate(Clamp(checkpoint,1,Current.gates))];
 bool Has(int i)=>(completed&Bit(i))!=0;
 bool Open(int i)=>(completed&meets[i].need)==meets[i].need;
 string Need(int i){
  string s="";
  for(int j=0;j<meets.Length;j++)if(!Has(j)&&(meets[i].need&Bit(j))!=0)s+=(s==""?"":" + ")+meets[j].name;
  return T("Після ","After ")+s;
 }
 string FormatMeet(int i){
  var a=meets[i];
  return a.seconds>0?T("На час ","Time trial ")+Clock(a.seconds):a.type==Discipline.Lap?T("Кільце","Circuit")+(a.laps>1?" ×"+a.laps:""):a.type==Discipline.Tour?T("Тур","Tour"):T("Спринт","Sprint");
 }
 bool Reserved(V p){
  if(InBore(p,6)||PortAccess(p,.95f))return true;
  foreach(var a in stations)if(Flat(p-a.point).sqrMagnitude<15*15)return true;
  foreach(V g in garages)if(g!=V.zero&&Flat(g-p).sqrMagnitude<24*24)return true;
  return false;
 }
 void GarageSite(int i,int route,float t,int s){
  Route r=routes[route];int n=r.path.Length;
  int j=RoundToInt((n-1)*t);
  for(int k=0;k<140;k++){
   int l=Clamp(j+(k%2==1?1:-1)*(k/2),1,n-2);V a=r.path[l],side=r.Side(l)*s;
   V site=Ground(a+side*(r.width+14));
   if(Clearance(site)<12||Reserved(site))continue;
   garages[i]=site;doors[i]=Ground(a+side*(r.width+4.9f));exits[i]=a;
   Q yaw=Q.LookRotation(side);float deg=yaw.eulerAngles.y;
   void B(string c,float x,float y,float z,float w,float h,float d){
    Part(c,site+yaw*new V(x,y,z),new V(w,h,d),deg);
   }
   for(int sign=-1;sign<=1;sign+=2)B("223143/Concrete",sign*6.15f,1.5f,0,6.7f,10.5f,11);
   B("162332",0,1.5f,5,6,10.5f,1);B("223143/Concrete",0,5.82f,0,6,1.6f,11);
   shutters[i]=Piece(world,"516476/car",site-yaw*V.forward*5.65f+V.up*1.6f,new V(5.65f,6.55f,.24f));shutters[i].rotation=yaw;
   for(int u=0;u<10;u++)Piece(shutters[i],"273747",new V(0,u*.08f-.33f,-.52f),new V(1,.012f,.1f));
   B("162332",0,6.86f,0,20,.58f,12);
   B("3BF6C7/light",0,6.32f,-5.72f,19.6f,.34f,.41f);
   for(int m=-1;m<=1;m++){
    if(m==0)continue;
    B("546372",6*m,1.68f,-5.58f,5.25f,6.1f,.26f);
    for(int b=0;b<9;b++) B("283746",6*m,b*.54f,-5.78f,5.24f,.084f,.22f);
    B("4BFFCA/light",6*m,5.21f,-5.74f,2.4f,.18f,.22f);
   }
   for(int m=-1;m<=1;m+=2)B("3BF6C7/light",m*9.19f,2.45f,-5.67f,.19f,7.44f,.4f);
   B("142032",0,9,0,5.3f,4.9f,.45f);
   foreach(int f in new[]{-1,1}){
    B("55F5C4/light",-1.38f*f,9,f*.26f,.51f,3.35f,.1f);
    B("55F5C4/light",0,10.54f,f*.26f,3.08f,.5f,.1f);
    B("55F5C4/light",0,7.5f,f*.26f,3.08f,.5f,.1f);
    B("55F5C4/light",1.39f*f,8.27f,f*.26f,.51f,1.64f,.1f);
    B("55F5C4/light",.71f*f,9,f*.26f,1.8f,.46f,.1f);
   }
   Block(site,"garage",9.55f,5.84f,deg);return;
  }
  throw new System.Exception("No garage site "+i);
 }
 void Locations(){
  GarageSite(0,1,.026f,-1);GarageSite(1,10,.42f,1);GarageSite(2,7,.51f,-1);GarageSite(3,8,.57f,1);
  ConfigureCourses();
  BuildMarkers();
  checkpointArch.SetActive(false);
 }
 void NextGate(){
  if(!racing)ClearStart();checkpointArch.SetActive(racing);
  if(racing){
   int k=Current.Gate(checkpoint);
   poles.SetActive(checkpoint!=Current.gates);finishBand.SetActive(checkpoint==Current.gates);
   finishBand.transform.localScale=new V(Current.width[k]/6,1,1);
   checkpointArch.transform.SetPositionAndRotation(Goal,Incline(Goal,Current.path[k]-Current.path[k-1]));
  }
 }
 void FindSites(){
  nearMeet=nearGarage=-1;
  for(int i=0;i<meets.Length;i++)if(Flat(loc-meets[i].path[0]).sqrMagnitude<26*26)nearMeet=i;
  for(int i=0;i<doors.Length;i++)if(Flat(loc-doors[i]).sqrMagnitude<19*19)nearGarage=i;
 }
 void Begin(int i){
  if(!Open(i)){Notify(Need(i));return;}
  siteHold=0;paused=false;marked=-1;active=i;racing=true;finished=false;passed=false;elapsed=0;countdown=3;checkpoint=1;rank=1;
  PutCar(Ground(Current.path[0],.045f),Current.path[1]-Current.path[0]);
  ClearTraffic();nitro=1;RefreshBots(true);rank=rivals.Count+1;NextGate();Grid(!testing);tipTime=0;Record("race_start");
 }
 V EventPoint(float d,float lateral,out Q yaw,bool forceCourse=false){
  if((!racing&&!forceCourse)||active==0)return Along(d,lateral,out yaw);
  var m=Current;
  d=Clamp(d,0,m.Length);
  int a=0,b=m.path.Length-1;
  while(b-a>1){int k=(a+b)/2;if(m.distance[k]>d)b=k;else a=k;}
  // A single normal per segment teleported an offset car sideways at
  // each node. Share tangents at knots, including the reversed Marina path.
  float t=InverseLerp(m.distance[a],m.distance[b],d);
  V dir=LaneTangent(m.path,a,b,t,false);
  V point=Ground(V.Lerp(m.path[a],m.path[b],t)+V.Cross(V.up,dir)*lateral,.035f);
  yaw=Incline(point,dir);return point;
 }
 float MyProgress(){
  var m=Current;
  int start=m.Gate(checkpoint-1),end=m.Gate(checkpoint);
  float min=float.PositiveInfinity,at=0;
  for(int j=start;j<=end;j++){
   float d=(loc-m.path[j]).sqrMagnitude;
   if(d<min){at=m.distance[j];min=d;}
  }
  return at;
 }
 void EndEvent(bool success){
  passed=success;finished=true;resultTime=6;racing=false;Cue(success&&(rank==1||Current.seconds>0)?3:4);finishTime=elapsed;
  award=Prize(active,rank,success);unbanked+=award;resultNote="";
  if(success){
   long prev=completed;completed|=Bit(active);
   for(int i=0;i<meets.Length;i++)if(Open(i)&&(prev&meets[i].need)!=meets[i].need){
    resultNote+=(resultNote==""?T("Відкрито  ","Unlocked  "):" + ")+meets[i].name;if(marked<0)marked=i;
   }
   Save();
  }else resultNote=T("Час вичерпано","Out of time");
  ChooseDepartures();FindSites();NextGate();Record(success?"finish":"timeout","award="+award);
 }
 void CheckEvent(){
  if(!racing)return;
  if(Current.seconds>0&&elapsed>Current.seconds){EndEvent(false);return;}
  if(Flat(loc-Goal).sqrMagnitude<Pow(Current.width[Current.Gate(checkpoint)]+1.35f,2)&&!RRGrade.Different(PlaneId(loc,Q.Euler(0,angle,0)*V.forward),PlaneId(Goal,Goal-Current.path[Current.Gate(checkpoint)-1]))){
   PulseGate();
   Record("checkpoint");if(++checkpoint>Current.gates)EndEvent(true);else NextGate();
  }
 }
 void FromHome(){
  if(home==0)ResetAt(0);
  else PutCar(Ground(exits[home],.04f),V.Cross(doors[home]-exits[home],V.up));
  FindSites();
 }
 void SiteKeys(float dt){
  bool gas=Key(KeyCode.W)||Key(KeyCode.UpArrow),stop=Key(KeyCode.S)||Key(KeyCode.DownArrow);
  if(nearGarage>=0&&Tap(KeyCode.G)&&actual<=15/3.6f){EnterDepot(true);return;}
  if(nearMeet<0||!gas||!stop||actual>.75f){siteHold=0;return;}
  siteHold+=dt;if(siteHold>=.85f){siteHold=0;if(online)SendNet(new RRPacket{op="create",n=nearMeet+1});else Begin(nearMeet);}
 }
 void CancelRace(){
  if(online){SendNet(new RRPacket{op="cancel"});return;}
  foreach(var b in rivals)if(!b.done&&b.hp>0){b.done=true;b.attack=0;StartCruise(b,b.body.position,b.body.rotation*Q.Inverse(b.correction)*V.forward);}
  paused=racing=finished=false;checkpoint=0;countdown=0;ChooseDepartures();NextGate();FindSites();Record("cancel");Notify(T("ЗАЇЗД СКАСОВАНО","RACE CANCELLED"));
 }
}
