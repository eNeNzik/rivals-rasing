#if RR_VERIFY || RR_BOT
using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Rivals{
 void Ensure(bool condition,string what){if(!condition)throw new System.Exception("Regression: "+what);}
 void CheckDuel(){
  bool saved=bots;bots=true;RefreshBots(false);
  var b=rivals[0];var f=Vector3.forward;var r=Vector3.right;
  PutCar(Ground(XZ(-1040,60)),f);vel=f*28;
  ContactBot(b,-f*3.91f,f,r,f,f*10);
  Ensure(b.hp<1&&damage==0,"nose");float after=b.hp;
  ContactBot(b,-f*3.91f,f,r,f,f*7);Ensure(b.hp==after,"cooldown");
  b.cool=0;b.attack=1;vel=f*7;
  ContactBot(b,f*3.91f,f,r,f,f*20);
  Ensure(damage>0&&b.hp==after,"counter ram");
  Repair();b.cool=0;b.hp=1;vel=f*20+r*4;var start=b.body.position;
  ContactBot(b,-r*1.74f,f,r,f,f*20);
  Ensure(b.hp<1&&damage==0&&b.body.position==start,"side without warp");
  b.cool=0;vel=f*8+r*5;after=b.hp;ContactBot(b,-r*1.75f+f*1.85f,f,r,f,f*26);
  Ensure(damage>0&&b.hp==after,"counter nose wins");
  Repair();b.cool=0;b.hp=1;vel=f*23;ContactBot(b,-f*3.61f,f,r,-f,-f*12);
  Ensure(b.hp<1&&damage>0&&vel.magnitude<23,"head on");
  Repair();b.hp=.05f;b.cool=0;vel=f*36;b.beforeMove=loc+f*3.55f;b.Show(b.beforeMove,Incline(b.beforeMove,f),0,0);
  ContactBot(b,-f*3.55f,f,r,f,f*7);
  Ensure(b.hp==0&&b.body.gameObject.activeSelf&&vel.magnitude<35,"persistent wreck");
  int marks=streakCount;start=b.body.position;MoveWreck(b,.04f,f,r);Ensure(b.body.position!=start,"push wreck");
  Ensure(streakCount==marks+4&&b.drift.magnitude<15.51f,$"racer skid and drag {streakCount-marks} wheels={b.wheels.Count} speed={b.drift.magnitude}");
  PutCar(Ground(XZ(Shore(140)-9.45f,140)),V.left);vel=V.left*32;unbanked=735;
  Sim(.02f,0,0,false,false);Ensure(drowned&&wrecked&&lost==735,"sea loss");WreckTimer(5);
  bots=false;Drive();PutCar(Ground(XZ(11199.9f,140)),V.right);vel=V.right*32;unbanked=735;
  Sim(.02f,0,0,false,false);Ensure(wentOut&&!drowned&&wrecked&&lost==735,"out of bounds");
  WreckTimer(5);Ensure(!driving&&damage==0,"out return");bots=saved;
  Debug.Log("CHECK_DUEL BOUNDARY PASS");
 }
 void CheckConnections(){
  // Centreline coverage alone misses a street that ends before a junction.
  int ends=0;float worst=0;
  foreach(var roadRoute in routes){
   var path=roadRoute.path;
   for(int side=0;side<2;side++){
    V at=Flat(path[side==0?0:path.Length-1]);
    float gap=float.MaxValue;
    if(ways.TryGetValue(Cell(Tile(at.x),Tile(at.z)),out var ids)){
     foreach(int k in ids){
      var e=edges[k];if(e.id==roadRoute.id)continue;
      gap=Min(gap,(e.Nearest(at)-at).magnitude);
     }
    }
    Ensure(gap<.025f,"unjoined endpoint "+roadRoute.id+" side "+side+" gap "+gap);
    worst=Max(worst,gap);ends++;
   }
  }
  // Both lanes across the original photographed gap must stay on asphalt.
  for(int lane=-1;lane<=1;lane++)for(int i=0;i<=100;i++){
   V p=XZ(1354+i*.22f,-392+2.15f*lane);
   Ensure(Clearance(p)<-1.8f&&!Penetration(p,V.left,out _,out _,out _),"east junction "+p);
  }
  Debug.Log($"ENDPOINT_PASS ends={ends} maxGap={worst:F5} eastLaneChecks=303");
  Record("endpoint_pass","ends="+ends);
 }
 void CheckMap(){
  CheckConnections();
  int tests=0,blocked=0;
  foreach(var e in edges){
   for(int j=0;j<3;j++)for(int k=-1;k<=1;k++){
    V p=V.Lerp(e.a,e.b,j/3f)+V.Cross(V.up,e.dir)*k*e.width*.64f;
    tests++;
    if(Penetration(p,e.dir,out _,out _,out string kind)){
     if(blocked<8)Debug.Log("OBSTRUCT "+kind+" "+e.id+" "+p+" "+k);
     blocked++;
    }
   }
  }
  Debug.Log($"CHECK_LANES tests={tests} blocked={blocked}");
  Record("road_checks","samples="+tests+" blocked="+blocked+" roads="+routes.Count);
  Ensure(blocked==0,"obstructed lane");int slot=checkpoint;
  for(int i=0;i<routes.Count;i++){
   var path=routes[i].path;V p=path[path.Length/2]+new V(9,0,11);
   loc=p;ClosestRoad(p,out V expect);ReturnToRoad();
   Ensure(Flat(loc-expect).magnitude<.05f&&vel.sqrMagnitude<.01f&&checkpoint==slot,"R "+i);
  }
  Debug.Log("CHECK_RESET "+routes.Count);
  for(int i=0;i<doors.Length;i++){
   loc=doors[i];FindSites();Ensure(nearGarage==i,"garage "+i);
   Ensure(Zone(doors[i])==Zone(garages[i])&&Zone(doors[i])==Zone(exits[i]),"garage border "+i);
   float approach=Flat(exits[i]-garages[i]).magnitude;
   Ensure(approach>15.6f&&approach<26&&Clearance(exits[i])< -1.45f,"garage dimensions "+i);
  }
  for(int i=0;i<meets.Length;i++){loc=meets[i].path[0];FindSites();Ensure(nearMeet==i,"event "+i);}
  Debug.Log($"CHECK_SITES {doors.Length} garages {meets.Length} events");
 }
 void CheckDamage(){
  foreach(string name in new[]{"lamp","marker","sign","tree","house","rock","rail"}){
   bool hit=false;RestoreProps();Repair();
   for(int i=0;i<barriers.Count&&!hit;i++){
    var b=barriers[i];if(b.kind!=name)continue;
    V f=b.h>0?b.forward:V.forward;
    if(name=="rail")f=b.right;
    float radius=name=="rail"?b.w:Max(b.w,b.h);
    V from=b.p-f*(radius+4.1f);
    if(Penetration(from,f,out _,out _,out _))continue;
    PutCar(Ground(from),f);vel=f*43;
    for(int k=0;k<7;k++){MoveVehicle(f,.04f);Fall(.04f);}
    if(loose.ContainsKey(i)){
     if(!broken.Contains(i))continue;
     Fall(1.5f);
     Ensure(!loose[i].t.rotation.Equals(loose[i].rest),"fall "+name);
     if(Penetration(b.p,f,out _,out _,out _)&&contactId==i)throw new System.Exception("broken collider");
     hit=true;
    }else if(damage>0&&V.Dot(Flat(loc)-b.p,f)<0&&vel.magnitude<25){
     Ensure(panel&&panel.vertexCount==undamaged.Length,"panel");
     float dent=0;var curr=panel.vertices;
     for(int j=0;j<curr.Length;j++)dent=Max(dent,(curr[j]-undamaged[j]).magnitude);
     Ensure(dent>.0001f,"dent");
     hit=true;
    }
   }
   Ensure(hit,"collision "+name);Debug.Log("IMPACT_OK "+name);Record("impact_check",name);
  }
  Repair();RestoreProps();Ensure(damage==0&&broken.Count==0,"garage repair");Debug.Log("CHECK_IMPACT 7");
 }
 void TestDrives(){
  bots=false;
  for(int i=1;i<meets.Length;i++){
   if(i>=LegacyEvents)continue; // Full input drives are exercised by the headless campaign suite.
   Begin(i);countdown=0;int cursor=0;Repair();
   var path=Current.path;
   for(int step=0;step<15500&&racing;step++){
    while(cursor<path.Length-2&&(loc-path[cursor+1]).sqrMagnitude<(loc-path[cursor]).sqrMagnitude)cursor++;
    Vector3 look=EventPoint(Current.distance[cursor]+19,0,out _);
    float err=Vector3.SignedAngle(Quaternion.Euler(0,angle,0)*Vector3.forward,Flat(look-loc),Vector3.up);
    float target=Mathf.Abs(err)<15?30:23;
    Sim(.02f,actual<target?1:0,Mathf.Clamp(err*.083f,-1,1),false,false);
   }
   Debug.Log("CHECK_DRIVE "+i+" passed="+passed+" t="+elapsed+" last="+checkpoint+" / "+Current.gates+" wear="+damage);
  }
 }
 void CheckUnlocks(){
  bots=false;completed=0;
  Begin(5);Ensure(!racing,"locked final");
  for(int i=0;i<meets.Length;i++){
   Ensure(Open(i),"open "+i);
   long full=completed;
   // Also try the sparsest possible history. Linear completion can
   // hide a route that crosses a district the player has not unlocked.
   completed=meets[i].need;
   for(long old=-1;old!=completed;){
    old=completed;
    for(int p=0;p<i;p++)if(Has(p))completed|=meets[p].need;
   }
   Ensure(!Has(i)&&Open(i),"self prerequisite "+i);
   foreach(V sample in meets[i].path)Ensure(Accessible(Zone(sample)),"locked region "+i);
   completed=full;
   Begin(i);countdown=0;
   if(i==2){
    elapsed=Current.seconds+1;CheckEvent();Ensure(!passed&&!Has(i),"deadline");
    Begin(i);countdown=0;
   }
   if(i==5)Ensure(Has(3)&&Has(4),"branch");
   while(racing){loc=Goal;CheckEvent();}
   Ensure(Has(i)&&passed,"done "+i);
   if(i==0)Ensure(Open(1)&&Open(2)&&!Open(3)&&!Open(4)&&!Open(5),"first unlock");
   if(i==3)Ensure(!Open(5),"second branch");
  }
  Debug.Log("CHECK_PROGRESS complete="+completed);
 }
}

#endif
