#if RR_VERIFY
using UnityEngine;
using System.Collections;
using System.IO;
public partial class Rivals{
 bool holding;
 // A fixed-step replay with a tracking camera, isolated from preferences,
 // for checking the movement of the car against the road markings.
 IEnumerator FilmTraffic(string dir){
  string folder=Path.Combine(dir,"Flow086");Directory.CreateDirectory(folder);
  var rt=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
  var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
  int count=0;float fov=cam.fieldOfView;
  for(int take=0;take<2;take++){
   EmptyStreet();
   var focus=take==0?XZ(799,-1241):XZ(492,0);
   Vehicle other;
   if(take==0){
    PutCar(Ground(XZ(798.71f,-1238.69f)),Quaternion.Euler(0,261.8f,0)*Vector3.forward);
    HighwayDriver(823,false,19,-1);
    other=HighwayDriver(695,true,24,1);
   }else{
    TestDriver(462,true,14);
    other=TestDriver(494,false,0,-1);
    for(int k=0;k<230;k++)TrafficFixtureStep(1f/60);
   }
   for(int j=0;j<(take==0?375:285);j++){
    yield return null;
    if(take==1&&j==45)other.pace=14;
    TrafficFixtureStep(1f/60);TrafficFixtureStep(1f/60);
    Vector3 center=Ground(focus);
    cam.transform.position=center+(take==0?new Vector3(3,24,-15):new Vector3(-4,17,10));
    cam.transform.LookAt(center);cam.fieldOfView=54;
    var prev=RenderTexture.active;
    cam.targetTexture=rt;DrawWildland(cam);cam.Render();cam.targetTexture=null;
    RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();RenderTexture.active=prev;
    File.WriteAllBytes(Path.Combine(folder,(count++).ToString("D4")+".jpg"),tex.EncodeToJPG(93));
   }
  }
  cam.fieldOfView=fov;RenderTexture.ReleaseTemporary(rt);Destroy(tex);Debug.Log("MOTION_CAPTURE frames="+count);
 }
 IEnumerator Probe(){
  Application.logMessageReceived+=(msg,trace,type)=>{if(type==LogType.Exception)Application.Quit(3);};
  if(ReviewOption("-rrvisual")){yield return Review();yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rrbench")>=0){yield return MeasureClient();yield break;}
  string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Tests"));
  Directory.CreateDirectory(dir);
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rrnetonly")>=0){
   holding=true;naming=true;typedName="RoadTest";AcceptName();yield return OnlineProbe();
   if(history.entries.Count>0){netPage=1;yield return Shot("recent");}
   Application.Quit();yield break;
  }
  IEnumerator Shot(string name,int width=1280,Vehicle burningVehicle=null){
   if(burningVehicle==null)yield return new WaitForSecondsRealtime(.32f);
   else for(float age=0;age<.32f;age+=Time.unscaledDeltaTime){
    MoveWreck(burningVehicle,Mathf.Min(.05f,Time.deltaTime),Vector3.right,Vector3.back);yield return null;
   }
   frame=RenderTexture.GetTemporary(width,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,Mathf.Max(1,QualitySettings.antiAliasing));cam.targetTexture=frame;DrawWildland(cam);cam.Render();cam.targetTexture=null; yield return null;
   yield return new WaitForEndOfFrame();
   var prev=RenderTexture.active;RenderTexture.active=frame;var tex=new Texture2D(width,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,720),0,0);tex.Apply();RenderTexture.active=prev;cam.targetTexture=null;RenderTexture.ReleaseTemporary(frame);frame=null;
   File.WriteAllBytes(Path.Combine(dir,name+".png"),tex.EncodeToPNG());Destroy(tex);
  }
  Ensure(uiHover&&uiTap&&uiHover.length<.06f&&uiTap.length<.09f,"menu sounds");
  const string fullTag="Швидкість_Драйвер_88";
  holding=true;naming=true;typedName="Я2";AcceptName();Ensure(naming,"reject two");
  typedName="Їж3";AcceptName();Ensure(!naming&&car.nick=="Їж3","accept three");
  Ensure(CleanTag("Воїн !@#29")=="Воїн29"&&CleanTag("abcdefghijklmnopqrstuvwxyz").Length==20,"tag policy");
  naming=true;typedName=fullTag;yield return Shot("name");AcceptName();
  Ensure(!naming&&driverName.Length==20&&car.tag.Two&&car.tag.first+car.tag.second==fullTag&&car.plates.childCount==6,"two lines");
  var latin=LayoutName("WideTarmac_Driver_88",17,132);
  Ensure(latin.Two&&latin.first+latin.second=="WideTarmac_Driver_88","Latin wrap");
  previewAngle=187;viewDistance=5.99f;yield return Shot("longPlate");
  CheckPlateMount();Dent(car,ref panel,ref undamaged,Vector3.forward,Vector3.forward,-CarSpec.axle,.71f,.35f);yield return Shot("rearPlateDented");Repair();
  typedName="Турбо_8";AcceptName();Ensure(car.nick=="Турбо_8"&&car.plates.childCount==4,"one plate per end");
  yield return Shot("plate");previewAngle=4;yield return Shot("frontPlate");
  Debug.Log("TAG_PASS 3-20 Cyrillic Latin single double front rear");
  previewAngle=39;viewDistance=8.55f;holding=false;
  if(tune.isPlaying||motor.isPlaying)throw new System.Exception("Expected silent test"); Debug.Log("SILENT_TEST_OK"); yield return Shot("garage"); void Press(float x,float y){var p=new Vector2(x,y);SamplePointer(p,true,true,false);SamplePointer(p,false,false,true);pointer=Vector2.zero;} Press(492,620);if(selected!=1)throw new System.Exception("Selection");yield return Shot("coupe");
  Press(692,792);Ensure(workshop,"workshop");bank=3000;
  Press(468,293);Ensure(Level(0)==1&&bank==2570,"upgrade");yield return Shot("tuning");
  Press(458,203);Press(131,316);Press(469,299);Ensure(Variant(selected,0)==2&&bank==2570,"free paint");
  Press(127,805);Ensure(!workshop,"exit shop");bank=0;
  Press(492,620);Press(145,702);Ensure(!driving&&!Owned(2),"no free purchase");
  bank=5000;Press(145,702);Ensure(confirm==2&&!Owned(2),"confirm purchase");Press(145,702);
  Ensure(Owned(2)&&bank==1200,"purchased");bank=0;owned=3;
  for(int i=2;i<Fleet.Length;i++){SelectCar(i);Ensure(car.wheels.Count==4,"wheels");yield return Shot("car"+i);}
  previewAngle=143;SelectCar(11);yield return Shot("wing");previewAngle=39;SelectCar(1);
  Ensure(Prize(0,1,true)>Prize(0,2,true)&&Prize(0,2,true)>Prize(0,3,true)&&Prize(0,3,true)>0&&Prize(0,1,false)==0,"prizes");
  Debug.Log("CHECK_FLEET 12 PURCHASE PASS");
  Press(145,792);if(!settings)throw new System.Exception("Settings");yield return Shot("settings");Press(862,478);Ensure(population&&civilLimit==50&&freeLimit==20,"population defaults");
  yield return Shot("density");
  Press(498,352);Press(1102,515);Ensure(civilLimit==0&&freeLimit==100,"setting ends");
  Press(1040,762);Ensure(civilLimit==50&&freeLimit==20,"restore counts");Press(531,765);
  Press(953,562);Ensure(netPage==4,"network profile");netPage=0;Press(953,755);Ensure(video,"graphics");
  Ensure(cameraFollow==50,"default follow");
  Press(507,668);Ensure(cameraFollow==0,"side view");
  Press(1093,668);Ensure(cameraFollow==100,"rear lock");
  Press(800,668);Ensure(cameraFollow==50,"follow midpoint");
  Press(1120,256);Ensure(quality==2,"high");yield return Shot("graphics");
  english=true;Press(810,256);Ensure(quality==0,"low");yield return Shot("graphicsEnglish",960);english=false;
  Press(951,256);Ensure(quality==1,"medium");yield return Shot("graphicsMedium");Press(512,752);Press(512,752);Debug.Log("BUTTON_TEST_PASS");
  settings=true;Press(810,292);Ensure(audioPanel,"mixer");
  Press(881,343);Ensure(levels[2]>40&&levels[2]<60,"sfx slider");yield return Shot("mixer");
  Press(534,753);Press(1115,293);Ensure(bindings,"controls");
  Rebind(0,KeyCode.I);Ensure(Rebound(KeyCode.W)==KeyCode.I,"rebind gas");Rebind(0,KeyCode.W);
  yield return Shot("controls");Press(521,753);Press(521,753);
  Ensure(!settings&&!bindings,"back");
  for(int k=0;k<9;k++)Ensure(tracks[k]&&tracks[k].length>20,"music "+k);
  for(int k=0;k<12;k++)Ensure(engines[k]&&engines[k].length>.4f,"recording "+k);
  Ensure(ignition.clip&&jet.clip&&tune!=incoming,"motor and dual sources");ToggleMusic();ToggleMusic();Ensure(!tune.isPlaying&&!incoming.isPlaying,"muted QA");
  Debug.Log("CHECK_MIX 9 TRACKS 12 ENGINES");
  Press(132,702);Ensure(pickingGarage&&!driving,"choose departure");yield return Shot("departure");
  Press(1400,54);Ensure(!pickingGarage&&!driving,"cancel departure");
  Press(132,702);Press(1150,GarageRow(2).center.y);Ensure(driving&&home==2&&Flat(loc-exits[2]).magnitude<2,"choose garage row");
  ToGarage();Press(132,702);var pin=GaragePin(0);Press(pin.x,pin.y);Ensure(home==0,"choose garage pin");
  if(!driving)throw new System.Exception("Drive button");showFps=true;yield return Shot("road");showFps=false;Bookmark();Ensure(journal!=null,"journal");markerUntil=0;
  ExitGarage();holding=true;AnimateExit(1.45f);float roll=car.wheelAngle;yield return Shot("exit");
  AnimateExit(1.16f);Ensure(Mathf.Abs(roll-car.wheelAngle)>.001f,"rolling wheels");yield return Shot("exitTurn");
  AnimateExit(exitTimer-.25f);Ensure(Mathf.Abs(ExitHudAlpha-.5f)<.001f,"half opacity");
  yield return Shot("exitFade");AnimateExit(exitTimer-.01f);yield return Shot("exitReady");
  AnimateExit(1f);Ensure(exitTimer==0&&Clearance(loc)<0,"exit apron");yield return Shot("exitControl");holding=false;
  ResetAt(0);CenterAtlas();mapOpen=true;wide=true;yield return Shot("region");wide=false;yield return Shot("map");english=true;yield return Shot("map4x3",960);english=false;
  Press(1270,134);Ensure(mapTab==1,"Garage tab");Press(1070,315);Ensure(!mapOpen&&marked==meets.Length+1,"Garage list");
  mapOpen=true;wide=true;var marker=BadgeAt(4);Press(marker.x,marker.y);Ensure(!mapOpen&&marked==4,"Locked marker");
  mapOpen=true;Press(1100,56);Ensure(mapOpen&&marked<0,"Clear marker");Press(1400,58);Ensure(!mapOpen,"Close map");
  holding=true;CheckNavigation();ChooseSite(meets.Length+1);yield return Shot("gps");mapOpen=true;wide=false;yield return Shot("route");mapOpen=false;marked=-1;holding=false;
  holding=true;EmptyStreet();var pump=stations[0];
  PutCar(Ground(pump.point-pump.forward*20-pump.right*2.8f,.04f),pump.forward);chaseReady=false;tipTime=0;FindSites();
  var near=StopDriver(pump,false,11);near.hp=.36f;
  var distant=StopDriver(pump,false,-19);
  yield return Shot("station");
  // Render the same scene twice with only the foreground tag toggled.
  // This tests the final pixels of both the name and the health indicator.
  distant.body.gameObject.SetActive(false);
  int TagPixels(){
   var rt=RenderTexture.GetTemporary(1280,720,24);
   var img=new Texture2D(1280,720,TextureFormat.RGB24,false);
   var prev=RenderTexture.active;
   Color32[] Capture(){
    frame=rt;cam.targetTexture=rt;DrawWildland(cam);cam.Render();cam.targetTexture=null;
    RenderTexture.active=rt;img.ReadPixels(new Rect(0,0,1280,720),0,0);img.Apply();
    RenderTexture.active=prev;frame=null;return img.GetPixels32();
   }
   var on=Capture();float hp=near.hp;near.hp=0;var off=Capture();near.hp=hp;
   int count=0;
   for(int y=150;y<590;y++)for(int x=390;x<890;x++){
    int k=y*1280+x;
    if(Mathf.Abs(on[k].r-off[k].r)+Mathf.Abs(on[k].g-off[k].g)+Mathf.Abs(on[k].b-off[k].b)>50)count++;
   }
   RenderTexture.ReleaseTemporary(rt);Destroy(img);return count;
  }
  int clearPixels=TagPixels();
  var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
  wall.transform.SetPositionAndRotation(near.position-pump.forward*4.3f+Vector3.up*1.4f,Quaternion.LookRotation(pump.forward));
  wall.transform.localScale=new Vector3(4,3.6f,.38f);wall.GetComponent<Renderer>().sharedMaterial=Mat("637682/Concrete");
  yield return Shot("namesBlocked");int hiddenPixels=TagPixels();
  wall.SetActive(false);Destroy(wall);yield return Shot("namesClear");int restoredPixels=TagPixels();
  Debug.Log($"TAG_DEPTH clear={clearPixels} behindWall={hiddenPixels} restored={restoredPixels} roof={near.roofHeight}");
  Ensure(clearPixels>40&&hiddenPixels==0&&restoredPixels>40,"occluded nickname");
  EmptyStreet();PutCar(Ground(pump.point-pump.forward*450),pump.forward);
  mapOpen=true;wide=false;Press(845,47);Ensure(wide&&mapAll,"full map choice");Press(588,47);
  Ensure(!wide&&!mapAll&&WorldMap(loc)==new Vector2(503,477),"center on player");
  var dot=BadgeAt(FuelStart);Press(dot.x,dot.y);Ensure(!mapOpen&&marked==FuelStart&&HasGuide,"fuel station GPS");
  mapOpen=true;wide=false;yield return Shot("fuelRoute");mapOpen=false;marked=-1;ResetAt(0);holding=false;
  paused=true;yield return Shot("pause");Press(650,406);Ensure(!paused,"Resume");
  CheckDuel();Drive();
  Begin(0);holding=true;Grid(true);Ensure(countdown==0&&startingGrid.activeSelf,"grid");
  for(int j=0;j<85;j++)PullUp(.02f);
  Ensure(arrivalTime>0,"arrival");yield return Shot("arrival");
  for(int j=0;j<200&&arrivalTime>0;j++)PullUp(.02f);
  Ensure(countdown==3&&arrivalTime==0,"countdown after arrival");
  foreach(var racer in rivals)Ensure(Vector3.Distance(racer.body.position,EventPoint(racer.travel,racer.lane,out _))<.02f,"grid alignment");
  countdown=2.78f;yield return Shot("countdown");
  countdown=0;goFlash=.71f;yield return Shot("start");goFlash=0;
  var scorched=rivals[0];scorched.hp=.12f;
  HitBot(scorched,Vector3.forward,Vector3.forward,12);Ensure(scorched.burn==20,"ignition");
  for(int n=0;n<22;n++){Burn(scorched,.023f);yield return null;}
  yield return Shot("burning");
  Burn(scorched,19);Ensure(!scorched.charred,"early burn out");
  Burn(scorched,1);Ensure(scorched.charred&&scorched.burn==0,"burn out");
  flame.Clear();ash.Clear();yield return Shot("charred");
  Debug.Log("CHECK_ARRIVAL FIRE PASS");
  ToGarage();Drive();Begin(0);checkpoint=Current.gates;countdown=0;NextGate();ResetAt(-4);holding=true;yield return Shot("checker");
  checkpoint=1;NextGate();ResetAt(43);yield return Shot("pole");Ensure(gateAmount>.95f,"near marker");ResetAt(2);MarkerMotion();Ensure(gateAmount==0,"far marker");
  Press(295,172);Ensure(!racing&&rivals.Count==4,"cancel button");holding=false;
  Race();countdown=0;yield return new WaitForSecondsRealtime(1.3f);yield return Shot("race");
  if(actual<5||rivals.Count!=4)throw new System.Exception("acceleration failed");
  Debug.Log("DRIVE acceleration "+actual+" length "+length);
  for(int i=1;i<=25;i++){ResetAt(i*48);Sim(.02f,0,0,false,false);}

