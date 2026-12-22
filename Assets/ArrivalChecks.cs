#if RR_VERIFY
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Rivals {
 IEnumerator VerifyLiveArrival(){
  cam.enabled=false;quality=range=2;ApplyGraphics();
  BeginFrameSet("Entry",1280,720,2);
  float end=Time.realtimeSinceStartup+24;
  while(online&&invitation==null&&Time.realtimeSinceStartup<end){
   NetTick();yield return null;
  }
  Ensure(online&&invitation!=null,"no live invitation "+netStatus);
  float pressed=Time.realtimeSinceStartup;
  int meeting=invitation.n;
  SendNet(new RRPacket{op="inviteStart",n=meeting});
  while(online&&Time.realtimeSinceStartup<pressed+3.25f){
   NetTick();inviteHold=Time.realtimeSinceStartup-pressed;yield return null;
  }
  Ensure(online&&invitation!=null,"invitation expired "+netStatus);
  SendNet(new RRPacket{op="join",n=meeting});
  Debug.Log("ENTRY_ACCEPT course="+meeting);
  int samples=0,pictures=0,humans=0,machines=0;
  bool queued=false,lit=false,green=false,rolling=false,film=ReviewOption("-rrlivefilm");
  end=Time.realtimeSinceStartup+20;
  float startRoll=0,peak=0,sweep=0;
  var starts=new Dictionary<int,V>();
  var travel=new Dictionary<int,float>();
  var wheels=new Dictionary<int,float>();
  var turns=new Dictionary<int,float>();
  while(online&&Time.realtimeSinceStartup<end){
   NetTick();PositionLens();MarkerMotion();
   if(racing&&pendingJump==null){
    if(netWait>.15f)queued=true;
    if(netWaiting&&!onlineApproach&&rolling&&countdown>.25f)lit=true;
    if(!netWaiting&&goFlash>0){green=true;break;}
    if(netWaiting){
     if(onlineApproach){
      if(!rolling){rolling=true;startRoll=Time.realtimeSinceStartup;}
      samples++;
      peak=Max(peak,actual);sweep=Max(sweep,Abs(DeltaAngle(angle,cam.transform.eulerAngles.y)));
     }
     foreach(var c in netCars){
      if(c.race!=meeting)continue;
      Vehicle v=car;
      if(c.id!=userId&&!remote.TryGetValue(c.id,out v))continue;
      if(!starts.ContainsKey(c.id)){
       starts.Add(c.id,v.position);travel.Add(c.id,0);wheels.Add(c.id,v.wheelAngle);turns.Add(c.id,0);
       if(c.kind==0)humans++;else machines++;
      }
      travel[c.id]=Max(travel[c.id],Flat(v.position-starts[c.id]).magnitude);
      turns[c.id]+=Abs(DeltaAngle(wheels[c.id],v.wheelAngle));wheels[c.id]=v.wheelAngle;
     }
    }
    if(rolling){
     float at=Time.realtimeSinceStartup-startRoll;
     if(film){
      int index=Min(226,FloorToInt(at*25));
      if(index>=pictures){ReviewCapture(index.ToString("D4"),true,true);pictures=index+1;}
     }else if(pictures<7&&at>.24f+1.16f*pictures)ReviewCapture("grid"+pictures++,false,true);
    }
   }
   yield return null;
  }
  float minTravel=1000,minWheel=10000;
  foreach(var c in travel){
   minTravel=Min(minTravel,c.Value);minWheel=Min(minWheel,turns[c.Key]);
   Debug.Log($"ENTRY_CAR id={c.Key} moved={c.Value:F2}m wheel={turns[c.Key]:F1}");
  }
  Debug.Log($"ENTRY_STATS queue={queued} lights={lit} start={green} samples={samples} sweep={sweep} speed={peak} people={humans} bots={machines} frames={pictures} status={netStatus}");
  Ensure(online&&green&&lit&&queued&&samples>25&&sweep>120&&peak>4,"online approach sequence");
  Ensure(humans==2&&machines==4&&minTravel>=20&&minWheel>1440,"live grid bodies and wheels");
  if(!film)ReviewCapture("depart",false,true);
  EndFrameSet();Disconnect();history.entries.Clear();
  Debug.Log($"APPROACH_UI_PASS min={minTravel:F2} wheel={minWheel:F1} views={pictures}");
 }
}
#endif
