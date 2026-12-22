using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals : MonoBehaviour {
 float previewAngle=39;Transform studio,world; Camera cam; Light sun;
 class Vehicle {
  public Rig rig;public float radius=.37f;
  public float bumperPressure,moveSeconds,roofHeight=1.37f;
  public int frontMask,netModel,netPaint,netRole,seenWarp=-1;
  public float halfBody,sideBody,reportAt,soundAt,kickAt;
  public V predictShift;
  public string netWear;
  public float laneAngle,wheelSteer;
  public TireMotion dirtMotion;
  public bool onDirt;
  public LODGroup detail;
  public float detailSize;
  public V beforeMove,trackDir;
  public int driverId,threatId,passId;
  public float roadSpeed=-1,laneGoal,queueGap,reaction,notice,escapeTime,mergeTime,planTimer,speedLimit;
  public bool closeTraffic,passing,cornering,rejoining;
  public float roadS,turnDistance,blockedStep,turnU,turnEntry,senseTime;
  public int itinerary,turnCount,stops;
  public bool queuePass;
  public TurnOption junction;
  public Bend bend,bypassPath;
  public float bypassExit;
  public bool bypass;
  public Junction gate;
  public float stopLine=14,stoppedFor,toGate,waiting,scanExit,gateWait,heldFor,arcShift,arcCheck;
  public bool exitBlocked,admitted;
  public Transform body,plates;public string nick;public NameLines tag;public V position,origin;public float skipped;public bool leaving; public List<Transform> wheels=new List<Transform>();
  public Vehicle opponent;public float nextDuel,huntDelay,burn,flare,fuel=1,burst,nosDelay,driftYaw,extraSpeed;
  public bool charred,sliding,civil;public float passTime,passSide,previousGap;public bool inEvent;public V roadPoint;public V drift,heading; public float tumble;public int roam=-1,node,sign;public float travel,pace,lane,wheelAngle,hp=1,cool,attack,think,stagger,push,offset;
  public int nextRing=1;public bool completingRun;
  public int type;public bool done;public Mesh bent;public Vector3[] original; public Q correction; public bool forwardZ;
  public void Show(V p,Q q,float speed,float steer,float dt=-1){
   position=p;body.SetPositionAndRotation(p,q*correction);wheelAngle=Repeat(wheelAngle+(dt<0?Time.deltaTime:dt)*speed*(Rad2Deg/radius),360);
   Q roll=Q.AngleAxis(wheelAngle,V.right),front=Q.AngleAxis(steer,V.up)*roll;
   for(int i=0;i<wheels.Count;i++)wheels[i].localRotation=(frontMask&(1<<i))!=0?front:roll;
   rig?.Motion(this,speed,steer,dt<0?Time.deltaTime:dt);
  }
 }
 Vehicle car; List<Vehicle> rivals=new List<Vehicle>();
 readonly string[] paints={"F54616","00AAC6","FFB423","F4F5FD","7643BE","277ACD"};
 Vehicle Make(int type,int color,string commuter=null,int networkPaint=-1){
  var model=Instantiate(Resources.Load<GameObject>(commuter??Fleet[type].asset));
  var v=new Vehicle{body=model.transform,type=type,civil=commuter!=null,driverId=++driverSerial};
  v.queueGap=1.45f+Repeat(v.driverId*.618034f,1)*2.65f;
  v.reaction=.34f+Repeat(v.driverId*.381966f+.27f,1)*.29f;
  Coach(v,color,commuter,networkPaint);
  v.correction=Q.Euler(0,v.forwardZ?0:180,0);
  if(!v.civil){
   v.nick=color<0?driverName:BotHandle();
   Plates(v);
  }
  if(color>=0)PopulationLOD(v);
  return v;
 }
 V loc,vel;float angle,nitro=1,spin,steer,elapsed,countdown,unbanked,bank,multi=1,tipTime,finishTime,slide;
 float actual,lookYaw,lookPitch=14,zoom=6;
 int selected,checkpoint,index,rank,music,cameraMode,weather;
 bool english,bots,driving,racing,settings,paused,finished,testing,boost;
 string tip="";
 AudioSource motor,tune;
 string T(string uk,string en)=>english?en:uk;
 bool Key(KeyCode k)=>Input.GetKey(Rebound(k));
 bool Tap(KeyCode k)=>Input.GetKeyDown(Rebound(k));
 void Start(){
  OpenJournal();
#if RR_BOT
  try{Initialize();StartCoroutine(BotSteps());}
  catch(System.Exception ex){Record("bot_failed",ex.GetType().Name+" "+ex.Message.Split('\n')[0]);Debug.LogException(ex);Application.Quit(2);}
#else
#if RR_VERIFY
  try{Initialize();}catch(System.Exception ex){
   Debug.LogException(ex);Application.Quit(2);
  }
#else
  Initialize();
#endif
#endif
 }
 void Initialize(){
#if RR_VERIFY
  if(ReviewOption("-rrsurvey")){testing=true;Survey();return;}
#endif
#if RR_VERIFY || RR_BOT
  testing=true;
  int Read(string k,int val)=>val;
#else
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rrtest")>=0){
   Debug.Log("Use the isolated Release.Verify build for tests.");enabled=false;Application.Quit();return;
  }
  testing=false;
  int Read(string k,int val)=>PlayerPrefs.GetInt(k,val);
#endif
  owned=3|Read("owned05",3);selected=Clamp(Read("car",0),0,Fleet.Length-1);if(!Owned(selected))selected=0;lastOwned=selected;english=Read("lang",0)>0;music=testing?0:Clamp(Read("playlist07",Read("track",1)==0?0:1),0,10);remember=Clamp(Read("lastPlaylist",1),1,10);
  for(int i=0;i<levels.Length;i++)levels[i]=Clamp(Read("mix"+i,levels[i]),0,100);
  mapAll=Read("wholeMap",0)>0;hints=Read("tips",1)>0;traffic=!testing;radarOn=Read("radar",1)>0;
  for(int i=0;i<assigned.Length;i++)assigned[i]=(KeyCode)Read("mapping"+i,(int)defaults[i]);
  ReadProfile();cameraFollow=Clamp(Read("cameraFollow08",50),0,100);
  civilLimit=Clamp(Read("civilians08",50),0,200);
  freeLimit=Clamp(Read("freeRivals08",20),0,100);
  bots=true;
  completed=ReadProgress(Read("completed02",0),Read("completedHigh10",0));home=Clamp(Read("depot02",0),0,GarageCount-1);bank=Read("credits",0);weather=Clamp(Read("weather",0),0,RRWeather.MaxMode);
  difficulty=Clamp(Read("difficulty",1),0,2);quality=Clamp(Read("quality",1),0,2);range=Clamp(Read("range",1),0,3);
  for(int i=0;i<Fleet.Length;i++){tuning[i]=Read("tuning"+i,0);livery[i]=Read("livery"+i,0);extras[i]=Read("extras"+i,0);}
  if(testing)AudioListener.volume=0; QualitySettings.vSyncCount=0;Application.targetFrameRate=testing?60:100;
  paint=Resources.Load<Shader>("Valdoria");sky=new Material(Resources.Load<Shader>("Sky"));RenderSettings.skybox=sky;
  cam=new GameObject("Lens").AddComponent<Camera>();cam.gameObject.AddComponent<AudioListener>();
  cam.farClipPlane=4400;cam.nearClipPlane=.065f;
  sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;RenderSettings.sun=sun;
  ApplyGraphics();InitMesh();Garage();Landscape();
#if RR_BOT
  cam.enabled=false;motor=gameObject.AddComponent<AudioSource>();tune=gameObject.AddComponent<AudioSource>();
#else
  InitUI();ButtonAudio();Camera.onPostRender+=PaintScreen;AudioSetup();CreateEffects();MixSettings();
#endif
  SelectCar(selected);ToGarage();ReadHistory();
#if RR_VERIFY
  StartCoroutine(Probe());
#endif
 }
 void Save(){
  if(online){if(localGarage&&!driving)PersistHybrid();return;}
#if !RR_VERIFY && !RR_BOT
  PlayerPrefs.SetInt("completed02",unchecked((int)completed));PlayerPrefs.SetInt("completedHigh10",(int)(completed>>32));PlayerPrefs.SetInt("depot02",home);PlayerPrefs.SetInt("credits",RoundToInt(bank));PlayerPrefs.SetInt("car",lastOwned);PlayerPrefs.SetInt("owned05",owned);
  PlayerPrefs.SetInt("cameraFollow08",cameraFollow);
  PlayerPrefs.SetInt("freeRivals08",freeLimit);PlayerPrefs.SetInt("civilians08",civilLimit);
  PlayerPrefs.SetInt("lang",english?1:0);PlayerPrefs.SetInt("playlist07",music);PlayerPrefs.SetInt("lastPlaylist",remember);
  for(int i=0;i<levels.Length;i++)PlayerPrefs.SetInt("mix"+i,levels[i]);
  for(int i=0;i<assigned.Length;i++)PlayerPrefs.SetInt("mapping"+i,(int)assigned[i]);
  PlayerPrefs.SetInt("wholeMap",mapAll?1:0);
  PlayerPrefs.SetInt("tips",hints?1:0);PlayerPrefs.SetInt("radar",radarOn?1:0);
  PlayerPrefs.SetInt("difficulty",difficulty);PlayerPrefs.SetInt("quality",quality);PlayerPrefs.SetInt("range",range);
  for(int i=0;i<Fleet.Length;i++){PlayerPrefs.SetInt("tuning"+i,tuning[i]);PlayerPrefs.SetInt("livery"+i,livery[i]);PlayerPrefs.SetInt("extras"+i,extras[i]);}
  PlayerPrefs.SetInt("weather",weather);PlayerPrefs.Save();
#endif
 }
 void SelectCar(int n){
  if(panel){Destroy(panel);panel=null;}
  if(car!=null){car.body.gameObject.SetActive(false);Destroy(car.body.gameObject);}
  swatchCar=null;
  selected=n;SetMotor(n);confirm=-1;if(Owned(n))lastOwned=n;car=Make(n,-1);MeasureChassis();car.Show(V.zero,Q.identity,0,0);Save();
 }
 void ToGarage(){pickingGarage=false;ClearStart();chaseReady=false;ClearTraffic();CloseDoor();garageDrag=false;orbitSpeed=0;idleView=0;car.wheelAngle=0;RestSuspension();jetLevel=0;resetVisible=0;workshop=video=false;siteHold=resetHold=0; wrecked=false;Repair();RestoreProps();countdown=0;mapOpen=false;marked=-1;checkpointArch.SetActive(false);
  driving=racing=paused=settings=finished=false;
  ClearRivals();
  studio.gameObject.SetActive(true);world.gameObject.SetActive(false);car.Show(V.zero,Q.identity,0,0);
  boost=false;motor.volume=0;LightSetup();Save();Record("garage",depots[home]);
 }
 void ResetAt(int i,float lane=2){
  PutCar(Ground(road[Mod(i)]+Right(i)*lane,.042f),Forward(Mod(i)));
 }
 void Drive(){
  tracking=false;brakeLevel=0;workshop=false;
  if(!Owned(selected))return;
  FitPreview();
  studio.gameObject.SetActive(false);world.gameObject.SetActive(true);driving=true;
  FromHome();nitro=1;multi=1;unbanked=0;cameraMode=0;tipTime=0;
  LightSetup();if(!online)RefreshBots(false);if(!testing||online)ExitGarage();Record("leave",depots[home]);
 }
 void RefreshBots(bool grid){
  ClearRivals();
  if(!grid){
   ambientTimer=0;
   for(int j=0;j<Min(FreeTarget,3);j++)SpawnFree();
   return;
  }
  if(Current.seconds>0||testing&&!bots)return;
  for(int i=0;i<4;i++){
   var b=Make((i+selected*2)%Min(Fleet.Length,Max(4,selected+2)),(i+2)%paints.Length);rivals.Add(b);
   b.inEvent=true;b.travel=i<2?9:18;b.lane=(i%2==0?-1:1)*(i<2?4.97f:1.85f);b.pace=TrafficPhysics.RacePace(difficulty,i,TopSpeed);
   if(active!=0)b.lane=(i%2==0?-1:1)*2.2f;
   b.offset=b.lane;b.think=.7f+i*.47f;
   b.Show(EventPoint(b.travel,b.lane,out var yaw),yaw,0,0);
   b.trackDir=Flat(yaw*V.forward).normalized;b.beforeMove=b.position;b.laneGoal=b.lane;
  }
 }
 void Race(){Begin(active);}
 float tipStart;
 Color tipColor;
 int tipMark;
 void Notify(string msg,int glyph=RoadIcon,Color? tint=null){
  if(tip!=msg||tipTime<=0)tipStart=Time.unscaledTime;
  tip=msg;tipTime=3;tipMark=glyph;tipColor=tint??Ice;
 }
 void EnterDepot(bool deposit){
  if(online){RequestGarage(deposit);return;}
  if(returnFade>0)return;
  cashIn=deposit;returnFade=.5f;paused=false;
 }
 void Deposit(){
  if(nearGarage>=0)home=nearGarage;bank+=RoundToInt(unbanked);unbanked=0;multi=1;Record("deposit",depots[home]);Save();ToGarage();
 }
 bool AtStart=>nearGarage>=0&&actual<4.2f&&!racing;
 void Update(){
#if RR_BOT
  return;
#else
#if RR_VERIFY
  if(holding)return;
#endif
  MusicTick();
  NetTick();if(NetworkInput())return;
  if(naming){EnterName();return;}
  if(listen>=0){CaptureKey();return;}
  FrameStats();
  if(!testing&&Tap(KeyCode.M))ToggleMusic();
  if(!testing&&Tap(KeyCode.N)){radarOn=!radarOn;Save();}
  resetVisible=MoveTowards(resetVisible,resetHold+resetCool>0?1:0,Time.unscaledDeltaTime*6.5f);
  if(returnFade>0){
   returnFade=Max(0,returnFade-Time.unscaledDeltaTime);
   if(returnFade==0){if(cashIn)Deposit();else{unbanked=0;ToGarage();}garageReveal=.23f;}
   return;
  }
  garageReveal=Max(0,garageReveal-Time.unscaledDeltaTime);
  if(!testing&&invitation==null&&Tap(KeyCode.F8))Bookmark();
  if(exitTimer>0){AnimateExit(Time.deltaTime);return;}
  if(wrecked){Clicks();if(wrecked)WreckTimer(Time.unscaledDeltaTime);return;}
  bool choosing=pickingGarage;
  Clicks();if(naming||exitTimer>0||returnFade>0||listen>=0)return;
  if(choosing||pickingGarage){
   if(choosing&&pickingGarage)DepartureInput();
   return;
  }
  if(!testing&&driving&&!paused&&!settings&&Tap(KeyCode.Tab)){if(mapOpen){mapOpen=false;mapFocus=-1;}else OpenMap();}
  if(mapOpen){resetHold=siteHold=0;
   if(Tap(KeyCode.Escape)){mapOpen=false;mapFocus=-1;return;}
   AtlasInput();
   CoastOnline();motor.volume=0;return;
  }
  if(!testing&&Tap(KeyCode.Escape)){
   if(confirm>=0){confirm=-1;return;}
   if(population){population=false;ApplyDensity();Save();}
   else if(audioPanel||bindings){audioPanel=bindings=false;Save();}
   else if(video){video=false;Save();}
   else if(workshop)workshop=false;
   else if(settings){settings=false;Save();}
   else if(driving)paused=!paused;
  }
  if(!driving){
   if(!testing)GarageOrbit();
   if(!settings&&!testing&&!workshop){
    if(Tap(KeyCode.LeftArrow))Browse(-1);else if(Tap(KeyCode.RightArrow))Browse(1);
    if(Tap(KeyCode.Return))AcceptCar();
   }
   return;
  }
  if(paused||settings){if(online&&paused&&!racing)FindSites();resetHold=siteHold=0;CoastOnline();motor.volume=0;return;}
  float dt=Min(Time.deltaTime,.2f);tipTime-=dt;AdvanceLoose(dt);if(!racing)FindSites();
  if(finished&&(resultTime-=dt)<=0)finished=false;
  if(!testing&&racing&&Tap(KeyCode.F6)){CancelRace();return;}
  if(online&&(netWaiting||netPark||pendingJump!=null)){MotorSound(onlineApproach?actual:0,onlineApproach&&brakeLevel==0?.31f:0,dt);return;}
  if(!testing){
   if(racing&&!online&&Tap(KeyCode.F5)){Race();return;}
   if(arrivalTime<=0&&Tap(KeyCode.C)){cameraMode=(cameraMode+1)%3;lookYaw=angle+180;}
   if(arrivalTime<=0)ResetInput(Time.unscaledDeltaTime,Key(KeyCode.R));
   if(!racing){SiteKeys(dt);if(!driving||returnFade>0)return;}
  }
  if(cameraMode==2){
   lookYaw+=Input.GetAxis("Mouse X")*3;lookPitch=Clamp(lookPitch-Input.GetAxis("Mouse Y")*2,2,78);zoom=Clamp(zoom-Input.mouseScrollDelta.y,3.5f,10);
  }
  if(arrivalTime>0){PullUp(dt);MotorSound(0,0,dt);return;}
  if(countdown>0){
   countdown=Max(0,countdown-dt);MotorSound(0,0,dt);
   if(countdown==0)goFlash=1.12f;
   return;
  }
  goFlash=Max(0,goFlash-dt);
  float throttle=((Key(KeyCode.W)||Key(KeyCode.UpArrow))?1:0)-((Key(KeyCode.S)||Key(KeyCode.DownArrow))?1:0);
  float turn=((Key(KeyCode.D)||Key(KeyCode.RightArrow))?1:0)-((Key(KeyCode.A)||Key(KeyCode.LeftArrow))?1:0);
  if(testing) {throttle=1;turn=0;}
  DriveFrame(dt,throttle,turn,siteHold>0||Key(KeyCode.Space),Key(KeyCode.LeftShift)||Key(KeyCode.RightShift));
#endif
 }
 // Preserve all elapsed time down to 5 FPS, but never spend an unbounded
 // time catching up after minimising or suspending the game.
 void DriveFrame(float dt,float gas,float turn,bool handbrake,bool nos){
  if(dt<=0)return;
  int n=TireMotion.Substeps(dt);
  for(int i=0;i<n&&!wrecked&&driving;i++){
   touchStart=i/(float)n;touchEnd=(i+1)/(float)n;
   Sim(dt/n,gas,turn,handbrake,nos);
  }
 }
 void AdvanceLoose(float dt){
  if(dt<=0)return;
  int n=TireMotion.Substeps(dt);
  for(int i=0;i<n;i++)Fall(dt/n);
 }
 void Sim(float dt,float gas,float turn,bool brake,bool nos){
  DriveSample(dt,gas,turn,brake);
  Q q=Q.Euler(0,angle,0);V f=q*V.forward,r=q*V.right;
  float longitudinal=V.Dot(vel,f),lateral=V.Dot(vel,r);
  float speed=Abs(longitudinal);
  impactDelay=Max(0,impactDelay-dt);shake=MoveTowards(shake,0,dt*.69f);
  bool dirt=LooseRoad(loc);
  NitroInput(nos&&(!online||!noBoost),gas,longitudinal,dt);
  ChargeBySkill(dt,gas,turn,brake,dirt,f,lateral,speed);
  Tyres(dt,gas,turn,brake,dirt,V.Dot(Up(loc),f),f,r,ref longitudinal,ref lateral);

  TireEffects(dt,brake,gas,dirt,f,r);
  V previous=loc;MoveVehicle(f,dt);if(CheckWreck())return;RegionFence(previous);
  if(online){VisibleContacts(previous,f);if(CheckWreck())return;}
  index=Near(loc);actual=vel.magnitude;
  if(online){
   if(!racing&&actual>9&&!dirt)validCash+=actual*dt*.053f;
   SettleRide(Q.Euler(0,angle,0)*V.forward,dt);
   MotorSound(speed,gas,dt);ShowOnWheels(longitudinal,steer*24,dt);
   return;
  }
  if(racing)elapsed+=dt;
  if(actual>9&&!dirt){multi=Min(5,multi+dt*.016f);unbanked+=actual*dt*.053f*multi;}
  if(!finished)rank=1;
  float progress=racing?MyProgress():0;
  UpdateRivals(dt,f,r,progress);
  if(CivilTarget>0)TrafficStep(dt,f,r);
  if(CheckWreck())return;
  foreach(var w in salvage)MoveWreck(w,dt,f,r);
  SeparateTraffic(dt);
  ScoreField(progress);
  for(int i=commuters.Count-1;i>=0;i--)if(commuters[i].hp<=0){salvage.Add(commuters[i]);commuters.RemoveAt(i);}
  actual=vel.magnitude;if(CheckWreck())return;
  ServiceCars(previous);
  SettleRide(Q.Euler(0,angle,0)*V.forward,dt);
  CheckEvent(previous);MotorSound(speed,gas,dt);
  ShowOnWheels(longitudinal+(dirt&&gas>0?Max(0,12-speed*.49f)+slip*7:0),steer*24,dt);
 }
 void LateUpdate(){
  AtmosphereTick();RigTick();MarkerMotion();Effects();WorldMotion();
  PositionLens();
#if !RR_BOT
  Headlamps();
#endif
  Reflections();
#if !RR_BOT
  StudioLights();FlameLights();DrawGrounding();TagDepth();OtherShutters(Time.unscaledDeltaTime);
  if(cam.enabled)DrawWildland(cam);
#endif
 }
 void PositionLens(){
  var t=cam.transform;
  if(!driving){FrameGarage(t);return;}
  if(exitTimer>0){ExitCamera(Min(.075f,Time.deltaTime));return;}
  if(arrivalTime>0){ArrivalCamera();return;}
  if(cameraMode!=0)chaseReady=false;
  Q q=rideRotation;
  if(cameraMode==2){
   t.position=TubeCamera(loc+drawResidual+V.up+Q.Euler(-lookPitch,lookYaw,0)*V.forward*zoom);t.LookAt(loc+drawResidual+V.up*(.78f+car.rig.dynamics.rise*.82f));cam.fieldOfView=47;
  }else if(cameraMode==1){
   Q cabin=car.rig.frame.rotation*Q.Inverse(car.correction);
   t.position=car.rig.frame.position+cabin*car.rig.fit.eye;
   t.rotation=cabin*Q.Euler(5.7f,0,0);cam.fieldOfView=76;
  }else{
   // Online menus leave the car rolling. The chase height and aim must
   // continue to follow it on slopes, even when controls are captured.
   ChaseCamera(ChaseStep(Time.deltaTime,Time.unscaledDeltaTime));
  }
 }
}