  if(!finished||unbanked<100)throw new System.Exception("checkpoint test");
  yield return Shot("finish");
  Deposit();if(bank<100||unbanked!=0)throw new System.Exception("deposit");
  english=true;bots=false;SelectCar(0);Drive();Race();countdown=0;
  if(rivals.Count!=0)throw new System.Exception("bot setting");
  racing=false;PutCar(Ground(XZ(520,125),.04f),Vector3.forward);yield return Shot("town");PutCar(Ground(XZ(-351,2)),Vector3.right);yield return Shot("center");PutCar(routes[9].path[125],routes[9].path[126]-routes[9].path[125]);yield return Shot("hill");
  english=false;
  PutCar(routes[7].path[258],routes[7].path[259]-routes[7].path[258]);yield return Shot("birch");
  PutCar(Ground(XZ(380,98)),Vector3.right);yield return Shot("street");
  settings=true;Press(1140,386);Ensure(weather==3,"rain choice");settings=false;ResetAt(1);yield return Shot("rain");
  weather=0;LightSetup();holding=true;PutCar(Ground(XZ(Shore(8)+18,8)),new Vector3(-.55f,0,1));FindSites();yield return Shot("resort");
  PutCar(Ground(XZ(Shore(1)+2,1)),Vector3.left);cameraMode=2;lookYaw=92;lookPitch=41;zoom=7;FindSites();yield return Shot("surf");
  cameraMode=0;weather=1;LightSetup();PutCar(Ground(XZ(Shore(52)+10,52)),new Vector3(-1,0,.1f));FindSites();yield return Shot("coast");holding=false;
  var lounge=barriers.FindIndex(b=>b.kind=="loungers");
  Ensure(lounge>=0&&loose.ContainsKey(lounge),"beach furniture");vel=Vector3.forward*18;
  Ensure(Topple(lounge,Vector3.left),"beach collision");Fall(1);RestoreProps();
  Ensure(school.Length==24&&Shore(154)!=Shore(-93)&&Height(Shore(70)-10,70)<-1.12f,"shallow water");
  Debug.Log("BEACH PASS");
  weather=0;LightSetup();ResetAt(3);
  vel=Forward(3)*35;for(int i=0;i<32;i++)Sim(.02f,0,0,true,false);
  Ensure(streakCount>10&&brakeLevel>0&&!brakes.isPlaying,"brake marks");holding=true;yield return Shot("skid");holding=false;
  int driftStart=streakCount;ResetAt(7);vel=Forward(7)*22+Right(7)*8;Sim(.02f,0,0,false,false);Sim(.02f,0,0,false,false);
  Ensure(streakCount-driftStart==4,"four drift tracks");
  float previous=trailPower;vel=Forward(7)*23;Sim(.02f,0,0,false,false);Ensure(trailPower>0&&trailPower<previous,"fade");
  int priorMarks=streakCount;PutCar(Ground(XZ(-987,55)),Vector3.forward);vel=Vector3.forward*31;
  for(int i=0;i<24;i++)Sim(.02f,0,0,true,false);
  Ensure(streakCount>priorMarks&&lastDirt,"mud marks");holding=true;yield return Shot("mud");holding=false;
  Debug.Log("CHECK_WEATHER TRACKS PASS");
  ResetAt(5);impactDelay=0;Impact(32,Vector3.forward,Vector3.forward,-CarSpec.axle);
  impactDelay=0;Impact(29,Vector3.forward,Vector3.forward,-CarSpec.axle);tipTime=0;yield return Shot("dented");Repair();
  PutCar(Ground(exits[0]),doors[0]-exits[0]);yield return Shot("depot");CheckMap();CheckJunctions();CheckDamage();
  // The port deck spans the former shoreline test. Check both the deck
  // and open water a few metres farther down the same coastline.
  holding=true;var harbour=XZ(Shore(170)-10,170);
  Ensure(Jetty(harbour,out _)&&!Jetty(XZ(Shore(154)-10,154),out _),"port and open water");
  PutCar(Ground(XZ(Shore(154)-9.43f,154)),Vector3.left);vel=Vector3.left*37;Sim(.02f,0,0,false,false);
  Ensure(drowned&&wrecked,"sea");yield return Shot("drowned");WreckTimer(5);Drive();holding=false;
  long before=completed;float savings=bank;
  Begin(0);countdown=0;unbanked=735;
  for(int hit=0;hit<6&&!wrecked;hit++){impactDelay=0;Impact(37,-Vector3.forward,Vector3.forward,1.52f);CheckWreck();}
  Ensure(wrecked&&!racing&&unbanked==0&&lost==735&&bank==savings&&before==completed,"wreck loss");
  yield return Shot("wreck");WreckTimer(5);
  Ensure(!wrecked&&!driving&&bank==savings&&damage==0&&before==completed,"wreck recovery");
  Debug.Log("CHECK_WRECK PASS loss=735 bank="+bank);
  Drive();unbanked=210;damage=.96f;impactDelay=0;Impact(8,Vector3.back,Vector3.forward,1.5f);
  Ensure(CheckWreck()&&lost==210&&!racing,"free drive wreck");Press(790,644);
  Ensure(!wrecked&&!driving&&damage==0&&bank==savings,"manual wreck recovery");
  Debug.Log("CHECK_WRECK_BUTTON PASS");
  Drive();CheckUnlocks();holding=true;
  PutCar(Ground(XZ(2920,4560)),Vector3.forward);yield return Shot("north");
  PutCar(Ground(XZ(6060,-484)),Vector3.right);yield return Shot("industrial");
  PutCar(Ground(XZ(9820,4276)),Vector3.forward);yield return Shot("east");
  CheckNewSystems();CheckPopulation();CheckTyres();CheckRide();CheckBackOut();CheckCivilEffects();CheckImpactPairs();CheckSeparation();CheckFallen();CheckWorldMove();CheckFlow();CheckTurns();
  SceneTraffic(0);yield return Shot("queue");
  SceneTraffic(1);yield return Shot("passing");
  var namedRival=rivals[0];namedRival.nick="Швидкість_Драйвер_88";
  namedRival.plates.gameObject.SetActive(false);Destroy(namedRival.plates.gameObject);
  Plates(namedRival);yield return Shot("rivalTag");
  SceneTraffic(2);yield return Shot("evade");
  SceneTraffic(3);yield return Shot("turning");
  SceneTraffic(4);yield return Shot("fallenSign");
  for(int q=0;q<3;q++){
   quality=range=q;ApplyGraphics();
   Ensure(sun.shadowCustomResolution==(1024<<q)&&QualitySettings.shadowCascades==(q==0?2:4)&&sun.shadows==LightShadows.Soft,"shadow preset");
   yield return Shot("trafficDay"+q);
   weather=1;LightSetup();yield return Shot("trafficDusk"+q);weather=0;
   Debug.Log($"SHADOW_PASS preset={q} resolution={sun.shadowCustomResolution} distance={QualitySettings.shadowDistance} cascades={QualitySettings.shadowCascades}");
  }
  quality=range=2;ApplyGraphics();
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rrmotion")>=0)yield return FilmTraffic(dir);
  quality=range=1;ApplyGraphics();EmptyStreet();ResetAt(80);
  var wreckCar=StageCivilWreck();FindSites();
  for(int k=0;k<32;k++){MoveWreck(wreckCar,.02f,Vector3.right,Vector3.back);yield return null;}
  yield return Shot("trafficFire",1280,wreckCar);Burn(wreckCar,21);flame.Clear();ash.Clear();yield return Shot("trafficAsh");
  ToGarage();Drive();
  int previewModel=selected;SelectCar(11);
  PutCar(XZ(1376.5f,-387.9f),Quaternion.Euler(0,253.1f,0)*Vector3.forward);FindSites();
  yield return Shot("eastJunction");
  typedName=fullTag;AcceptName();yield return Shot("longTag");
  typedName="Турбо_8";AcceptName();
  PutCar(XZ(1387,-98),Vector3.left);FindSites();yield return Shot("eastGrid");
  PutCar(XZ(960,-475),Vector3.forward);FindSites();yield return Shot("southJunction");
  SelectCar(previewModel);ResetAt(80);traffic=true;
  actual=29;spin=52;chaseReady=false;yield return Shot("corner");
  Ensure(Mathf.Abs(cam.transform.right.y)<.0002f&&Mathf.Abs(orbitOffset)>13,"level corner camera");
  cameraFollow=0;chaseReady=false;yield return Shot("cameraWide");
  Ensure(Mathf.Abs(orbitOffset)>30,"side camera yaw");
  cameraFollow=100;yield return Shot("cameraTight");
  Ensure(orbitOffset==0,"chase lock");
  Debug.Log("FOLLOW_PASS slider 0/50/100");
  cameraFollow=50;ResetAt(80);
  for(int i=0;i<8;i++)SpawnTraffic();
  if(commuters.Count>=3){
   VExam();
  }
  Ensure(commuters.Count>=3,"civil models");yield return Shot("traffic");
  angle=114;resetHold=2;resetVisible=1;yield return Shot("compass");resetHold=resetVisible=0;
  traffic=false;ClearTraffic();holding=false;active=0;TestLap();TestDrives();
  holding=true;bots=false;Drive();CheckRaceDebris();
  completed=63;Begin(1);elapsed=21.52f;countdown=0;
  float site=CostaLamp(out _);
  while(checkpoint<Current.gates&&Current.distance[Current.Gate(checkpoint)]<site-16)checkpoint++;
  NextGate();
  foreach(bool shut in new[]{false,true}){
   var racer=RaceJam(site,shut);
   // Opponent updates race position incrementally. Reset it each step
   // as Sim does when driving, even though the camera is stationary.
   for(int j=0;j<300&&racer.travel<site-1;j++){rank=1;TrafficFixtureStep();Fall(.02f);}
   Ensure(rank==2&&racer.travel>=site-1,"race photo position");
   var observer=EventPoint(site-16,0,out var view,true);
   PutCar(observer,view*Vector3.forward);
   yield return Shot(shut?"raceVerge":"raceGap");
  }
  ToGarage();netPage=1;yield return Shot("join");netPage=2;yield return Shot("address");netPage=0;
  yield return OnlineProbe();
  if(history.entries.Count>0){netPage=1;yield return Shot("recent");netPage=0;}
  Debug.Log("RR_TEST_PASS");Application.Quit();
 }
}







#endif
