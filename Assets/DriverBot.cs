#if RR_BOT
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Rivals {
 // Don't spend a lap pushing the same wreck. Look for a way around
 // it just as a driver would. This changes the test inputs only.
 struct RecoveryLine {
  public Vehicle obstruction;
  public float waited,side,started,cooldown;
 }
 // Snapshot the current participants. The solver's scratch array is empty
 // for a single vehicle and may still refer to the previous event at start.
 readonly List<TrafficBox> sensedCars=new List<TrafficBox>(32);
 void InspectRoad(List<Vehicle> cars){
  V here=Flat(loc);
  foreach(var car in cars){
   V position=Flat(car.position);
   if((position-here).sqrMagnitude>32*32)continue;
   var box=new TrafficBox{at=position,car=car};
   box.Orient();
   sensedCars.Add(box);
  }
 }
 bool PassingSpace(V at,V forward,V right,float lane){
  for(int d=2;d<=16;d+=2){
   var here=at+forward*d+right*lane;
   var probe=new TrafficBox{at=Flat(here)};
   probe.Align(forward,CarSpec);probe.width+=.12f;
   if(WorldContact(probe,false,out _))return false;
   foreach(var other in sensedCars){
    if((other.at-probe.at).sqrMagnitude>49)continue;
    if(TrafficOverlap(in probe,in other,false,out _,out _))return false;
   }
  }
  return true;
 }
 bool SteerAroundWreck(ref RecoveryLine plan,float progress,ref V target){
  if(plan.obstruction==null&&(actual>10||elapsed<plan.cooldown))return false;
  V middle=EventPoint(progress,0,out var yaw);
  V f=Flat(yaw*V.forward).normalized,r=V.Cross(V.up,f);
  float across=V.Dot(loc-middle,r);
  if(plan.obstruction==null){
   Vehicle blocker=null;float nearest=15;
   sensedCars.Clear();
   InspectRoad(rivals);InspectRoad(commuters);InspectRoad(salvage);
   foreach(var occupied in sensedCars){
    if(occupied.car.hp>0)continue;
    V delta=occupied.at-Flat(loc);float front=V.Dot(delta,f);
    if(front<1||front>=nearest)continue;
    if(Abs(V.Dot(delta,r))>=CarSpec.width+occupied.Reach(r)+.16f)continue;
    blocker=occupied.car;nearest=front;
   }
   if(blocker==null){plan.waited=0;return false;}
   if((plan.waited+=.02f)<.46f)return false;
   plan.waited=0;plan.cooldown=elapsed+.4f;
   float edge=Current.WidthAt(progress)-CarSpec.width-.22f;
   float theirSide=V.Dot(blocker.position-middle,r);
   float side=Min(edge,3.65f)*(theirSide>0?-1:1);
   if(!PassingSpace(loc-r*across,f,r,side)){
    side=-side;
    if(!PassingSpace(loc-r*across,f,r,side))return false;
   }
   plan.obstruction=blocker;plan.side=side;plan.started=elapsed;
   Record("bot_detour","side "+side.ToString("F2"));
  }
  if(V.Dot(plan.obstruction.position-loc,f)<-6||elapsed-plan.started>6){
   plan.obstruction=null;plan.cooldown=elapsed+.7f;return false;
  }
  float look=Clamp(4.7f+actual*.49f,5.5f,13);
  target=EventPoint(progress+V.Dot(loc-middle,f)+look,plan.side,out _);
  return true;
 }
 // No checkpoint teleporting. Steering, gas and the simulation timestep are the only driver inputs.
 bool DriveEvent(int id,bool traffic=false){
  if(!Open(id)){Record("blocked",meets[id].name);return false;}
  if(id>=LegacyEvents)return FollowStage(id);
  Begin(id);countdown=0;int cursor=0,lastGate=checkpoint;
  float lastProgress=0;RecoveryLine detour=default;
  var path=Current.path;
  for(int tick=0;tick<17500&&racing;tick++){
   V target;
   if(id==0)target=Along(dist[index]+22,1,out _);
   else{
    while(cursor<path.Length-2&&(loc-path[cursor+1]).sqrMagnitude<(loc-path[cursor]).sqrMagnitude)cursor++;
    target=EventPoint(Current.distance[cursor]+19,0,out _);
   }
   bool bypass=traffic&&SteerAroundWreck(ref detour,id==0?dist[index]:Current.distance[cursor],ref target);
   float err=V.SignedAngle(Quaternion.Euler(0,angle,0)*V.forward,id==0?target-loc:Flat(target-loc),V.up);
   float speed=id==0?32:Abs(err)<15?30:23;
   if(traffic&&Abs(err)<6)speed=Min(TopSpeed,37+difficulty*2);
   if(bypass)speed=Min(speed,12);
   Fall(.02f);
   Sim(.02f,actual<speed?1:0,Clamp(err*(id==0?.084f:.083f),-1,1),false,traffic&&actual>25&&actual<speed-4);
   if(lastGate!=checkpoint){lastProgress=elapsed;lastGate=checkpoint;}
   if(racing&&elapsed-lastProgress>38){Record("stuck","no gate in 38s");break;}
  }
  bool ok=finished&&passed&&!wrecked;
  Record(traffic?(ok?"traffic_finish":"traffic_review"):ok?"route_ok":"route_failed",Current.name+" steps="+RoundToInt(elapsed*50));
  if(racing)racing=false;
  return ok;
 }
 int BotSeed(){
  var args=System.Environment.GetCommandLineArgs();
  int i=System.Array.IndexOf(args,"-seed");
  if(i<0)return new System.Random(System.Environment.TickCount).Next();
  Ensure(i+1<args.Length,"missing -seed");
  return int.Parse(args[i+1],System.Globalization.CultureInfo.InvariantCulture);
 }
 void Stress(int seed){
  var rng=new System.Random(seed);Random.InitState(seed);Record("stress_seed",seed.ToString());
  bank=300000;bots=true;freeLimit=0;civilLimit=10;
  // Each drive still covers at least 12.2 s of driving at its test FPS.
  for(int k=0;k<36;k++){
   SelectCar(k%Fleet.Length);difficulty=(k/12+k)%3;weather=(k/12+k)%4;cameraMode=k%3;
   traffic=true;Drive();Begin(k%2==0?0:1);countdown=0;
   var leader=rivals[0];float pace=leader.pace;
   Ensure(difficulty==0?pace<=TopSpeed*.84f:difficulty==1?pace<TopSpeed:pace>TopSpeed,"AI pace");
   int hz=k%5==0?15:k%5==1?30:k%5==2?60:k%5==3?120:144;
   bool cancelled=false,restarted=false;
   for(int frame=0;frame<Mathf.CeilToInt(12.2f*hz)&&!wrecked;frame++){
    int step=frame*50/hz;
    if(step>=130&&!cancelled){cancelled=true;CancelRace();Ensure(!racing&&rivals.Count==4,"cancel");}
    if(step>=220&&!restarted){restarted=true;Race();countdown=0;}
    float steer=step<88?0:Sin((step+k*49)*.028f)*.74f;
    float dt=1f/hz;
    V position=loc;
    AdvanceLoose(dt);DriveFrame(dt,step%201<173?1:-1,steer,step%153>135,step%191<84);
    Ensure(wrecked||(loc-position).sqrMagnitude<(dt*100+3)*(dt*100+3),"unexpected player jump");
    if(difficulty==0)foreach(var ai in rivals)Ensure(ai.attack<=0,"easy attacks");
    Ensure(float.IsFinite(actual)&&float.IsFinite(loc.x)&&damage>=0&&damage<=1&&nitro>=0&&nitro<=1,"finite controls");
   }
   traffic=false;ToGarage();Ensure(Tune(k%5),"upgrade");
   int c=k%4+1;Ensure(StyleCar(c,1),"part");float paid=bank;Ensure(StyleCar(c,0)&&StyleCar(c,1)&&bank==paid,"paid twice");
   bots=false;Drive();
   var route=routes[rng.Next(35,routes.Count)];var pt=route.path[rng.Next(2,route.path.Length-3)];
   PutCar(Ground(pt+V.right*37),V.forward);
   resetCool=resetHold=0;V before=loc;ResetInput(2.98f,true);ResetInput(.02f,false);
   Ensure(loc==before&&resetHold==0&&resetCool==0,"partial reset");
   ResetInput(3,true);Ensure(resetCool==5&&Clearance(loc)<0,"reset hold");
   ResetInput(1,true);Ensure(resetCool==4&&resetHold==0,"cooldown");
   ToGarage();bots=true;
  }
  traffic=true;int finishes=0;
  for(int mode=0;mode<3;mode++)for(int course=0;course<4;course++){
   int id=course<2?course:course==2?3:5;
   difficulty=mode;weather=rng.Next(4);SelectCar(rng.Next(Fleet.Length));Drive();
   if(DriveEvent(id,true))finishes++;
   Ensure(!float.IsNaN(actual)&&!float.IsNaN(loc.x),"traffic physics");
   ToGarage();
  }
  traffic=false;Record("traffic_summary","finished="+finishes+"/12");
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-strictTraffic")>=0)
   Ensure(finishes==12,"Traffic regression seed="+seed+" finished="+finishes+"/12");
  // This scenario keeps finishers in free roam. The zero-limit departure
  // and the race override have separate checks in CheckPopulation.
  freeLimit=4;Drive();Begin(1);countdown=0;
  var fast=rivals[0];fast.travel=Current.Length-.1f;fast.nextRing=Current.gates;
  fast.beforeMove=fast.position=fast.body.position=EventPoint(fast.travel,fast.offset,out _);elapsed=20;
  Sim(.02f,1,0,false,false);Ensure(fast.done&&fast.body.gameObject.activeSelf,"finish AI");
  var pos=fast.body.position;EndEvent(true);var slow=rivals[1];float d=slow.travel;
  for(int t=0;t<100;t++)Sim(.02f,1,0,false,false);
  Ensure(slow.travel>d&&fast.body.position!=pos&&actual>0,"live finish");
  ToGarage();Record("stress_ok","36 traffic runs / 3 levels / 4 weather / 36 resets / tuning / live finish");
 }
 System.Collections.IEnumerator BotSteps(){
  var run=RunBot();
  while(true){
   bool more;
   try{more=run.MoveNext();}
   catch(System.Exception ex){Record("bot_failed",ex.Message);Debug.LogException(ex);Application.Quit(2);yield break;}
   if(!more)yield break;
   yield return null;
  }
 }
 System.Collections.IEnumerator RunBot(){
  Ensure(journal!=null,"report unavailable");
  int seed=BotSeed();
  Random.InitState(seed);Record("bot_seed",seed.ToString());
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rrmap")>=0){
   ExportGeometry();Application.Quit();yield break;
  }
  Ensure(!motor.isPlaying&&!tune.isPlaying,"audio");
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rrgps")>=0){
   CheckNavigation();Debug.Log("NAVIGATION_PASS");Application.Quit(0);yield break;
  }
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rrcampaign")>=0){
   TestCampaign();yield break;
  }
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rrdebris")>=0||
     System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rrpack")>=0){
   bots=false;Drive();CheckRaceDebris();CheckFallen();CheckWorldMove();CheckTyres();
   Debug.Log("DEBRIS_DONE");Application.Quit();yield break;
  }
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rrservice")>=0){
   bots=false;Drive();CheckStations();CheckQueueLaunch();CheckDuel();Drive();CheckCoastalQueue();CheckAllEntries();Debug.Log("SERVICE_DONE");Application.Quit();yield break;
  }
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rrflow")>=0){
   bots=false;Drive();CheckPassing();
   CheckSouthRoad();CheckFlow();CheckTurns();CheckSouthRoad(true);
   Record("traffic_probe_pass","southern road, two 180 second runs");Debug.Log("FLOW_DONE");Application.Quit();yield break;
  }
  bool quick=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-smoke")>=0;
  bots=false;int wins=0,attempts=0;Drive();CheckDuel();Record("ram_boundary_ok");
  owned=(1<<Fleet.Length)-1;Drive();CheckNewSystems();CheckPopulation();CheckTyres();CheckRide();CheckBackOut();CheckCivilEffects();CheckImpactPairs();CheckSeparation();CheckFallen();CheckWorldMove();CheckFlow();CheckTurns();CheckRaceDebris();ToGarage();
  for(int model=0;model<Fleet.Length;model++){
   completed=0;SelectCar(model);Drive();
   if(model<2){Record("survey");CheckMap();CheckDamage();Record("survey_ok",doors.Length+" garages; "+meets.Length+" starts; 7 impacts");}
   ToGarage();
   for(int id=0;id<(quick&&model>0?LegacyEvents:meets.Length);id++){
    attempts++;
    Drive();if(DriveEvent(id))wins++;
    ToGarage();
   }
   yield return null;
  }
  Drive();bank=1550;unbanked=730;long prior=completed;
  for(int j=0;j<5&&!wrecked;j++){
   impactDelay=0;Impact(37,V.back,V.forward,1.52f,"wreck_probe");CheckWreck();
  }
  Ensure(wrecked&&lost==730&&unbanked==0,"wreck accounting");WreckTimer(4.6f);
  Ensure(!wrecked&&!driving&&damage==0&&bank==1550&&completed==prior,"wreck recovery");
  Record("wreck_ok");
  int rounds=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-endurance")>=0?8:1;
  for(int round=0;round<rounds;round++){
   System.Array.Clear(tuning,0,tuning.Length);
   System.Array.Clear(livery,0,livery.Length);
   System.Array.Clear(extras,0,extras.Length);
   Record("traffic_round",(round+1)+"/"+rounds);Stress(unchecked(seed+round));yield return null;
  }
  bool success=wins==attempts&&logErrors==0;
  string summary="finished="+wins+"/"+attempts+" errors="+logErrors;
  Record(success?"bot_pass":"bot_failed",summary);Debug.Log("BOT_RESULT "+summary);
  Application.Quit(success?0:1);
 }
}
#endif
