using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 const int GarageCount=RRWorld.Garages;
 readonly V[] garages=new V[GarageCount],doors=new V[GarageCount],exits=new V[GarageCount];
 readonly string[] depots={"Porto","Centro","Riva","Sierra","Pevere","Bellaria","Cima Rosa","San Luca",
  "Vetra","Ferrovia","Montelago","Sereno","Girasole"};
 bool DepotUnlocked(int i)=>i>=0&&i<GarageCount&&Accessible(Zone(doors[i]));
 int HomeChoice(int index)=>DepotUnlocked(index)?index:0;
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
   garages[i]=site;doors[i]=Ground(a+side*(r.width+4.9f));exits[i]=Ground(a+side*(r.width*(r.width>=7?.75f:.5f)));
   Q yaw=Q.LookRotation(side);float deg=yaw.eulerAngles.y;
   BuildDepot(i,site,yaw);
   Block(site,"garage",9.55f,5.84f,deg);return;
  }
  throw new System.Exception("No garage site "+i);
 }
 void Locations(){
  GarageSite(0,1,.026f,-1);GarageSite(1,10,.42f,1);GarageSite(2,7,.51f,-1);GarageSite(3,8,.57f,1);
  // Sites surveyed against level patches beside existing public roads.
  // Preserve 0..3 for existing local saves and dedicated profiles.
  GarageSite(4,133,.3036496f,1);GarageSite(5,49,.9230769f,1);
  GarageSite(6,142,.9478528f,-1);GarageSite(7,154,.6736215f,1);
  GarageSite(8,71,.7863248f,1);GarageSite(9,101,.2564103f,-1);
  GarageSite(10,70,.4285714f,-1);GarageSite(11,184,.6129032f,1);
  GarageSite(12,190,.2626427f,-1);
  home=HomeChoice(home);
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
  float best=26*26;
  for(int i=0;i<meets.Length;i++){
   float dist=Flat(loc-meets[i].path[0]).sqrMagnitude;
   if(dist<best){nearMeet=i;best=dist;}
  }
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
 float MyProgress()=>RaceMetres(loc,checkpoint);
 float RaceMetres(V p,int ring){
  var m=Current;
  int start=m.Gate(ring-1),end=m.Gate(ring);
  float min=float.PositiveInfinity,at=m.distance[start];
  for(int j=start;j<end;j++){
   V segment=m.path[j+1]-m.path[j],from=p-m.path[j];
   float t=Clamp01(V.Dot(from,segment)/Max(.000001f,segment.sqrMagnitude));
   float d=(from-segment*t).sqrMagnitude;
   if(d<min){at=Lerp(m.distance[j],m.distance[j+1],t);min=d;}
  }
  return at;
 }
 bool GateReached(int ring,V before,V after,V heading){
  var m=Current;
  int k=m.Gate(ring);
  V p=m.path[k],along=p-m.path[k-1];
  return TrafficPhysics.GateSweep(before.x,before.z,after.x,after.z,p.x,p.z,
      m.width[k]+1.35f,ring==m.gates,along.x,along.z)
    &&!RRGrade.Different(PlaneId(after,heading),PlaneId(p,along));
 }
 // Measure the movement left after bumps, world contact and separation.
 // The lookahead cursor is not eligible to score points.
 void ScoreField(float driver){
  if(rivals.Count==0)return;
  var m=Current;
  foreach(var b in rivals){
   if(!b.inEvent)continue;
   if(b.done){if(racing)rank++;continue;}
   if(b.hp<=0||b.roam>=0)continue;
   if(GateReached(b.nextRing,b.beforeMove,b.position,b.trackDir)){
    b.nextRing++;
    if(b.nextRing>m.gates){
     b.done=true;StartCruise(b,b.position,b.trackDir);
     if(racing)rank++;
     continue;
    }
   }
   if(racing&&(b.nextRing>checkpoint||b.nextRing==checkpoint&&RaceMetres(b.position,b.nextRing)>driver))rank++;
  }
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
 void CheckEvent()=>CheckEvent(loc);
 void CheckEvent(V previous){
  if(!racing)return;
  if(Current.seconds>0&&elapsed>Current.seconds){EndEvent(false);return;}
  if(GateReached(checkpoint,previous,loc,Q.Euler(0,angle,0)*V.forward)){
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
