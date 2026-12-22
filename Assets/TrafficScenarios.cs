#if RR_BOT || RR_VERIFY
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 const float testLane=3.2f;
 Vehicle TestDriver(float x,bool civil=true,float pace=14,int sign=1){
  V f=V.right*sign;
  V p=Ground(XZ(x,-testLane*sign),.04f);
  Ensure(Lane(XZ(x+.01f,0),out var edge,out _)&&edge.id==1,"test traffic street");
  var b=civil?Make(1,2,civilianNames[0]):Make(3,4);
  b.pace=pace;Place(b,edge,sign,testLane,p,f);
  // Test longitudinal behaviour on a through route, regardless of RNG.
  b.turnDistance=480;
  if(civil)commuters.Add(b);else rivals.Add(b);
  return b;
 }
 void CheckLightCycle(){
  int held=0;
  foreach(int hz in new[]{20,50,90}){
   EmptyStreet();PutCar(Ground(XZ(393,38)),V.left);
   var test=TestDriver(470,true,14);
   var gate=junctions.Find(a=>Flat(a.center-XZ(520,0)).sqrMagnitude<1);
   Ensure(gate!=null&&gate.phase>0,"central light");
   cityClock=24.15-(gate.phase-1);
   for(int j=0;j<7*hz;j++){
    TrafficFixtureStep(1f/hz);
    Ensure(test.position.x<508.18f,"light incursion "+hz+" "+test.position);
   }
   Ensure(test.position.x>503.7f&&test.roadSpeed<.22f,"red hold "+hz+" "+test.position+" "+test.roadSpeed);
   for(int j=0;j<6*hz;j++)TrafficFixtureStep(1f/hz);
   Ensure(test.position.x>531&&test.hp==1,"start on green "+hz+" "+test.position);
   EmptyStreet();cityClock=24.15-(gate.phase-1);
   var queued=TestDriver(462,true,14);
   for(int j=0;j<7*hz;j++){
    TrafficFixtureStep(1f/hz);
    Ensure(!queued.passing&&queued.offset>2.52f,"overtake into red "+queued.position);
   }
   for(int j=0;j<8*hz;j++)TrafficFixtureStep(1f/hz);
   Ensure(queued.offset>2&&queued.position.x>518&&queued.hp==1,"overtake after green "+queued.position);
   held++;
  }
  EmptyStreet();
  Debug.Log("TRAFFIC_LIGHT_PASS "+held+" red hold and green departures");
 }
 void TrafficFixtureStep(float dt=.02f){
  cityClock+=dt;
  V f=Q.Euler(0,angle,0)*V.forward,r=V.Cross(V.up,f);
  SnapshotTraffic(f);
  foreach(var b in rivals)Opponent(b,dt,f,r,0);
  foreach(var b in commuters)Civilian(dt,b,f,r);
  SeparateTraffic(dt);
  if(racing){rank=1;ScoreField(MyProgress());}
 }
 void EmptyStreet(){
  cityClock=0;
  ClearRivals();ClearTraffic();RestoreProps();vel=V.zero;
  while(salvage.Count>0)RemoveAt(salvage,salvage.Count-1);
  PutCar(Ground(XZ(496,-testLane),.04f),V.right);
 }
 void CheckFlow(){
  int oldDifficulty=difficulty;difficulty=2;
  EmptyStreet();
  var blind=TestDriver(488);
  var facing=Q.LookRotation(V.right);
  V close=YieldToDriver(blind,loc-V.right*2,ref facing,V.right,.05f);
  Ensure((close-loc).magnitude>CarSpec.half+Fleet[blind.type].half,"blind corner driver priority");
  vel=-V.right*18;
  Ensure(YieldToDriver(blind,loc-V.right*2,ref facing,V.right,.05f)==loc-V.right*2,"player can still ram");
  EmptyStreet();
  var parked=TestDriver(493,true,0,-1);
  var first=TestDriver(470,false,15);var rear=TestDriver(456);var tail=TestDriver(445);
  V start=loc;
  for(int i=0;i<440;i++)TrafficFixtureStep();
  float frontGap=loc.x-first.position.x-CarSpec.half-Fleet[first.type].half;
  float rearGap=first.position.x-rear.position.x-Fleet[first.type].half-Fleet[rear.type].half;
  float tailGap=rear.position.x-tail.position.x-2*Fleet[tail.type].half;
  Debug.Log($"QUEUE gaps={frontGap:F2}/{rearGap:F2}/{tailGap:F2} speeds={first.roadSpeed}/{rear.roadSpeed}/{tail.roadSpeed}");
  Ensure(first.roadSpeed<.25f&&rear.roadSpeed<.25f&&tail.roadSpeed<.35f&&first.attack<=0,"queue stops");
  Ensure(Min(frontGap,Min(rearGap,tailGap))>2.65f&&Max(frontGap,Max(rearGap,tailGap))<3.85f&&Abs(rearGap-tailGap)>.08f,"individual following gaps");
  Ensure(damage==0&&Flat(loc-start).magnitude<.02f,"no free road ram");
  RemoveAt(commuters,commuters.IndexOf(parked));
  for(int i=0;i<335;i++)TrafficFixtureStep();
  Ensure(first.position.x>510&&first.offset>1&&first.attack<=0&&damage==0,"pass parked player after lane opens "+first.position);
  EmptyStreet();
  var driver=TestDriver(468);
  for(int i=0;i<285;i++)TrafficFixtureStep();
  Ensure(driver.position.x>510&&driver.offset>1&&damage==0,"civilian passes player");
  EmptyStreet();PutCar(XZ(375,-3.2f),V.right);
  var slow=TestDriver(491,false,0);var overtaker=TestDriver(464);
  for(int i=0;i<270;i++)TrafficFixtureStep();
  Ensure(overtaker.position.x>slow.position.x+10,"civilian passes rival");
  EmptyStreet();PutCar(XZ(375,-3.2f),V.right);
  var stalled=TestDriver(492,true,3);var rival=TestDriver(461,false,23);
  for(int i=0;i<230;i++)TrafficFixtureStep();
  Ensure(rival.position.x>stalled.position.x+8&&rival.attack<=0,"rival passes civilian "+rival.position+" vs "+stalled.position+" "+rival.offset+" "+rival.toGate+" "+rival.admitted);
  EmptyStreet();
  var alarm=TestDriver(430);alarm.reaction=.63f;
  PutCar(XZ(398,-testLane),V.right);vel=V.right*46;
  for(int i=0;i<45;i++)TrafficFixtureStep();
  Ensure(alarm.escapeTime<=0&&Abs(alarm.offset-testLane)<.05f,"no reaction from behind");
  PutCar(XZ(492,-testLane),V.left);vel=V.left*39;
  for(int i=0;i<13;i++){loc+=vel*.02f;TrafficFixtureStep();}
  Ensure(alarm.escapeTime<=0,"delayed evasion");
  for(int i=0;i<28;i++){loc+=vel*.02f;TrafficFixtureStep();}
  Ensure(alarm.escapeTime>0&&alarm.offset>testLane+.3f,"approaching car evasion "+alarm.offset+" notice="+alarm.notice);
  Debug.Log($"EVASION_PASS driverReaction={alarm.reaction:F2} lateral={alarm.offset-testLane:F2}");
  EmptyStreet();PutCar(XZ(385,-testLane),V.right);
  alarm=TestDriver(435);alarm.reaction=.63f;
  var approaching=TestDriver(503,false,33,-1);
  for(int i=0;i<46;i++){
   approaching.trackDir=V.left;approaching.offset=-testLane;approaching.roadSpeed=33;
   approaching.Show(Ground(XZ(503-.66f*i,-testLane)),Q.LookRotation(V.left),33,0,.02f);
   SnapshotTraffic(V.right);Civilian(.02f,alarm,V.right,V.back);
  }
  Ensure(alarm.escapeTime>0,"civilian sees rival");
  EmptyStreet();PutCar(XZ(382,-testLane),V.right);
  FallenFixture(Ground(XZ(489,-testLane)),V.right);
  var careful=TestDriver(459);
  float most=20;
  for(int i=0;i<270;i++){
   TrafficFixtureStep();most=Min(most,careful.offset);
  }
  Ensure(most<-.6f&&careful.position.x>496,"civilian bypasses fallen sign "+most+" "+careful.position);
  ClearTraffic();var quick=TestDriver(459,false,18);
  most=20;
  for(int i=0;i<230;i++){
   TrafficFixtureStep();most=Min(most,quick.offset);
  }
  Ensure(most<-.6f&&quick.position.x>500,"racer avoids sign");
  EmptyStreet();PutCar(XZ(380,-testLane),V.right);
  FallenFixture(Ground(XZ(489,-testLane)),V.right);
  FallenFixture(Ground(XZ(489,testLane)),V.right);
  Vehicle wait=null;
  foreach(float preferred in new[]{1.45f,2.18f,3.01f,3.49f,4.1f}){
   ClearTraffic();wait=TestDriver(459);wait.queueGap=preferred;
   for(int i=0;i<210;i++)TrafficFixtureStep();
   float margin=489-wait.position.x-Fleet[wait.type].half-1.52f;
   Debug.Log($"DEBRIS_STOP gap={preferred:F2} measured={margin:F2} speed={wait.roadSpeed:F2}");
   Ensure(wait.roadSpeed<.05f&&wait.offset>2&&Abs(margin-preferred)<.55f,"both lanes obstructed by debris "+preferred+" "+margin+" "+wait.roadSpeed);
  }
  RestoreProps();
  for(int i=0;i<220;i++)TrafficFixtureStep();
  Ensure(wait.position.x>500,"cleared debris queue restart");
  EmptyStreet();difficulty=oldDifficulty;ResetAt(80);
  Debug.Log($"FLOW_PASS queue={frontGap:F2}/{rearGap:F2}/{tailGap:F2} wait/pass both classes, shoulder front only, sign");
  Record("flow_pass","blocked queue, mixed passing, reaction, fallen sign");
 }
 void CheckTurns(){
  EmptyStreet();PutCar(XZ(368,-3.2f),V.right);
  float worst=0,heading=0;int left=0,right=0,choices=0;
  var driver=TestDriver(450);
  for(int trial=0;trial<42;trial++){
   var b=driver;b.roadS=Flat(XZ(450,0)-routes[1].path[0]).magnitude;
   b.roam=1;b.sign=1;b.itinerary=7919*trial+123;b.offset=b.lane=testLane;b.trackDir=V.right;
   b.cornering=false;b.turnCount=0;b.Show(Ground(XZ(450,-testLane)),Q.LookRotation(V.right),0,0);
   ChooseTurn(b);
   if(b.junction.route==1||b.turnDistance>120)continue;
   choices++;V prev=b.position,face=b.trackDir;
   for(int j=0;j<1300&&b.turnCount==0;j++){
    float step=Min(14,BendSpeed(b))*.02f;
    var pos=Cruise(b,step,out Q pose);
    worst=Max(worst,Flat(pos-prev).magnitude);
    heading=Max(heading,V.Angle(b.trackDir,face));
    Ensure(Clearance(pos)<-.75f,"turn stays on asphalt "+pos);
    b.Show(pos,pose,step*50,0,.02f);prev=pos;face=b.trackDir;
   }
   Ensure(b.turnCount==1&&b.roam!=1,"intermediate route turn");
   if(b.trackDir.z>0)left++;else right++;
  }
  Ensure(left>0&&right>0&&worst<.34f&&heading<5.8f,"smooth turns "+choices+" "+left+"/"+right+" step "+worst+" yaw "+heading);
  EmptyStreet();ResetAt(80);
  Debug.Log($"TURN_PASS intermediate={choices} left={left} right={right} maxStep={worst:F3} maxYaw={heading:F2}");
  Record("turn_pass","independent street itineraries, both directions, bounded pose change");
  CheckLightCycle();CheckMotion();CheckTrafficJunctions();CheckPassing();CheckStandstill();CheckQueueLaunch();CheckStations();
 }
