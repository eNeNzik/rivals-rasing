#if RR_VERIFY
using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 IEnumerator ReviewFormations(){
  BeginFrameSet("Formations",1440,810,4);
  SelectCar(0);Drive();EmptyStreet();completed=EventMask;bots=true;
  float turn=0,speed=0,change=0,margin=-20;
  int overlaps=0,worldCopy=0,count=0,view=0;
  var boxes=new TrafficBox[5];
  V[] before=new V[5];
  V[] dir=new V[5];
  const float dt=1/60f;
  for(int id=0;id<meets.Length;id++){
   if(meets[id].seconds>0)continue;
   Begin(id);weather=0;LightSetup();Grid(true);
   Ensure(rivals.Count==4,"grid slots");
   count++;
   for(int j=0;j<4;j++)yield return null;
   boxes[4]=new TrafficBox{car=car,start=Flat(loc),at=Flat(loc)};
   boxes[4].Align(Q.Euler(0,angle,0)*V.forward,CarSpec);
   for(int j=0;j<=315;j++){
    if(j>0)PullUp(dt);
    PositionLens();
    V cameraDir=Flat(cam.transform.forward).normalized;
    if(BlockedLane(cam.transform.position,cameraDir,.162f,.162f,false)){
     if(view++<16)Debug.Log($"GRID_LENS course={id} f={j} p={cam.transform.position}");
    }
    for(int n=0;n<4;n++){
     var b=rivals[n];
     V f=Flat(b.body.rotation*Q.Inverse(b.correction)*V.forward).normalized;
     V p=b.position;
     var box=new TrafficBox{car=b,start=Flat(j>0?before[n]:p),at=Flat(p)};
     box.Align(f,Fleet[b.type]);
     box.half=2.61f;box.width=1.05f;
     margin=Max(margin,Clearance(p));
     if(j>0){
      speed=Max(speed,Flat(p-before[n]).magnitude/dt);
      turn=Max(turn,V.Angle(f,dir[n]));
     }
     if(WorldContact(box,false,out _)){
      if(worldCopy++<14)Debug.Log($"GRID_WORLD course={id} f={j} car={n} p={p}");
     }
     boxes[n]=box;before[n]=p;dir[n]=f;
    }
    for(int i=0;i<4;i++)for(int k=i+1;k<5;k++)
     if(TrafficOverlap(boxes[i],boxes[k],true,out _,out var depth)){
      if(overlaps++<16)Debug.Log($"GRID_CLIP course={id} f={j} car={i} with={k} depth={depth} p={before[i]}");
     }
    if(j==110||((id<6||id==41||id==30)&&(j==38||j==87||j==171||j==227||j==268||j==301)))ReviewCapture("set"+id+"-"+j,false,true);
   }
   while(arrivalTime>0)PullUp(dt);
   foreach(var b in rivals)Ensure(V.Distance(b.position,EventPoint(b.travel,b.lane,out _))<.012f,"alignment "+id);
   V eye=cam.transform.position;Q rot=cam.transform.rotation;
   ChaseCamera(dt);
   float shift=V.Distance(eye,cam.transform.position);
   float tilt=Q.Angle(rot,cam.transform.rotation);
   change=Max(change,shift);
   Ensure(shift<.05f&&tilt<.15f,"grid camera handoff "+id+" "+shift+" "+tilt);
   CancelRace();EmptyStreet();yield return null;
  }
  Debug.Log($"FORMATION_CHECK count={count} overlaps={overlaps} hits={worldCopy} shift={change:F4} turn={turn:F2} speed={speed:F2} edge={margin:F3} lens={view}");
  Ensure(count==31&&view==0&&overlaps==0&&worldCopy==0&&turn<6&&speed<39&&margin<=0,"intro reach");
 }
 // An unmodified race. Record only the opening, the first split, the bends
 // and the finish. Simulate every intervening physics step with the same input.
 IEnumerator RaceFilm(){
  const float dt=1/30f;
  BeginFrameSet("Circuit",1600,900,4);
  Time.captureFramerate=30;
  owned=(1<<Fleet.Length)-1;
  SelectCar(8);Drive();EmptyStreet();completed=EventMask & ~Bit(30) & ~Bit(33);
  difficulty=0;weather=1;LightSetup();
  bots=true;Begin(30);Grid(true);
  Ensure(racing&&rivals.Count==4,"film race start");
  int frameNo=0;
  void RecordFrame(){
   ReviewCapture((frameNo++).ToString("D4"),true,true);
  }
  for(int i=0;i<8;i++)yield return null;
  while(arrivalTime>0){PullUp(dt);yield return null;RecordFrame();}
  while(countdown>0){
   countdown=Max(0,countdown-dt);
   if(countdown==0)goFlash=1.12f;
   yield return null;RecordFrame();
  }
  int cursor=0,old=checkpoint;
  float after=0;
  for(int i=0;i<17600&&racing&&!wrecked;i++){
   ChoosePace(ref cursor,out float gas,out float yaw,out _);
   AdvanceLoose(dt);DriveFrame(dt,gas,yaw,false,false);
   goFlash=Max(0,goFlash-dt);tipTime-=dt;
   if(checkpoint>old){
    if(old==1||old==12)after=1.37f;
    Debug.Log($"FILM_CROSS {old} speed={actual*3.6f:F1} hp={1-damage:F3} time={elapsed:F3}");
    old=checkpoint;
   }
   float left=Flat(Goal-loc).magnitude;
   bool visible=elapsed<=4||after>0||((checkpoint==1||checkpoint==12)&&left<61)||checkpoint>=Current.gates&&left<89||finished;
   if(visible||i%8==0){yield return null;if(visible)RecordFrame();}
   after=Max(0,after-dt);
  }
  Ensure(finished&&passed&&checkpoint>Current.gates,"live race finish "+checkpoint);
  for(int i=0;i<116;i++){
   resultTime-=dt;tipTime-=dt;FindSites();AdvanceLoose(dt);
   DriveFrame(dt,actual>2?-1:0,0,false,false);
   yield return null;RecordFrame();
  }
  Time.captureFramerate=0;
  Debug.Log($"CIRCUIT_PASS frames={frameNo} reward={award} rank={rank} hp={1-damage:F3} time={finishTime:F3}");
 }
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
