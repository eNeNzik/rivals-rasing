#if RR_VERIFY || RR_BOT
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Rivals {
 float CostaLamp(out int lamp){
  V reported=XZ(-441.66f,1267.84f);
  float near=999;lamp=-1;
  foreach(var pair in loose){
   if(barriers[pair.Key].kind!="lamp")continue;
   float d=Flat(pair.Value.basePos-reported).magnitude;
   if(d<near){near=d;lamp=pair.Key;}
  }
  Ensure(lamp>=0&&near<6,"Costa Verde lamp "+near);
  float where=0;near=999;
  for(int j=0;j<Current.path.Length;j++){
   float d=Flat(Current.path[j]-reported).magnitude;
   if(d<near){near=d;where=Current.distance[j];}
  }
  return where;
 }
 void GridPosition(Vehicle b,float distance,float lane,float pace){
  b.nextRing=1;
  while(b.nextRing<Current.gates&&Current.distance[Current.Gate(b.nextRing)]<distance)b.nextRing++;
  b.travel=distance;b.offset=b.lane=b.laneGoal=lane;b.roadSpeed=b.pace=pace;
  b.Show(EventPoint(distance,lane,out Q q,true),q,0,0);
  b.trackDir=Flat(q*V.forward).normalized;b.beforeMove=b.position;
 }
 Vehicle RaceJam(float where,bool shut){
  EmptyStreet();
  var b=Make(0,1);b.inEvent=true;rivals.Add(b);
  GridPosition(b,where-59,2.36f,26);
  // Four wrecks leave a 2.72 m gap. A fifth closes the centre.
  for(int i=-2;i<=2;i++){
   if(i==0&&!shut)continue;
   var w=Make(0,2,civilianNames[5]);
   GridPosition(w,where,i*2.36f,0);
   w.hp=0;w.heading=w.trackDir;salvage.Add(w);
  }
  V spectator=EventPoint(where-85,0,out Q q,true);
  PutCar(spectator,q*V.forward);
  return b;
 }
 void CheckRaceDebris(){
  int prev=active,level=difficulty;long done=completed;
  bool hadBots=bots;
  Ensure(!racing,"race debris fixture outside race");
  EmptyStreet();Repair();
  try{
   // Front, rear and standing contact. The small substeps must catch the
   // width of the post even at a 200+ km/h closing speed.
   foreach(int sign in new[]{1,-1}){
    RestoreProps();V p=XZ(511,-2);
    FallenFixture(p,V.forward);
    var body=fallenBodies[0];
    PutCar(Ground(p-V.right*sign*(CarSpec.half+.75f)),V.right);
    vel=V.right*sign*(sign==1?68:11);float incoming=vel.magnitude;
    for(int j=0;j<4;j++){MoveVehicle(V.right,.05f);Fall(.05f);}
    Ensure(vel.magnitude<incoming&&V.Dot(body.shift,V.right)*sign>1,"player debris push "+sign);
    Ensure(FallenAt(p+body.shift,V.right,.1f,.1f),"moved post index");
    for(int j=0;j<100;j++)Fall(.02f);
    V stopped=body.shift;
    vel=V.zero;MoveVehicle(V.right,.05f);Fall(.05f);
    Ensure(body.shift==stopped&&!FallenAt(p,V.right,.1f,.1f),"static post and stale index "+sign);
   }
   RestoreProps();bots=true;completed=63;difficulty=0;
   Begin(1);countdown=0;elapsed=21.52f;
   float where=CostaLamp(out int lamp);
   V center=EventPoint(where,0,out var rot,true),f=Flat(rot*V.forward).normalized;
   var pole=loose[lamp];
   V inward=Flat(center-pole.basePos);
   inward=(inward-f*V.Dot(inward,f)).normalized;
   Ensure(KnockDown(lamp,-inward,inward*45,car),"Costa Verde knockdown");
   Fall(1.2f);
   V roadHit=pole.t.TransformPoint(V.up*5);
   Ensure(Clearance(roadHit)<-1&&FallenAt(roadHit,f,.15f,.15f),"Costa Verde lamp over lane "+roadHit);
   for(int i=0;i<4;i++)GridPosition(rivals[i],where-38-i/2*14,i%2==0?2.22f:-2.22f,30);
   float min=999;
   for(int tick=0;tick<155;tick++){
    TrafficFixtureStep();Fall(.02f);
    foreach(var b in rivals)min=Min(min,b.roadSpeed);
   }
   foreach(var b in rivals)Ensure(b.travel>where+15,"racer stalled at post");
   Ensure(min>12&&pole.debris.shift.magnitude>1,"race lamp must move "+min);
   Debug.Log($"COSTA_LAMP_PASS 4/4 speedMin={min:F2} shift={pole.debris.shift.magnitude:F2} point={pole.basePos}");
   RestoreProps();
   V start=Flat(pole.basePos)+inward*5;
   var v=rivals[0];v.position=start;v.trackDir=-inward;
   var box=new TrafficBox{car=v,start=start,at=Flat(pole.basePos)};box.Align(-inward,Fleet[v.type]);
   Ensure(ClipWorld(box,out _,out _)&&!broken.Contains(lamp),"planning cannot knock over lamp");
   WorldMove(v,pole.basePos,Q.LookRotation(-inward),.05f);
   Ensure(broken.Contains(lamp)&&damage==0,"racer knocks down standing lamp independently");
   foreach(int pace in new[]{26,52})
   foreach(bool shut in new[]{false,true}){
    var b=RaceJam(where,shut);
    GridPosition(b,where-pace*2.08f,2.36f,pace);
    PutCar(EventPoint(where-145,0,out var view,true),view*V.forward);
    int response=-1,dirt=0;float floor=999,side=99,nearest=999;
    for(int j=0;j<340;j++){
     TrafficFixtureStep();Fall(.02f);
     if(b.passing&&response<0)response=j;
     if(b.onDirt)dirt++;
     if(Abs(b.travel-where)<nearest){nearest=Abs(b.travel-where);side=Abs(b.offset);}
     floor=Min(floor,b.roadSpeed);
    }
    Debug.Log($"RACE_GAP pace={pace} closed={shut} delay={response*.02f:F2} dirt={dirt} cross={side:F2} floor={floor:F2} end={b.travel-where:F2} offset={b.offset:F2} hp={b.hp}");
    Ensure(response>=9&&response<=27,"finite response "+response);
    Ensure(b.travel>where+35&&floor>1&&b.hp==1,"stalled or crashed in gap "+shut);
    Ensure(shut?dirt>5&&side>6.45f:side<.34f&&dirt==0,"wrong route "+shut);
    Ensure(!b.onDirt&&Abs(b.offset-b.lane)<.65f,"merge after blockage");
   }
   // Side-by-side entries must not try to use the same shoulder.
   bool repeat=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rrpack")>=0;
   bool trace=repeat||System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rrnet")>=0;
   for(int cycle=0;cycle<(repeat?8:1);cycle++)
   foreach(int hz in (repeat?new[]{15,30,50,60,120,144}:new[]{30,60})){
    RaceJam(where,true);
    for(int i=0;i<4;i++){
     var driver=i==0?rivals[0]:Make(i,i);
     if(i!=0)rivals.Add(driver);
     driver.inEvent=true;
     GridPosition(driver,where-65-i/2*15,i%2==0?2.4f:-2.4f,31);
    }
    float floor=999;
    for(int j=0;j<8*hz;j++){
     TrafficFixtureStep(1f/hz);Fall(1f/hz);
     foreach(var b in rivals){
      floor=Min(floor,b.roadSpeed);
      if(trace&&j%Max(1,hz/4)==0)Debug.Log($"PACK run={cycle} hz={hz} t={j/(float)hz:F2} id={b.type} role={b.driverId} response={b.reaction:F3} d={b.travel-where:F2} side={b.offset:F2} goal={b.laneGoal:F2} v={b.roadSpeed:F2} limit={b.speedLimit:F2} passing={b.passing} loose={b.onDirt} yaw={b.laneAngle:F2}");
     }
    }
    foreach(var b in rivals){
     Debug.Log($"RACE_GAP pack={hz} id={b.type} floor={floor:F2} finish={b.travel-where:F2} offset={b.offset:F2} hp={b.hp}");
     Ensure(b.travel>where+24&&b.hp>0&&!b.onDirt,"four-car jam "+hz+" Hz");
    }
   }
   Record("race_gap_pass","player forward/reverse, four racers, standing and fallen lamp, asphalt gap, dirt detour");
   Debug.Log("RACE_DEBRIS_PASS");
  }finally{
   EmptyStreet();Repair();racing=false;ClearStart();NextGate();
   bots=hadBots;completed=done;active=prev;difficulty=level;
  }
 }
}
#endif
