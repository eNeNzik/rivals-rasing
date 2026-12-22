#if RR_VERIFY
using System;
using System.IO;
using System.Collections;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 string reviewDir;
 RenderTexture screenTest;
 Texture2D reviewImage;
 int reviewCount;
 bool ReviewOption(string token)=>Array.IndexOf(Environment.GetCommandLineArgs(),token)>=0;
 void BeginFrameSet(string folder,int width,int height,int msaa=1){
  EndFrameSet();
  reviewDir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Tests",folder));
  Directory.CreateDirectory(reviewDir);
  screenTest=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,msaa);
  reviewImage=new Texture2D(width,height,TextureFormat.RGB24,false);
 }
 void EndFrameSet(){
  if(!screenTest)return;
  RenderTexture.ReleaseTemporary(screenTest);screenTest=null;Destroy(reviewImage);reviewImage=null;
 }
 bool sampleBare;
 void ReviewCapture(string name,bool videoFrame=false,bool withHud=false){
  var old=RenderTexture.active;
  var target=cam.targetTexture;
  var cache=frame;
  try{
   frame=withHud?screenTest:null;
   cam.targetTexture=screenTest;Headlamps();FlameLights();DrawGrounding();if(!sampleBare)DrawWildland(cam);cam.Render();
   RenderTexture.active=screenTest;
   int w=screenTest.width,h=screenTest.height;
   reviewImage.ReadPixels(new Rect(0,0,w,h),0,0);
   reviewImage.Apply(false);
   if(!videoFrame){
    // Detect shader substitution and blank or invalid cameras before accepting a capture.
    var pixels=reviewImage.GetPixelData<Color32>(0);
    int pink=0,dark=0,samples=0;double light=0;
    for(int i=0;i<pixels.Length;i+=203){
     var rgb=pixels[i];samples++;
     if(rgb.r>218&&rgb.g<29&&rgb.b>234)pink++;
     if(rgb.r+rgb.g+rgb.b<9)dark++;
     light+=(rgb.r*.24+rgb.g*.69+rgb.b*.07)/255;
    }
    Ensure(pink*80<samples&&dark*10<samples*9,"bad colour at "+name);
    Debug.Log($"RR_VIS {name} weather={weather} q={quality} position={loc} luminance={light/samples:F3} pink={pink}");
   }
   File.WriteAllBytes(Path.Combine(reviewDir,name+(videoFrame?".jpg":".png")),
    videoFrame?reviewImage.EncodeToJPG(94):reviewImage.EncodeToPNG());
   reviewCount++;
  }finally{frame=cache;cam.targetTexture=target;RenderTexture.active=old;}
 }
 void FrameAt(V pt,V look,float fov=42){
  cam.transform.SetPositionAndRotation(pt,Q.LookRotation(look-pt,V.up));cam.fieldOfView=fov;
 }
 IEnumerator SetScene(V pt,V heading,int skyMode,int wait=6){
  Ensure(driving&&world.gameObject.activeInHierarchy,"World must be active before moving the review camera");
  PutCar(Ground(pt,.035f),heading);weather=skyMode;LightSetup();
  FindSites();chaseReady=false;skyId=-1;
  for(int j=0;j<wait;j++)yield return null;
 }
 IEnumerator ReviewLandscape(){
  BeginFrameSet("Optics",1600,900,4);
  for(int q=0;q<=2;q++){
   quality=range=q;ApplyGraphics();SelectCar(0);previewAngle=39;viewDistance=8.55f;
   yield return null;yield return null;
   ReviewCapture("studio"+q,false,true);
   Drive();EmptyStreet();
   yield return SetScene(road[1],Forward(1),0);
   ReviewCapture("day"+q);
   yield return SetScene(road[1],Forward(1),3);
   ReviewCapture("rain"+q);
   if(q<2){ToGarage();continue;}
   foreach(int mode in new[]{0,1,2,3,4}){
    yield return SetScene(XZ(380,98),V.right,mode,12);
    ReviewCapture("city"+mode);
    FrameAt(loc+new V(8.1f,1.16f,-4.71f),loc+new V(-.85f,.93f,0),32);
    ReviewCapture("coat"+mode);
   }
   yield return SetScene(XZ(Shore(52)+10,52),new V(-1,0,.1f),1);
   ReviewCapture("sea");
   yield return SetScene(routes[7].path[258],routes[7].path[259]-routes[7].path[258],0);
   ReviewCapture("birch");
   yield return SetScene(routes[9].path[125],routes[9].path[126]-routes[9].path[125],0);
   ReviewCapture("ridge");
   float minLight=100,maxLight=-1;
   weather=CycleWeather;LightSetup();
   for(int j=0;j<24;j++){
    lightClock=j*SunPeriod/24;SkyFrame();
    float value=sun.intensity;
    Ensure(float.IsFinite(value)&&value>=0&&value<=1.3f,"sun cycle");
    minLight=Min(minLight,value);maxLight=Max(maxLight,value);
   }
   Ensure(minLight<.31f&&maxLight>1.1f,"noon and midnight");
  }
 }
 IEnumerator Review(){
  holding=true;cam.enabled=false;Application.targetFrameRate=-1;
  naming=true;typedName="Vetra";AcceptName();
  bots=traffic=false;freeLimit=civilLimit=0;quality=range=2;
  ApplyGraphics();UnityEngine.Random.InitState(6429);
  Ensure(!motor.isPlaying&&!tune.isPlaying&&AudioListener.volume==0,"muted review");
  if(ReviewOption("-rrtowns"))yield return CheckTowns();
  else if(ReviewOption("-rrferro"))yield return CheckFerrovia();
  else if(ReviewOption("-rrprediction"))yield return CheckPrediction();
  else if(ReviewOption("-rrwet"))yield return ReviewRain();
  else if(ReviewOption("-rrnight"))yield return ReviewLamps();
  else if(ReviewOption("-rrpitshop"))yield return ReviewShop();
  else if(ReviewOption("-rrformation"))yield return ReviewFormations();
  else if(ReviewOption("-rrcircuit"))yield return RaceFilm();
  else if(ReviewOption("-rrsplits"))yield return ReviewRace();
  else if(ReviewOption("-rrdepots"))yield return ReviewDepots();
  else if(ReviewOption("-rratlas"))yield return ReviewAtlas();
  else if(ReviewOption("-rrscenic"))yield return ReviewByways();
  else if(ReviewOption("-rrsea"))yield return ReviewShore();
  else if(ReviewOption("-rrpit"))yield return ReviewQuarry();
  else if(ReviewOption("-rrflight"))yield return ReviewFlight();
  else if(ReviewOption("-rrfarming"))yield return ReviewFields();
  else if(ReviewOption("-rrcountry"))yield return ReviewHamlets();
  else if(ReviewOption("-rrcity"))yield return ReviewStreets();
  else if(ReviewOption("-rrwoods"))yield return ReviewForest();
  else if(ReviewOption("-rrtunnel"))yield return ReviewGalleries();
  else if(ReviewOption("-rrramp"))yield return ReviewFlyovers();
  else if(ReviewOption("-rrvalley"))yield return ReviewValleys();
  else if(ReviewOption("-rrcrash"))yield return ReviewCrash();
  else if(ReviewOption("-rrmotion"))yield return ReviewMotion();
  else if(ReviewOption("-rrfilm"))yield return RoadFilm();
  else if(ReviewOption("-rrturn"))yield return Turntable();
  else if(ReviewOption("-rrsolids"))yield return ReviewContacts();
  else if(ReviewOption("-rrevo"))yield return ReviewEvo();
  else if(ReviewOption("-rrcars"))yield return ReviewCars();
  else yield return ReviewLandscape();
  EndFrameSet();
  Ensure(logErrors==0&&reviewCount>0,"review logs and capture count");
  Debug.Log("RR_VIS_PASS frames="+reviewCount);Application.Quit();
 }
}
#endif
