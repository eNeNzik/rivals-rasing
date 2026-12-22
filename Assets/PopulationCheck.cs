#if RR_BOT || RR_VERIFY
using UnityEngine;
using System.Collections.Generic;
public partial class Rivals{
 void CheckPopulation(){
  bool oldBots=bots,oldTraffic=traffic;
  long saved=completed;int oldC=civilLimit,oldF=freeLimit;
  bots=true;traffic=true;completed=63;ClearRivals();ClearTraffic();ResetAt(120);
  freeLimit=100;civilLimit=200;
  for(int tries=0;tries<400&&rivals.Count<100;tries++)SpawnFree();
  for(int tries=0;tries<700&&commuters.Count<200;tries++)SpawnTraffic();
  Ensure(rivals.Count==100&&commuters.Count==200,"max vehicles "+rivals.Count+" "+commuters.Count);
  var models=new HashSet<string>();var ids=new HashSet<string>();
  foreach(var b in commuters)models.Add(b.body.name);
  foreach(var b in rivals)Ensure(ids.Add(b.nick)&&b.nick!=driverName,"driver tags");
  Ensure(civilianNames.Length==20&&models.Count==civilianNames.Length,"traffic models "+models.Count);
  foreach(string id in civilianNames)Ensure(models.Contains(id+"(Clone)"),"unseen model "+id);
  for(int j=0;j<18;j++){
   UpdateRivals(.02f,Vector3.forward,Vector3.right,0);
   TrafficStep(.02f,Vector3.forward,Vector3.right);
  }
  freeLimit=0;civilLimit=0;ApplyDensity();
  Ensure(commuters.Count==0,"no traffic");
  ClearRivals();Begin(0);countdown=0;
  Ensure(rivals.Count==4&&startingGrid.activeSelf,"race override");
  foreach(var b in rivals)b.done=true;
  EndEvent(false);
  foreach(var b in rivals)Ensure(b.leaving,"depart on zero");
  UpdateRivals(.02f,Vector3.forward,Vector3.right,0);
  Ensure(rivals.Count==4,"no visible despawn");
  foreach(var b in rivals)b.beforeMove=b.position=b.body.position=loc+Vector3.right*920;
  UpdateRivals(.02f,Vector3.forward,Vector3.right,0);Ensure(rivals.Count==0,"offscreen departure");
  Begin(2);Ensure(rivals.Count==0,"time trial has no rivals");CancelRace();
  civilLimit=oldC;freeLimit=oldF;bots=oldBots;traffic=oldTraffic;completed=saved;
  active=0;tipTime=0;ResetAt(80);
  Debug.Log("CHECK_POPULATION 200 civil 100 rivals 20 models nicknames race override departure PASS");
  Record("density_pass","200 + 100 | 20 variants | free roam 0 | race 4 | departure");
 }
}
#endif
