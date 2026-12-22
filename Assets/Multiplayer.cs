using UnityEngine;
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Proc=System.Diagnostics.Process;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;

public partial class Rivals {
 bool online,localGarage,netAdmin,netFriends,netMap,netWaiting,noBoost,netPark,netHold;
 // The departure map is the only pre-drive screen in a road-only session.
 bool RoadOnly=>online&&localGarage&&!canResume;
 bool banking;
 float sendAt,pingAt,inviteHold,inviteEnd,resetAgain,netFade,netWait,netFadeIn,netLast;
 int userId,epoch,serialNet,sequence,onlineCount,netCapacity,ping,netField,netPage;
 string hostAddress="127.0.0.1:7777",netPassword="",recovery="",netStatus="",netTitle="",netPin="",typing="",inputText="";
 RRPacket pendingJump,invitation;
 RRCar[] netCars=Array.Empty<RRCar>();
 readonly Dictionary<int,Vehicle> remote=new Dictionary<int,Vehicle>();
 readonly List<string> messages=new List<string>(),consoleMessages=new List<string>();
 readonly HashSet<int> mutedIds=new HashSet<int>();
 readonly HashSet<int> visibleIds=new HashSet<int>();
 readonly List<int> expiredIds=new List<int>();
 string NetPath=>testing?Path.Combine(Path.GetDirectoryName(Application.dataPath),"TestNetwork"):Path.Combine(Application.persistentDataPath,"Network");
 Pipe netPipe;
 [Serializable] class LocalSave{
  public RRGarage garage;
  public long mask;public int home,difficulty,weather,quality,range,civil,free,camera,music;
  public bool english,hints,radar,all;
  public string nick,history;
  public int[] keys,mix;
 }
 LocalSave offline;
 LocalSave CaptureSave()=>new LocalSave{garage=new RRGarage{owned=owned,car=lastOwned,bank=RoundToInt(bank),
   tune=(int[])tuning.Clone(),parts=(int[])extras.Clone(),paint=(int[])livery.Clone()},
   home=home,mask=completed,difficulty=difficulty,weather=weather,quality=quality,range=range,civil=civilLimit,free=freeLimit,
   camera=cameraFollow,music=music,english=english,hints=hints,radar=radarOn,all=mapAll,nick=driverName,history=JsonUtility.ToJson(history),
   keys=Array.ConvertAll(assigned,x=>(int)x),mix=(int[])levels.Clone()};
 bool SetGarage(RRGarage g){
  if(g==null||g.tune?.Length!=12||g.paint?.Length!=12||g.parts?.Length!=12)return false;
  for(int i=0;i<12;i++)for(int j=0;j<5;j++)
   if(((g.tune[i]>>(j*3))&7)>5||((g.paint[i]>>(j*4))&15)>=shades[j].Length)return false;
  owned=3|(g.owned&4095);bank=Clamp(g.bank,0,1000000000);tuning=g.tune;livery=g.paint;extras=g.parts;
  SelectCar(g.car>=0&&g.car<12&&Owned(g.car)?g.car:0);return true;
 }
 void RestoreSave(LocalSave s,bool full){
  if(s==null)return;
  completed=s.mask&EventMask;home=HomeChoice(s.home);difficulty=Clamp(s.difficulty,0,2);weather=Clamp(s.weather,0,RRWeather.MaxMode);
  if(full){
   if(s.keys?.Length==defaults.Length)assigned=Array.ConvertAll(s.keys,x=>(KeyCode)x);
   if(s.mix?.Length==4)levels=Array.ConvertAll(s.mix,x=>Clamp(x,0,100));
   english=s.english;mapAll=s.all;hints=s.hints;radarOn=s.radar;
   quality=Clamp(s.quality,0,2);range=Clamp(s.range,0,3);cameraFollow=Clamp(s.camera,0,100);
   civilLimit=Clamp(s.civil,0,200);freeLimit=Clamp(s.free,0,100);music=Clamp(s.music,0,10);
   typedName=CleanTag(s.nick??"");if(typedName.Length>=3)AcceptName();ApplyGraphics();
   if(!string.IsNullOrEmpty(s.history)){history=JsonUtility.FromJson<ServerList>(s.history);WriteHistory();}
  }
  SetGarage(s.garage);Save();
 }
 void LaunchLink(string mode){
  if(netPipe!=null)return;
  try{
   string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Network"));
   string exe=Path.Combine(dir,Application.platform==RuntimePlatform.WindowsPlayer?"RivalsServer.exe":"RivalsServer");
   var channel=new Pipe();var proc=channel.process=new Proc();
   var info=proc.StartInfo;
   info.FileName=exe;info.WorkingDirectory=dir;info.Arguments="--link \""+NetPath+"\"";
   info.UseShellExecute=false;info.CreateNoWindow=true;info.RedirectStandardInput=info.RedirectStandardOutput=true;
   info.StandardOutputEncoding=new UTF8Encoding(false);
   proc.Start();
   netPipe=channel;
   channel.Start();
   SendNet(new RRPacket{op=mode,name=driverName,text=mode=="export"?JsonUtility.ToJson(CaptureSave()):hostAddress,pass=netPassword,code=recovery});
   netStatus=T("Очікування…","Waiting…");netPassword=recovery="";
  }catch(Exception ex){netStatus=ex.GetType().Name;CloseLink();}
 }
 void SendNet(RRPacket m){
  if(netPipe==null||netPipe.done)return;
  m.epoch=epoch;
  netPipe.Enqueue(m.op,JsonUtility.ToJson(m)+"\n");
 }
 void CloseLink(){
  var link=netPipe;if(link==null)return;
  if(online)SendNet(new RRPacket{op="bye"});
  link.Complete();
  netPipe=null;
  System.Threading.Tasks.Task.Run(()=>{try{if(!link.process.WaitForExit(1800))link.process.Kill();link.process.Dispose();}catch{}});
 }
 void Disconnect(string reason=""){
  ResetApproach();SaveClaim();CloseLink();netPage=0;netPassword=recovery=typing=inputText="";netPin="";netStatus=reason;invitation=pendingJump=null;
  netFade=netFadeIn=netWait=resetHold=resetCool=0;netHold=netPark=netWaiting=noBoost=false;
  clientLayers=0;trafficInReach.Clear();localGhost=false;lastSoundAt=-1;nextImpactReport=0;
  banking=false;drawResidual=V.zero;yawResidual=0;gridRetry=-1;chordUsed=false;
  if(!online)return;
  historyByCar.Clear();playback=new PlaybackClock();
  remote.Clear();ClearNetProps();netCars=Array.Empty<RRCar>();mutedIds.Clear();messages.Clear();consoleMessages.Clear();
  unbanked=0;ToGarage();RestoreSave(offline,false);offline=null;online=false;LightSetup();Save();Record("offline");
  if(reason!="")netPage=1;
 }
 void NetTick(){
  if(netPipe==null)return;
  try{
   for(int i=0;i<80&&netPipe!=null&&netPipe.Next(out var msg);i++)ReceiveNet(JsonUtility.FromJson<RRPacket>(msg));
  }catch(Exception e){Disconnect("NETWORK / "+e.GetType().Name);return;}
  if(netPipe!=null&&netPipe.Drained){Disconnect(netPipe.error.Length>0?netPipe.error:netStatus.Length>0?netStatus:"DISCONNECTED");return;}
  if(!online)return;
  float now=Time.realtimeSinceStartup;
  if(driving&&now>=cashWrite){cashWrite=now+3;SaveClaim();}
  if(now>=pingAt){pingAt=now+2;SendNet(new RRPacket{op="ping",seq=RoundToInt(now*1000),n=ping});}
  if(pendingJump!=null&&now>=netFade){
   var m=pendingJump;pendingJump=null;ApplyJump(m);netFadeIn=now+.5f;
  }
  playback.Step(Time.unscaledDeltaTime);
  if(driving){DrawProps();if(!wrecked)ShowNetwork(Time.unscaledDeltaTime);}
  if(driving&&!netPark&&!netWaiting&&pendingJump==null&&!wrecked&&now>=sendAt){
   sendAt+=1f/30;
   if(sendAt<=now)sendAt=now+1f/30;
   SendNet(Movement("move",loc,actual));
  }
  if(invitation!=null&&inviteEnd<now){invitation=null;inviteHold=0;}
 }
 void ReceiveNet(RRPacket p){
  float now=Time.realtimeSinceStartup;
  if(p.op=="trust"){netPage=3;netPin=p.pin;netTitle=ServerTitle(p.name);netStatus=$"{p.n} / "+(p.k==0?"∞":p.k.ToString());return;}
  if(p.op=="error"){bool was=online;var page=netPage;Disconnect((p.text??"ERROR").Replace("\n"," "));netPage=was?1:page==4?4:2;return;}
  if(p.op=="exported"||p.op=="imported"){
   CloseLink();netStatus=p.op=="exported"?"Backup.rrprofile":T("Профіль відновлено","Profile restored");
   if(p.op=="imported"&&!online)RestoreSave(JsonUtility.FromJson<LocalSave>(p.text),true);return;
  }
  if(p.op=="welcome"&&!online){
   if(string.IsNullOrEmpty(p.pin)||p.pin.Length!=64){Disconnect("SERVER ID");return;}
   netPin=p.pin;canResume=p.savePosition;cashWrite=0;validCash=0;
   offline=CaptureSave();online=true;netPage=0;netStatus="";netTitle=ServerTitle(p.name);userId=p.id;netCapacity=p.k;
   clientLayers=p.clientContacts?p.contactMask&RRTouch.All:0;
   netFriends=p.friends;netAdmin=p.admin;netMap=p.listed;localGarage=p.shared;serialNet=epoch=sequence=0;
   completed=p.mask&EventMask;home=HomeChoice(p.home);weather=Clamp(p.weather,0,RRWeather.MaxMode);difficulty=Clamp(p.level,0,2);
   if(!SetGarage(localGarage?CaptureSave().garage:p.garage)){Disconnect("GARAGE");return;}
   RememberServer();pickingGarage=localGarage&&!p.flag;SelectDeparture();pingAt=0;Record("online");return;
  }
  if(!online)return;
  switch(p.op){
   case "pong":ping=Clamp(RoundToInt(now*1000)-p.seq,0,9999);break;
   case "text":
    if(p.k==1){messages.Clear();break;}
    if(!p.flag&&p.n==0&&EventNotice(p))break;
    if(!mutedIds.Contains(p.n))AddMessage(p.flag,p.text);break;
   case "frame":
    BufferTraffic(p);completed=p.mask&EventMask;netAdmin=p.admin;
    if(weather!=Clamp(p.weather,0,RRWeather.MaxMode)){weather=Clamp(p.weather,0,RRWeather.MaxMode);LightSetup();}
    if(driving&&!wrecked){unbanked=Clamp(p.amount,0,localGarage?validCash:10000000);resetCool=Clamp(p.cool,0,5);}
    break;
   case "prop":
    if(p.props!=null)foreach(var item in p.props)ReceiveProp(item);
    break;
   case "loose":
    if(!driving||wrecked||p.epoch!=epoch||!float.IsFinite(p.amount+p.speed+p.hp+p.x+p.z))break;
    vel*=Clamp(p.amount,.7f,1);actual=vel.magnitude;
    shake=Max(shake,Min(.088f,p.speed*.003f));Cue(0,Clamp01(p.speed/32)*.72f);
    if(p.hp<1-damage){
     var f=Q.Euler(0,angle,0)*V.forward;
     V normal=XZ(p.x,p.z).normalized;
     damage=Clamp01(1-p.hp);
     Dent(car,ref panel,ref undamaged,normal,f,-Sign(V.Dot(normal,f))*CarSpec.axle,Clamp01(p.speed/68),damage);
     CheckWreck();
    }
    break;
   case "depotDenied":netPark=banking=false;Notify(T("Зупиніться біля в’їзду","Stop near the entrance"));break;
   case "shop":if(!localGarage&&!driving)SetGarage(p.garage);break;
   case "garage":
    if(!netPark||!driving)break;
    home=HomeChoice(p.home);netPark=false;unbanked=0;
    if(localGarage){
     offline.garage=CaptureSave().garage;offline.garage.bank=Min(1000000000,offline.garage.bank+(banking?Clamp(p.n,0,RoundToInt(validCash)):0));
     bank=offline.garage.bank;offline.home=home;
    }else SetGarage(p.garage);
    remote.Clear();validCash=0;SaveClaim();
    if(RoadOnly){
     PersistHybrid();
     Disconnect();
     garageReveal=.23f;
     return;
    }
    ToGarage();garageReveal=.23f;
    banking=false;
    break;
   case "jump":
    if(wrecked||p.epoch<=epoch||!float.IsFinite(p.x+p.z+p.yaw)||Abs(p.x)>13000||Abs(p.z)>11000)return;
    epoch=p.epoch;netHold=false;resetHold=0;gridRetry=-1;
    if(p.text=="grid"){ResetApproach();pendingJump=p;netFade=now+.4f;invitation=null;inviteHold=0;netWaiting=true;paused=mapOpen=settings=false;}
    else ApplyJump(p);
    break;
   case "hit":
    if(!driving||wrecked||p.flag&&p.epoch<=epoch)break;
    if(p.flag){
     if(!float.IsFinite(p.contactX+p.contactZ+p.x+p.z+p.impulse+p.speed)||Abs(p.contactX)>13000||Abs(p.contactZ)>11000)break;
     if(!ContactVelocity(p,vel,Max(TopSpeed+9,actual),out var settled))break;
     epoch=p.epoch;
     V normal=XZ(p.x,p.z).normalized;
     Reconcile(Ground(XZ(p.contactX,p.contactZ),.04f),angle,false);
     vel=settled;
     actual=vel.magnitude;
     if(p.speed>2){
      if(!AlreadyHeard(p,normal)){Cue(0,Clamp01(p.speed/22));shake=Clamp(p.speed*.006f,.04f,.2f);}
      Record("net_contact","closing "+RoundToInt(p.speed*3.6f)+" km/h");
     }
     if(p.speed>3&&p.hp<1-damage){
      V facing=Q.Euler(0,angle,0)*V.forward;
      float axle=-Clamp(V.Dot(facing,normal)*1.5f,-1,1)*CarSpec.axle;
      float force=Clamp01((p.speed-2)/32);
      Incident(axle,normal,facing,force);
      Dent(car,ref panel,ref undamaged,normal,facing,axle,force,Clamp01(1-p.hp));
     }
    }
    damage=Max(damage,Clamp01(1-p.hp));CheckWreck();break;
   case "repaired":if(driving&&!wrecked&&p.epoch>epoch){epoch=p.epoch;Repair();Notify(T("Авто відремонтовано","Repaired"));}break;
   case "reset":resetCool=Clamp(p.cool,0,5);resetAgain=now+Max(.08f,p.sec);if(p.sec==0){netHold=false;resetHold=0;}break;
   case "revoke":if(invitation?.n==p.n){invitation=null;inviteHold=0;}break;
   case "invite":if(p.n>=1&&p.n<=meets.Length&&!racing){invitation=p;inviteFrom=now;inviteEnd=now+Clamp(p.sec,1,180);inviteHold=0;}break;
   case "grid":if(p.n<1||p.n>meets.Length)return;raceClockStamp=0;active=p.n-1;rank=p.rank;marked=-1;checkpoint=1;finished=false;passed=false;elapsed=0;break;
   case "race":
    if(p.n!=active+1||!racing&&pendingJump==null||!float.IsFinite(p.sec+p.amount))break;
    if(netWaiting&&p.sec>=0&&p.sec<1.12f)goFlash=1.12f-p.sec;
    raceClockStamp=now;
    if(netWait==0&&p.amount>0){queueAt=now;queueSpan=p.amount;}
    netWait=Max(0,p.amount);netWaiting=p.sec<0;noBoost=!p.flag;
    countdown=netWait>0?0:Max(0,-p.sec);GridClock(p);elapsed=Max(0,p.sec);rank=p.rank;onlineCount=p.k;
    if(p.gate>checkpoint&&p.gate<=Current.gates){PulseGate();checkpoint=p.gate;NextGate();}
    break;
   case "cancel":{
    if(p.n!=active+1||!racing&&pendingJump==null)break;
    if(pendingJump!=null){ApplyJump(pendingJump);pendingJump=null;netFadeIn=now+.25f;}
    LeaveGrid(p);
    bool expired=p.flag&&racing&&p.n==active+1&&Current.seconds>0;
    if(!expired&&p.sec>0&&float.IsFinite(p.sec)){
     gridRetry=active;retryOrigin=loc;retryEnd=now+Min(15,p.sec);
    }
    ExitOnlineRace();
    if(!expired)Notify(T("Заїзд скасовано","Race cancelled"),Cross,Gold);
    if(expired){
     passed=false;finished=true;resultTime=6;award=0;finishTime=Current.seconds;
     openedCourses.Clear();Cue(4);
    }
    break;
   }
   case "finish":
    if(!racing||p.n!=active+1)break;
    long before=completed;
    if(checkpoint==Current.gates)PulseGate();
    completed=p.mask&EventMask;ExitOnlineRace();rank=Max(1,p.rank);finishTime=p.sec;
    award=Clamp(RoundToInt(p.amount),0,localGarage?Prize(active,rank,true):1000000);
    validCash+=award;SaveClaim();finished=passed=true;resultTime=6;
    CaptureUnlocks(before,false);Cue(rank==1||Current.seconds>0?3:4);break;
  }
 }
 float validCash,cashWrite;
 bool canResume;
 string ClaimKey=>"rrTrip."+netPin+"."+userId;
 void SaveClaim(){
#if !RR_VERIFY && !RR_BOT
  if(online&&canResume&&localGarage&&PlayerPrefs.GetFloat(ClaimKey,-1)!=validCash){
   PlayerPrefs.SetFloat(ClaimKey,Clamp(validCash,0,10000000));PlayerPrefs.Save();
  }
#endif
 }
 float PriorClaim(){
#if !RR_VERIFY && !RR_BOT
  if(canResume)return PlayerPrefs.GetFloat(ClaimKey,0);
#endif
  return 0;
 }
 void PersistHybrid(){
  if(!online||!localGarage||testing)return;
  offline.garage=CaptureSave().garage;
  long mask=completed;int depot=home,mode=difficulty,sky=weather;
  completed=offline.mask;home=offline.home;difficulty=offline.difficulty;weather=offline.weather;
  online=false;try{Save();}finally{online=true;completed=mask;home=depot;difficulty=mode;weather=sky;}
 }
 void ShowNetGrid(RRPacket p){
  // The grid notification can trail the jump if TCP is delayed during
  // the fade. Use the course included in the authoritative placement.
  if(p.race>0&&p.race<=meets.Length)active=p.race-1;
  checkpoint=1;racing=true;NextGate();
  stripeDecimetres=p.k;Grid(false,Clamp(p.k*.1f,0,Current.distance[Current.Gate(1)]));
  netWaiting=true;
 }
 void ApplyJump(RRPacket p){
  netPark=false;resetCool=Clamp(p.cool,0,5);
  if(!driving){
   home=HomeChoice(p.home);
   if(p.n>=0&&p.n<12&&Owned(p.n)&&selected!=p.n)SelectCar(p.n);
   pickingGarage=false;Drive();validCash=0;
   RestoreNetProps();
   if(p.text=="drive"){SaveClaim();return;}
   CloseDoor();
  }
  if(p.text=="grid")ShowNetGrid(p);
  if(p.text=="resume"){validCash=localGarage?Clamp(PriorClaim(),0,p.amount):p.amount;unbanked=validCash;}
  if(p.text=="correction")Reconcile(DrivenPoint(XZ(p.x,p.z),Q.Euler(0,p.yaw,0)*V.forward,.04f,p.tier),p.yaw,true);
  else {var dir=Q.Euler(0,p.yaw,0)*V.forward;PutCar(DrivenPoint(XZ(p.x,p.z),dir,.04f,p.tier),dir);}
  if(p.text=="resume"||p.text=="grid"&&p.hp>=1)RestoreDents(car,p.wear,true);
  damage=Clamp01(1-p.hp);nitro=Clamp01(p.nos);
  if(p.text=="reset")Notify(T("ПОВЕРНЕННЯ НА ДОРОГУ","BACK ON ROAD"));
 }
 void ExitOnlineRace(){
  ResetApproach();racing=paused=mapOpen=netWaiting=noBoost=false;countdown=netWait=0;pendingJump=null;
  ClearStart();NextGate();FindSites();siteHold=0;
 }
 void SendShop(string action,int k=0,int v=0)=>SendNet(new RRPacket{op="shop",text=action,n=selected,k=k,v=v});
 void RequestGarage(bool bankIt){
  if(netPark||!driving||racing||wrecked)return;
  if(RoadOnly&&!bankIt){Disconnect();return;}
  banking=bankIt;resetHold=0;netPark=true;netLast=Time.realtimeSinceStartup;
  SendNet(new RRPacket{op="depot",flag=bankIt});
 }
 void OnlineReset(float dt,bool held){
  if(resetCool>0||netWaiting||!held){
   if(netHold)SendNet(new RRPacket{op="abort",seq=sequence});
   resetHold=0;netHold=false;return;
  }
  if(!netHold){netHold=true;SendNet(new RRPacket{op="begin",seq=++sequence});resetAgain=0;}
  resetHold=Min(3,resetHold+dt);
  if(resetHold>=3&&Time.realtimeSinceStartup>=resetAgain){
   SendNet(new RRPacket{op="end",seq=sequence});resetAgain=Time.realtimeSinceStartup+.3f;
  }
 }
 void ShowNetwork(float dt){
  trafficInReach.Clear();localGhost=false;
  visibleIds.Clear();int built=0;
  foreach(var c in netCars){
   if(c.id==userId){localGhost=c.ghost;FollowGrid(c,dt);continue;}
   if(c.parked||c.model<0||c.model>=(c.kind==1?civilianNames.Length:Fleet.Length)||!float.IsFinite(c.x+c.z+c.yaw+c.speed+c.hp+c.steering+c.drift)||Flat(XZ(c.x,c.z)-loc).sqrMagnitude>760*760)continue;
   if(!historyByCar.TryGetValue(c.id,out var buffer))continue;
   visibleIds.Add(c.id);
   if(remote.TryGetValue(c.id,out var b)&&(b.netModel!=c.model||b.netPaint!=c.paint||b.netRole!=c.kind)){
    DropRemote(c.id,b);b=null;
   }
   if(b==null){
    if(built++>=3)continue;
    bool civilian=c.kind==1;
    int type=civilian?civilTypes[c.model]:c.model;
    b=Make(type,Math.Abs(c.id%6),civilian?civilianNames[c.model]:null,c.kind==0||c.kind==3?c.paint&0xFFFFF:-1);
    b.netModel=c.model;b.netPaint=c.paint;b.netRole=c.kind;
    if(!civilian){
     if(b.plates){b.plates.gameObject.SetActive(false);Destroy(b.plates.gameObject);}
     b.nick=c.name??"Driver";Plates(b);
    }
    (civilian?commuters:rivals).Add(b);remote.Add(c.id,b);
   }
   var pose=buffer.Sample(playback.cursor);
   var f=Q.Euler(0,pose.yaw,0)*V.forward;
   var pt=DrivenPoint(pose.point,f,0,c.level);pt.y=SurfaceHeight(pt)+.019f;
   if(clientLayers!=0)SeeBody(c,b,pose,f,ref pt,dt);
   var q=Incline(pt,f);
   float travel=Flat(pt-b.position).magnitude;
   float steer=0;
   if(travel>.004f&&travel<5&&b.heading.sqrMagnitude>.5f){
    float turn=V.SignedAngle(Flat(b.heading),f,V.up)*Deg2Rad;
    steer=Clamp(Atan(2*Fleet[b.type].axle*turn/travel)*Rad2Deg,-33,33);
   }
   if(Abs(pose.steering)>.1f)steer=pose.steering;
   b.wheelSteer=MoveTowards(b.wheelSteer,steer,Min(dt,.1f)*107);
   bool ruined=c.hp<=0;
   RestoreDents(b,c.wear);
   if((ruined||Abs(c.drift)>4||b.hp>c.hp+.02f)&&travel<3&&travel>.001f&&dt>.0001f){
    float skid=InverseLerp(.2f,7,travel/dt);
    CivilSkid(b,pt,q,skid,skid);
   }
   b.hp=Clamp01(c.hp);b.trackDir=b.heading=f;b.roadSpeed=pose.speed;b.inEvent=c.race>0;
   b.driftYaw=pose.drift;b.rig.remotePedals=true;b.rig.brakeSignal=pose.braking&&!ruined;
   b.Show(pt,q,ruined?0:pose.reverse?-pose.speed:pose.speed,b.wheelSteer,dt);
   if(ruined)DrawBurn(b,c.burnUntil,playback.cursor,dt);
   b.rig.networkBoost=c.boost&&!ruined;
  }
  expiredIds.Clear();foreach(var pair in remote)if(!visibleIds.Contains(pair.Key))expiredIds.Add(pair.Key);
  foreach(int id in expiredIds){
   DropRemote(id,remote[id]);
  }
 }
}
