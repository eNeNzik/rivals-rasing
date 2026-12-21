#if RR_BOT || RR_VERIFY
using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 Vehicle BendFixture(bool civil,int hazard){
  EmptyStreet();PutCar(XZ(359,-testLane),V.right);
  var b=TestDriver(475,civil,civil?12:17);
  for(int seed=0;seed<90;seed++){
   b.itinerary=7919*seed+123;ChooseTurn(b);
   if(b.junction.route!=1&&b.turnDistance<65&&b.junction.sign==1)break;
  }
  V entry=StreetAt(routes[1],b.turnEntry,1,out V f,out _);
  var curve=PlanBend(b,b.junction,entry+V.Cross(V.up,f)*b.offset,f,out float exit);
  V at=curve.Point(.5f),dir=curve.Tangent(.5f).normalized;
  if(hazard==0)FallenFixture(Ground(at),dir);
  else if(hazard==1){
   var wreck=Make(1,1);wreck.hp=0;wreck.heading=dir;
   wreck.Show(Ground(at,.04f),Incline(at,dir),0,0);rivals.Add(wreck);
  }else{
   for(int i=0;i<3;i++){
    var street=routes[b.junction.route];
    V queue=StreetAt(street,exit+3+i*7,1,out V outDir,out int node);
    var edge=new Edge(street.path[node-1],street.path[node],street.id,street.width){node=node-1};
    var stopped=Make(1,3);stopped.pace=0;
    Place(stopped,edge,1,2.5f,Ground(queue+V.Cross(V.up,outDir)*2.5f,.04f),outDir);
    rivals.Add(stopped);
   }
  }
  return b;
 }
 List<Vehicle> QueueFixture(V center,int count){
  EmptyStreet();PutCar(center+XZ(-85,67),V.right);
  var group=new List<Vehicle>();
  foreach(var road in routes){
   if(road.sharedApproach)continue;
   foreach(var t in road.choices){
    if((StreetAt(road,t.enter,1,out _,out _)-center).sqrMagnitude>1)continue;
    for(int s=-1;s<=1;s+=2){
     if((s>0?t.enter:Extent(road)-t.enter)<110)continue;
     V p=StreetAt(road,t.enter-s*29,s,out V dir,out _);
     bool same=false;
     foreach(var other in group)if(Flat(other.position-p).sqrMagnitude<10*10){same=true;break;}
     if(same)continue;
     for(int k=0;k<count;k++){
      p=StreetAt(road,t.enter-s*(29+15*k),s,out dir,out int node);
      node-=s>0?1:0;
      var edge=new Edge(road.path[node],road.path[node+1],road.id,road.width){node=node};
      bool civilian=group.Count%2==0;
      var b=civilian?Make(1,k,civilianNames[k%3]):Make(3,2);
      float lane=road.width*.49f;b.pace=civilian?11:13;
      Place(b,edge,s,lane,Ground(p+V.Cross(V.up,dir)*lane,.04f),dir);
      b.itinerary=7193*group.Count+456;ChooseTurn(b);
      (civilian?commuters:rivals).Add(b);group.Add(b);
     }
    }
    break;
   }
  }
  return group;
 }
 void CheckTrafficJunctions(){
  foreach(bool civil in new[]{true,false}){
   for(int test=0;test<4;test++){
    EmptyStreet();
    var witness=TestDriver(430,civil,13);witness.reaction=.35f;
    bool oncoming=test==3;
    PutCar(XZ(493,test==0?testLane:-testLane),test==1?V.back:V.left);
    vel=(test==1?V.back:V.left)*32;
    if(test==2){
     PutCar(XZ(350,-testLane),V.right);vel=V.zero;
     var civilian=TestDriver(494,true,28,-1);
     civilian.offset=-testLane;
     civilian.Show(Ground(XZ(494,-testLane)),Q.LookRotation(V.left),28,0);
    }
    bool reacted=false;
    for(int k=0;k<43;k++){
     loc+=vel*.02f;TrafficFixtureStep();
     reacted|=witness.escapeTime>0;
    }
    Ensure(reacted==oncoming,"wrong way filter "+civil+" "+test+" "+reacted);
   }
   for(int hazard=0;hazard<3;hazard++){
    var b=BendFixture(civil,hazard);
    float bow=0,yawStep=0;int road=b.junction.route;
    for(int j=0;j<670&&b.turnCount==0&&b.position.x<540;j++){
     V before=b.body.forward;
     TrafficFixtureStep();bow=Max(bow,b.bend.bow.magnitude);
     yawStep=Max(yawStep,V.Angle(before,b.body.forward));
    }
    bool success=hazard==2?b.position.x>535||b.turnCount>0&&b.sign<0:b.turnCount==1&&b.roam==road&&bow>1;
    Ensure(success&&yawStep<2.2f&&b.hp==1,"bypass on bend "+hazard+" "+civil+" "+b.position);
    Debug.Log($"BEND_PASS {civil} {hazard} shift={bow} road={road}/{b.roam} end={b.position} hp={b.hp} step={yawStep}");
   }
  }
  Debug.Log("WRONG_WAY_PASS both driver groups, correct lane, lateral, civilian, incoming player");
  Record("bend_pass","2 groups x sign, wreck, queued exit; head-on filter");
  bool crowded=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-endurance")>=0;
  int limitBefore=civilLimit;
  foreach(var p in new[]{XZ(2250,0),XZ(3180,230)}){
   var group=QueueFixture(p,3);
   if(crowded){
    civilLimit=200;
    for(int tries=0;tries<400&&rivals.Count<100;tries++)SpawnFree();
    for(int tries=0;tries<700&&commuters.Count<200;tries++)SpawnTraffic();
    Ensure(rivals.Count==100&&commuters.Count==200,"junction peak density");
    civilLimit=limitBefore;
   }
   var passed=new HashSet<int>();float lost=0;
   int steps=0;
   for(int i=0;i<1600;i++){
    steps++;
    TrafficFixtureStep(.04f);
    foreach(var b in group){
     lost=Max(lost,1-b.hp);V d=Flat(b.position-p);
     if(V.Dot(d,b.trackDir)>19)passed.Add(b.driverId);
    }
    if(passed.Count==group.Count)break;
   }
   string report=$"junction {p} {passed.Count}/{group.Count} passed {steps*.04f:F2}s loss={lost} total={commuters.Count+rivals.Count}";
   Debug.Log(report);
   if(passed.Count!=group.Count)for(int k=1;k<seenCount;k++){
    var driver=seen[k].who;
    if((seen[k].p-p).sqrMagnitude<50*50&&(driver.offset<0||!group.Contains(driver)||driver.cornering))
     Debug.Log($"DEBUG other={driver.driverId} r{driver.roam} sign={driver.sign} {seen[k].p} speed={driver.roadSpeed:F1} offset={driver.offset:F1} pass={driver.passing} goal={driver.passId} limit={driver.speedLimit} exit={driver.exitBlocked} u={driver.turnU} dist={driver.toGate:F1}");
   }
   foreach(var b in group)if(!passed.Contains(b.driverId))
    Debug.Log($"DEBUG {b.driverId} R{b.roam} ->{b.junction.route} pos={b.position} speed={b.roadSpeed} dist={b.toGate} hp={b.hp} gate={b.gate?.first?.driverId} block={b.exitBlocked} lane={b.offset} pass={b.passing} bend={b.cornering} limit={b.speedLimit} wait={b.waiting} allowed={b.admitted}");
   Ensure(passed.Count==group.Count&&group.Count==(p.x<2500?15:12)&&lost==0,report);
   Debug.Log("JUNCTION_PASS "+report);Record("junction_pass",report);
  }
  foreach(bool civil in new[]{true,false}){
   EmptyStreet();PutCar(XZ(350,-testLane),V.right);
   TestDriver(454,true,0);TestDriver(463,false,0);TestDriver(472,true,0);
   var driver=TestDriver(420,civil,civil?14:17);
   for(int i=0;i<390;i++)TrafficFixtureStep();
   Ensure(driver.position.x>485&&driver.offset>1&&driver.hp==1,"bypass stopped column "+civil+" "+driver.position);
  }
  Debug.Log("COLUMN_PASS mixed stopped queue, both groups");
  EmptyStreet();ResetAt(80);
 }
}
#endif
