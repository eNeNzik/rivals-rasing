using UnityEngine;
using static UnityEngine.Mathf;
using U=UnityEngine.Vector2;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 readonly System.Collections.Generic.List<int> openedCourses=new System.Collections.Generic.List<int>(10);
 float raceClockStamp,splitTime;
 float RaceLag=>online&&raceClockStamp>0?Clamp(Time.realtimeSinceStartup-raceClockStamp,0,.32f):0;
 float ShownTime=>elapsed+(netWaiting?0:RaceLag);
 float RemainingLights=>countdown<=0?0:Max(.003f,countdown-RaceLag);
 void CaptureUnlocks(long before,bool select){
  openedCourses.Clear();
  if(!passed)return;
  for(int i=0;i<meets.Length;i++){
   long need=meets[i].need;
   if(!Open(i)||(before&need)==need||Has(i))continue;
   openedCourses.Add(i);
   if(select&&marked<0)marked=i;
  }
 }
 void RacePanel(){
  var m=Current;
  bool trial=m.seconds>0;
  Color theme=Status(active);
  float clock=trial?Max(0,m.seconds-ShownTime):ShownTime;
  float age=pulse>0?MarkerPhase:1;
  int field=online?Max(1,onlineCount):rivals.Count+1;
  Color timeColor=!trial?Ice:clock<10?Fire:Gold;
  Slab(37,36,429,104,Ink,17);Slab(37,36,25,104,theme,17);
  Icon(Glyph(active),92,67,33,theme);
  RaceText(122,43,185,46,m.name,24,White);
  Label(305,43,135,46,Clock(clock),22,timeColor,true,Rt);
  Fill(75,91,358,1,Alpha(Muted,.27f));
  string place=trial?T("НА ЧАС","TIME TRIAL"):T("МІСЦЕ  ","POS  ")+Clamp(rank,1,field)+" / "+field;
  Label(74,93,124,34,place,17,White,true);
  if(m.laps>1)Label(197,93,106,34,T("КОЛО  ","LAP  ")+m.Lap(checkpoint)+" / "+m.laps,16,Gold,true,M);
  Label(296,93,132,34,T("ТОЧКА  ","GATE  ")+checkpoint+" / "+m.gates,17,Color.Lerp(Mint,Muted,age),true,Rt);
  float along=MyProgress();
  float f=Clamp01(along/m.Length);
  float w=353*f;
  Fill(71,129,353,5,Line);
  Fill(71,129,w,5,theme);
  if(m.gates<=30){
   for(int n=1;n<m.gates;n++)Fill(70+353*m.distance[m.Gate(n)]/m.Length,129,2,5,Deep);
  }else{
   for(int n=1;n<10;n++)Fill(70+35.3f*n,129,2,5,Deep);
  }
  for(int n=1;n<m.laps;n++)Fill(69+353f*n/m.laps,126,4,10,White);
  Fill(69+w,127,5,9,White);
  if(age<1)Fill(71,129,w,5,Alpha(White,.79f*(1-age)));
 }
 void StageCompass(){
  if(countdown>0||netWaiting||goFlash>.6f)return;
  var m=Current;
  int gate=m.Gate(checkpoint);
  float progress=MyProgress();
  float remains=m.distance[gate]-progress;
  float straight=Flat(Goal-loc).magnitude;
  float metres=Max(straight,remains);
  bool final=checkpoint==m.gates;
  float look=Clamp(19+actual*.91f,22,69);
  V next=Goal;
  if(remains>look)next=EventPoint(progress+look,0,out _,true);
  V f=Q.Euler(0,angle,0)*V.forward;
  float a=V.SignedAngle(f,Flat(next-loc),V.up);
  Color hue=final?Gold:Ice;
  float q=1-MarkerPhase;
  RailFrame(674,37,252,66,hue,1,12);
  Slab(683,42,66,56,Alpha(hue,.092f+.19f*q),9);
  Icon(Arrow,716,70,34,hue,a);
  RaceText(748,37,147,64,Distance(metres),31,White,M);
  Fill(693,97,212,3,Line);
  float leg=m.distance[gate]-m.distance[m.Gate(checkpoint-1)];
  Fill(693,97,212*(1-Clamp01(metres/Max(1,leg))),3,hue);
  if(pulse>0&&!lastBand){
   float open=SmoothStep(0,1,MarkerPhase*5)*(1-SmoothStep(0,1,(MarkerPhase-.68f)*3.14f));
   float y=109+9*open;
   bool lap=m.laps>1&&crossedGate%m.gatesPerLap==0;
   RailFrame(710,y-1,180,38,Mint,open,6);
   Slab(713,y+1,174,34,Alpha(Mint,open*.95f),6);
   Icon(Tick,737,y+18,19,Alpha(Deep,open));
   string detail=lap?T("КОЛО  ","LAP  ")+m.Lap(checkpoint):Clock(splitTime);
   Label(755,y,112,36,detail,18,Alpha(Deep,open),true,M);
  }
 }
 void FinishCard(){
  float t=Clamp01(1-resultTime/6);
  float age=6*t;
  float reveal=SmoothStep(0,1,Min(age*3.9f,resultTime*3.8f));
  float x=1109+510*(1-reveal);
  float y=136;
  int count=passed?openedCourses.Count:0;
  bool victory=passed&&(rank==1||Current.seconds>0);
  Color stamp=!passed?Fire:victory?Gold:Mint;
  string what=!passed?T("ЧАС ВИЧЕРПАНО","TIME EXPIRED"):
    victory?T("ПЕРЕМОГА","VICTORY"):T("ФІНІШ","FINISH");
  int pages=Max(1,(count+4)/5);
  int page=Clamp(FloorToInt(t*pages),0,pages-1);
  int n=Min(5,count-page*5);
  float h=n>0?217+n*34:180;
  RailFrame(x-2,y-2,446,h+4,stamp,reveal,0);Fill(x,y,442,h,Ink);Fill(x,y,8,h,stamp);
  Fill(x+8,y,434,62,C(0x1E3042));
  Icon(passed?Flag:Watch,x+41,y+31,32,stamp);
  RaceText(x+72,y+3,239,53,what,26,stamp);
  if(passed&&Current.seconds<=0){
   Slab(x+335,y+10,85,42,stamp,7);
   RaceText(x+337,y+9,80,43,"P"+rank,25,Deep,M);
  }
  Label(x+31,y+70,220,41,Current.name,23,White,true);
  Label(x+245,y+70,172,41,Clock(finishTime),22,Ice,true,Rt);
  Fill(x+30,y+117,388,1,Line);
  float roll=1-Pow(1-Clamp01((age-.14f)/.84f),3);
  Label(x+31,y+119,193,51,T("НАГОРОДА","REWARD"),18,Muted,true);
  RaceText(x+209,y+115,202,57,"+"+RoundToInt(award*roll)+" CR",30,passed?Gold:Muted,Rt);
  if(n>0){
   Fill(x+21,y+178,411,32,Slate);
   Label(x+34,y+178,321,32,T("ВІДКРИТО ПОДІЇ","EVENTS UNLOCKED"),16,Mint,true);
   Label(x+342,y+178,71,32,pages==1?n.ToString():page+1+" / "+pages,17,Muted,true,Rt);
   for(int j=0;j<n;j++){
    int id=openedCourses[page*5+j];float top=y+212+j*34;
    float a=SmoothStep(0,1,(age-.18f-j*.082f)*4);
    Icon(Glyph(id),x+45,top+17,22,Alpha(Status(id),a));
    Label(x+70+26*(1-a),top,199,34,meets[id].name,19,Alpha(White,a),true);
    Label(x+270,top,148,34,FormatMeet(id),15,Alpha(Muted,a),true,Rt);
   }
  }
  Fill(x+8,y+h-4,434*(1-t),4,stamp);
 }
}
