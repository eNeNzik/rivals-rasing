#if RR_BOT || RR_VERIFY
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 void CheckImpactPairs(){
  const float dt=.02f,step=.25f;
  V at=Ground(XZ(450,0),.04f),f=V.right,r=V.back;
  V savedLoc=loc,savedVel=vel;
  float savedAngle=angle,savedSpeed=actual,savedTime=tipTime;
  string savedTip=tip;
  int savedSerial=driverSerial,playerCases=0,pairCases=0;
  bool wasRacing=racing;
  var oldRivals=rivals.ToArray();var oldTraffic=commuters.ToArray();var oldWrecks=salvage.ToArray();
  rivals.Clear();commuters.Clear();salvage.Clear();
  void ClearScene(){
   while(rivals.Count>0)RemoveAt(rivals,rivals.Count-1);
   while(commuters.Count>0)RemoveAt(commuters,commuters.Count-1);
   while(salvage.Count>0)RemoveAt(salvage,salvage.Count-1);
   Repair();
  }
  Vehicle Spawn(bool civil,V position,V heading,float distance){
   var b=civil?Make(civilTypes[0],0,civilianNames[0]):Make(0,1);
   b.hp=civil?.51f:1;
   b.trackDir=b.heading=heading;b.inEvent=!civil;b.roam=civil?1:-1;
   b.travel=100;b.roadSpeed=b.pace=distance/dt;
   b.Show(Ground(position,.04f),Q.LookRotation(heading),b.roadSpeed,0,0);
   b.beforeMove=b.position-heading*distance;
   (civil?commuters:rivals).Add(b);
   return b;
  }
  void DriverHit(string name,V toward,V heading,V playerStep,float npcStep,bool civil=true){
   ClearScene();racing=!civil;PutCar(at,f);vel=playerStep/dt;actual=vel.magnitude;
   var other=Fleet[civil?civilTypes[0]:0];
   float gap=(Abs(V.Dot(f,toward))>.5f?CarSpec.half+.06f:CarSpec.width)
            +(Abs(V.Dot(heading,toward))>.5f?other.half+.06f:other.width);
   var b=Spawn(civil,at+toward*(gap-.1f),heading,npcStep);
   float hp=b.hp;
   ContactBot(b,Flat(loc-b.position),f,r,heading,Flat(b.position-b.beforeMove)/dt);
   Ensure(b.hp<hp,"target damage "+name);
   Ensure(civil?damage>0:damage==0,"driver damage "+name);
   float before=damage,integrity=b.hp;
   vel=playerStep/dt;
   ContactBot(b,-toward*(gap-.1f),f,r,heading,Flat(b.position-b.beforeMove)/dt);
   Ensure(damage==before&&b.hp==integrity,"sustained contact "+name);
   playerCases++;
  }
  void Pair(string name,bool rearCivil,bool leadCivil,bool headOn=false){
   ClearScene();racing=!rearCivil||!leadCivil;PutCar(at-f*26,f);
   var a=Spawn(rearCivil,at,f,step);
   float length=Fleet[a.type].half+Fleet[leadCivil?civilTypes[0]:0].half;
   // Start clear of the other bumper and end 10 cm inside its collision box.
   var b=Spawn(leadCivil,at+f*(length+.04f),headOn?-f:f,headOn?step:0);
   float aHP=a.hp,bHP=b.hp;
   SeparateTraffic(dt);
   bool mutual=rearCivil||leadCivil||headOn;
   Ensure(mutual?a.hp<aHP:a.hp==aHP,"approaching NPC damage "+name);
   Ensure(b.hp<bHP,"leading NPC damage "+name);
   Ensure(b.position.x-a.position.x>length+.13f&&a.body.position==a.position&&b.body.position==b.position,"pair separation "+name);
   Ensure(damage==0,"remote hit affected player "+name);
   pairCases++;
  }
  try{
   DriverHit("rear end",f,f,f*step,0);
   DriverHit("reverse",-f,f,-f*step,0);
   DriverHit("struck from behind",-f,f,V.zero,step);
   DriverHit("head on",f,-f,f*(step*.5f),step*.5f);
   DriverHit("left side",-r,r,V.zero,step);
   DriverHit("right side",r,-r,V.zero,step);
   DriverHit("crossing",f,r,f*step,0);
   DriverHit("sideswipe",r,f,r*.12f,0);
   DriverHit("racer nose",f,f,f*step,0,false);
   Pair("civilian into racer",true,false);
   Pair("racer into civilian",false,true);
   Pair("two civilians",true,true);
   Pair("racers head on",false,false,true);
   Pair("racer nose",false,false);
  }finally{
   ClearScene();SeparateTraffic(dt);
   rivals.AddRange(oldRivals);commuters.AddRange(oldTraffic);salvage.AddRange(oldWrecks);
   driverSerial=savedSerial;racing=wasRacing;
   PutCar(savedLoc,Q.Euler(0,savedAngle,0)*V.forward);
   vel=savedVel;actual=savedSpeed;tip=savedTip;tipTime=savedTime;
  }
  Debug.Log($"IMPACT_PAIRS_PASS player={playerCases} npc={pairCases}");
  Record("impact_pairs_pass",$"player={playerCases} npc={pairCases}");
 }
}
#endif
