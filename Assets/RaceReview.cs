#if RR_VERIFY
using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 IEnumerator ReviewRace(){
  BeginFrameSet("Stages",1600,900,4);
  SelectCar(0);Drive();EmptyStreet();completed=EventMask;
  void Take(string name){MarkerMotion();PositionLens();ReviewCapture(name,false,true);}
  bots=true;
  for(int k=0;k<3;k++){
   int id=k==0?0:k==1?30:41;
   Begin(id);weather=k==0?0:k==1?1:4;LightSetup();Grid(true);
   for(int j=0;j<6;j++)yield return null;
   for(int j=0;j<315;j++){
    PullUp(1/60f);AdvanceMarker(1/60f);
    if(j%70==66)Take("grid"+k+"-"+(j/70));
   }
   while(arrivalTime>0)PullUp(1/60f);
   for(int j=0;j<3;j++){countdown=2.78f-j;Take("count"+k+"-"+j);}
   countdown=0;goFlash=.8f;Take("go"+k);goFlash=0;
   CancelRace();EmptyStreet();
  }
  bots=false;
  int tested=0;
  foreach(int id in new[]{0,7,11,18,30,32,40,41}){
   Begin(id);countdown=0;elapsed=68;rank=1;
   int lap=Current.gatesPerLap;
   int ring=id==30?2:Clamp(id==41?Current.gates-3:lap+2,1,Current.gates-1);
   checkpoint=ring;NextGate();
   float at=Current.distance[Current.Gate(checkpoint)];
   var sample=EventPoint(at-72,1.51f,out Q face,true);
   int weatherMode=tested%5;
   yield return SetScene(sample,face*V.forward,weatherMode);
   int iter=0;
   foreach(float delta in new[]{64f,25f,10f}){
    var p=EventPoint(at-delta,1.4f,out Q f,true);
    PutCar(p,f*V.forward);chaseReady=false;
    actual=28;vel=f*V.forward*28;
    AdvanceMarker(.24f);Take("ring"+id+"-"+iter++);
   }
   var near=EventPoint(at,1.4f,out Q roll,true);
   PutCar(near,roll*V.forward);chaseReady=false;
   int old=checkpoint;CheckEvent();Ensure(checkpoint==old+1,"cross marker "+id);
   AdvanceMarker(.174f);Take("pulse"+id);AdvanceMarker(1);
   checkpoint=Current.gates;NextGate();
   float end=Current.Length;
   var pos=EventPoint(end-23,1.31f,out Q facing,true);
   yield return SetScene(pos,facing*V.forward,weatherMode);
   Take("line"+id);
   var ready=EventPoint(end-4,0,out Q dir,true);PutCar(ready,dir*V.forward);CheckEvent();
   Ensure(racing,"finish on stripe "+id);
   PutCar(Goal,dir*V.forward);if(id==0)completed=0;
   CheckEvent(ready);Ensure(finished&&passed,"finish on track "+id);
   elapsed=finishTime;resultTime=4.53f;AdvanceMarker(.291f);Take("win"+id);
   if(id==0){resultTime=1.17f;Take("unlocks");}
   completed=EventMask;
   tested++;AdvanceMarker(1);finished=false;
  }
  english=true;Begin(2);elapsed=Current.seconds-.7f;countdown=0;
  Take("timeout");elapsed+=1;CheckEvent();resultTime=4;Take("failed");
  Debug.Log($"SPLITS_PASS locations={tested} formations=3");
 }
}
#endif
