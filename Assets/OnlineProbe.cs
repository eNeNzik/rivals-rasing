#if RR_VERIFY
using UnityEngine;
using System.Collections;
public partial class Rivals {
 void CheckContactMotion(){
  Vector3 predicted=Vector3.zero;
  var hit=new RRPacket{op="hit",flag=true,speed=18.9f,impulse=19.656f,x=-1,z=0,after=new RRVelocity{x=-7.656f,z=0}};
  for(int i=0;i<6;i++){
   Ensure(ContactVelocity(hit,predicted,57,out predicted)&&Mathf.Abs(predicted.x+7.656f)<.001f,"do not add a second collision impulse");
  }
  hit.after.z=float.NaN;
  Ensure(!ContactVelocity(hit,predicted,57,out _),"invalid velocity ignored");
  hit.after=new RRVelocity();
  Ensure(ContactVelocity(hit,predicted,57,out predicted)&&predicted==Vector3.zero,"stationary correction");
  Debug.Log("NET_CONTACT_PASS repeated=6 limit=57 result=7.656 final=0");
 }
 void CheckPlayback(){
  var clock=new PlaybackClock();
  var trail=new TrailBuffer();
  var sample=new RRCar{speed=20,yaw=359};
  trail.Add(sample,10);sample.z=2;sample.yaw=1;trail.Add(sample,10.1);
  var middle=trail.Sample(10.05);
  Ensure(Mathf.Abs(middle.point.z-1)<.001f&&Mathf.Abs(Mathf.DeltaAngle(middle.yaw,0))<.01f,"short yaw and halfway position");
  Ensure(trail.Sample(10.8).point.z<=2.81f,"bounded extrapolation");
  sample.speed=0;sample.warp++;sample.z=6;trail.Add(sample,10.2);
  Ensure(trail.Sample(10.12).point.z==6&&trail.Sample(10.6).point.z==6,"no drift through warp or at rest");
  trail=new TrailBuffer();
  float peak=0,last=0;
  sample.speed=20;
  int frame=0;
  for(int i=0;i<480;i++){
   double now=i/60.0;
   while(frame*.05+(frame%7==2?.075:0)<=now){
    double stamp=frame*.05;
    Ensure(clock.Frame(stamp,now),"ordered snapshots");
    sample.z=frame++;trail.Add(sample,stamp);
   }
   clock.Step(1f/60);
   float z=trail.Sample(clock.cursor).point.z;
   Ensure(z>=last-.001f,"no rewind on packet bursts");
   peak=Mathf.Max(peak,z-last);last=z;
  }
  Ensure(!clock.Frame(clock.latest-.01,9)&&peak<.46f&&last>153&&clock.Delay>.08f,"jitter playback");
  Debug.Log("NET_PLAYBACK_PASS peak="+peak+" delay="+clock.Delay);
 }
 void CheckReplicas(){
  var other=Make(0,1);
  try{
   other.Show(loc+Vector3.right*5,Quaternion.identity,0,0);
   var marks=System.Convert.ToBase64String(new byte[]{255,218,219,122,127,37,190,201});
   RestoreDents(other,marks);
   Ensure(other.bent&&other.bent.vertices.Length==other.original.Length,"rebuild contact geometry");
   float Error(){
    float max=0;
    var moved=other.bent.vertices;
    for(int j=0;j<moved.Length;j++)max=Mathf.Max(max,(moved[j]-other.original[j]).magnitude);
    return max;
   }
   float displacement=Error();Ensure(displacement>.02f,"replicated dents");
   RestoreDents(other,marks);Ensure(Mathf.Abs(Error()-displacement)<.0001f,"idempotent damage");
   RestoreDents(other,null);Ensure(Error()<.0001f,"network repair restores mesh");
   DrawBurn(other,40,35,.02f);
   Ensure(Mathf.Abs(other.burn-5)<.001f&&!other.charred,"late fire age");
   DrawBurn(other,40,40.1,.02f);Ensure(other.charred&&other.burn==0,"blackened after expiry");
   var keys=new System.Collections.Generic.HashSet<string>();
   foreach(var pair in loose){
    int id=pair.Key;var prop=pair.Value;
    string kind=barriers[id].kind;
    if(!keys.Add(kind)||broken.Contains(id))continue;
    var original=prop.t.position;
    var item=new RRDebris{id=id,kind=kind,x=original.x+2,z=original.z+4,yaw=60,twist=8,duration=.75f,
      revision=20,stamp=playback.cursor-.1,born=playback.cursor-3,sleeping=true};
    if(item.born<0){item.born=0;item.stamp=playback.cursor;}
    ReceiveProp(item);DrawProps();
    Ensure(broken.Contains(id)&&Mathf.Abs(prop.t.position.x-item.x)<.005f,"late fallen "+kind);
    item=new RRDebris{id=id,kind=kind,x=item.x-5,z=item.z,yaw=86,twist=34,duration=.75f,
      revision=33,stamp=playback.cursor,born=item.born,sleeping=true};
    ReceiveProp(item);DrawProps();
    Ensure(Mathf.Abs(prop.t.position.x-item.x)<.005f,"moved "+kind);
    netProps.Remove(id);broken.Remove(id);prop.t.SetPositionAndRotation(original,prop.rest);
   }
   Ensure(keys.Count>=7,"replicated object families");
   Debug.Log("NET_REPLICA_PASS families="+keys.Count+" age=15s fire=5s dents="+displacement);
  }finally{
   if(other.bent)Destroy(other.bent);
   Destroy(other.body.gameObject);
  }
 }
 void CheckGridStripe(){
  int initial=active,gate=checkpoint;
  for(int i=0;i<meets.Length;i++){
   ShowNetGrid(new RRPacket{race=i+1,k=355});
   Vector3 line=EventPoint(35.5f,0,out _);
   Ensure(active==i&&checkpoint==1&&startingGrid.activeSelf&&
    Vector3.Distance(startingGrid.transform.position,line)<.005f,"server course start stripe "+i);
   ExitOnlineRace();
  }
  active=initial;checkpoint=gate;
  Debug.Log("NET_GRID_PASS aligned with course before grid notification n="+meets.Length);
 }
 void CheckMenuCamera(){
  cameraMode=0;
  foreach(var menu in new[]{"pause","settings","map"}){
   paused=menu=="pause";settings=menu=="settings";mapOpen=menu=="map";
   chaseReady=false;ChasePose(.016f,out var eye,out _);
   float expected=viewY,target=eyeAim;
   viewY+=3;eyeAim-=3;
   for(int i=0;i<42;i++)ChasePose(ChaseStep(0,1f/60),out _,out _);
   Ensure(Mathf.Abs(viewY-expected)<.02f&&Mathf.Abs(eyeAim-target)<.02f,"online camera "+menu);
  }
  paused=settings=mapOpen=false;
  Debug.Log("NET_MENU_CAMERA_PASS");
 }
 IEnumerator OnlineProbe(){
  var args=System.Environment.GetCommandLineArgs();
  int ix=System.Array.IndexOf(args,"-rrnet");if(ix<0)yield break;
  holding=true;
  float before=bank;long solo=completed;
  netHistoryTest=true;history=new ServerList();
  hostAddress="127.0.0.1:"+int.Parse(args[ix+1]);netPage=2;LaunchLink("connect");
  float end=Time.realtimeSinceStartup+15;
  while(!online&&netPipe!=null&&Time.realtimeSinceStartup<end){
   NetTick();
   if(netPage==3){SendNet(new RRPacket{op="accept",pin=netPin});netPage=2;}
   yield return null;
  }
  Ensure(online,"connect "+netStatus);
  bool hybrid=localGarage,roadSession=RoadOnly;
  Ensure(hybrid==pickingGarage,"initial garage mode");
  Debug.Log("NET_UI_JOIN "+(hybrid?"hybrid":"dedicated"));
  pickingGarage=true;LeaveFrom(0);
  float start=Time.realtimeSinceStartup;
  do{
   NetTick();
   if(exitTimer>0)AnimateExit(Mathf.Min(.08f,Time.unscaledDeltaTime));
   yield return null;
  }while(online&&Time.realtimeSinceStartup<start+9&&(!driving||exitTimer>0||Time.realtimeSinceStartup<start+4));
  Ensure(online&&driving&&exitTimer==0,"drive "+netStatus);
  if(ReviewOption("-rrarrival")){yield return VerifyLiveArrival();yield break;}
  CheckContactMotion();CheckPlayback();CheckGridStripe();CheckMenuCamera();CheckReplicas();
  // A collision also changes epoch. Only a reset grants the five-second
  // cooldown. Keep the key held until both conditions are met.
  int prior=epoch;float began=Time.realtimeSinceStartup;end=began+6;
  while(online&&(epoch==prior||resetCool<=0)&&Time.realtimeSinceStartup<end){
   OnlineReset(Time.unscaledDeltaTime,true);NetTick();yield return null;
  }
  Ensure(epoch>prior&&resetCool>0&&Time.realtimeSinceStartup-began>=3,"R cooldown "+epoch+" "+resetCool);
  Debug.Log("NET_DELAY_RETURN epochs="+(epoch-prior)+" seconds="+(Time.realtimeSinceStartup-began)+" ping="+ping);
  Debug.Log("NET_UI_RESPAWN "+Vector3.Distance(loc,doors[0]));
  // Drive out and back along the lane to earn CR through the normal protocol.
  Vector3 origin=loc,forward=Quaternion.Euler(0,angle,0)*Vector3.forward;
  float travel=0;
  while(online&&travel<26){
   float step=Mathf.Min(26-travel,Mathf.Min(.05f,Time.unscaledDeltaTime)*12);
   travel+=step;actual=12;loc=origin+forward*Mathf.Min(travel,26-travel);
   validCash+=step*.053f;NetTick();yield return null;
  }
  // The scripted route is over. Resolve any delayed contact with the
  // actual handbrake and server pose before attempting one deposit.
  float quiet=0;int brakeEpoch=epoch;end=Time.realtimeSinceStartup+5;
  float settle=Mathf.Max(.5f,.24f+ping*.001f);
  while(online&&quiet<settle&&Time.realtimeSinceStartup<end){
   NetTick();
   float dt=Mathf.Min(.08f,Time.unscaledDeltaTime);
   DriveFrame(dt,0,0,true,false);
   quiet=epoch==brakeEpoch&&actual<.3f?quiet+dt:0;
   brakeEpoch=epoch;
   yield return null;
  }
  FindSites();
  Debug.Log("NET_DELAY_PARK quiet="+quiet+" speed="+actual+" door="+Vector3.Distance(doors[0],loc));
  Ensure(online&&quiet>=settle&&AtStart&&nearGarage==0,"ready to bank after braking");
  float earned=Mathf.Round(unbanked);float startBank=bank;
  Ensure(earned>0,"CR from driving");
  EnterDepot(true);end=Time.realtimeSinceStartup+4;
  while(online&&netPark&&Time.realtimeSinceStartup<end){NetTick();yield return null;}
  Ensure(!driving&&!netPark&&online!=roadSession&&netStatus=="","bank and park "+netStatus);
  Ensure(bank==startBank+earned,"exact deposit "+earned+" CR");
  Debug.Log("NET_UI_BANK "+earned+" CR connected="+online);
  if(online)Disconnect();
  Ensure(completed==solo&&bank==before+(hybrid?earned:0),"solo save isolation");
  string address=hostAddress,title=netTitle;
  history=new ServerList();hostAddress="";ReadHistory();
  Ensure(history.entries.Count==1&&history.entries[0].title==title,"server name saved");
  netPage=1;pressStart=pointer=new Vector2(1073,532);clicking=true;DrawUI();clicking=false;
  history=new ServerList();ReadHistory();
  Ensure(history.entries.Count==1&&history.entries[0].fav,"favourite stored");
  pressStart=pointer=new Vector2(682,532);clicking=true;DrawUI();clicking=false;pointer=Vector2.zero;
  Ensure(netPage==2&&hostAddress==address,"select by display name");
  Debug.Log("NET_UI_HISTORY "+title);
  if(roadSession){
   IEnumerator Reconnect(){
    yield return new WaitForSecondsRealtime(.4f);
    netPage=2;LaunchLink("connect");float limit=Time.realtimeSinceStartup+15;
    while(!online&&netPipe!=null&&Time.realtimeSinceStartup<limit){NetTick();yield return null;}
    Ensure(RoadOnly&&pickingGarage,"rejoin to map "+netStatus);
   }
   void ClickPanel(float x,float y){
    pressStart=pointer=new Vector2(x,y);clicking=true;DrawUI();clicking=false;pointer=Vector2.zero;
   }
   yield return Reconnect();
   ClickPanel(1400,55);
   Ensure(!online&&!driving,"back from departure disconnects");
   yield return Reconnect();
   LeaveFrom(0);float limit=Time.realtimeSinceStartup+6;
   while(online&&!driving&&Time.realtimeSinceStartup<limit){NetTick();yield return null;}
   Ensure(driving,"drive again");AnimateExit(4);paused=true;
   ClickPanel(422,566);Ensure(!online&&!driving&&!netPark,"pause only disconnects");
   Debug.Log("NET_UI_EXIT_MAP_PAUSE_PASS");
   yield return Reconnect();
   LeaveFrom(0);limit=Time.realtimeSinceStartup+4.15f;
   while(online&&Time.realtimeSinceStartup<limit){
    NetTick();if(exitTimer>0)AnimateExit(Mathf.Min(.09f,Time.unscaledDeltaTime));yield return null;
   }
   Ensure(driving&&online,"wreck setup");
   damage=1;CheckWreck();
   Ensure(wrecked&&online,"crash screen before disconnect");
   float until=Time.realtimeSinceStartup+ReturnDelay-.4f;
   while(Time.realtimeSinceStartup<until){
    NetTick();WreckTimer(Mathf.Min(.05f,Time.unscaledDeltaTime));yield return null;
   }
   Ensure(wrecked&&online,"stay connected during crash display");
   WreckTimer(ReturnDelay);
   Ensure(!online&&!driving&&!wrecked&&bank==before+earned,"wreck disconnects without cash");
   Debug.Log("NET_UI_EXIT_WRECK_PASS");
  }
  netPage=0;netHistoryTest=false;
  Debug.Log("NET_UI_PASS");
 }
}
#endif