#if RR_VERIFY
 void SceneTraffic(int mode){
  EmptyStreet();cameraMode=2;lookPitch=24;zoom=9.7f;lookYaw=254;
  if(mode==0){
   TestDriver(493,true,0,-1);TestDriver(470,false,15);TestDriver(456);TestDriver(445);
   for(int j=0;j<440;j++)TrafficFixtureStep();
   lookYaw=86;
  }else if(mode==1){
   var b=TestDriver(467,false,16);
   for(int j=0;j<240&&b.position.x<499;j++)TrafficFixtureStep();
   lookYaw=200;lookPitch=21;
  }else if(mode==2){
   PutCar(XZ(501,-testLane),V.left);vel=V.left*37;
   var b=TestDriver(444);
   for(int j=0;j<60&&loc.x-b.position.x>7;j++){loc+=vel*.02f;TrafficFixtureStep();}
   actual=vel.magnitude;SettleRide(V.left,.02f,true);ShowOnWheels(37,0,.02f);
   lookYaw=54;lookPitch=18;
  }else if(mode==3){
   PutCar(XZ(505,-2.9f),V.right);var b=TestDriver(479);
   for(int seed=0;seed<90;seed++){
    b.itinerary=7919*seed+123;ChooseTurn(b);
    if(b.turnDistance<55&&b.junction.sign>0)break;
   }
   for(int j=0;j<390&&b.turnCount==0&&b.turnU<.52f;j++)TrafficFixtureStep();
   lookYaw=242;lookPitch=21;
  }else{
   PutCar(XZ(477,-testLane),V.right);
   FallenFixture(Ground(XZ(486,-testLane)),V.right);
   var b=TestDriver(455);
   // Move the camera car behind the approaching vehicle for this scene.
   PutCar(XZ(425,-testLane),V.right);
   for(int j=0;j<330&&b.position.x<486;j++)TrafficFixtureStep();
   PutCar(XZ(477,-testLane),V.right);lookYaw=268;lookPitch=26;zoom=7.5f;
  }
  tipTime=0;FindSites();
 }
#endif
}
#endif
