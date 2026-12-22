#if RR_VERIFY
using System.Collections;
using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Rivals{
 IEnumerator ReviewRain(){
  BeginFrameSet("Waterfilm",1600,900,4);
  owned=(1<<Fleet.Length)-1;
  SelectCar(3);Drive();EmptyStreet();
  yield return SetScene(XZ(369,95.37f),V.right,0,6);
  Vehicle Place(int id,V p,V f,bool stop){
   var b=Make(id,id%5);
   rivals.Add(b);b.rig.brakeSignal=stop;b.rig.remotePedals=true;
   p.y=SurfaceHeight(p)+.024f;
   b.Show(p,Incline(p,f),16,0,.128f);return b;
  }
  var lead=Place(5,XZ(381.5f,95.6f),V.right,true);
  Place(9,XZ(386,100.59f),V.left,false);
  Place(11,XZ(401,100.59f),V.left,false);
  Place(2,XZ(396,95.6f),V.right,true);
  var saved=weather;
  void Press(float x,float y){
   pressStart=pointer=new Vector2(x,y);
   clicking=true;DrawUI();clicking=false;pointer=Vector2.zero;
  }
  Ensure(RRWeather.Mode(0,1)==2&&RRWeather.Mode(0,2)==3&&RRWeather.Mode(1,0)==1&&
   RRWeather.Mode(2,0)==4&&RRWeather.Mode(3,0)==5,"original weather codes");
  settings=true;
  for(int t=0;t<4;t++)for(int sky=0;sky<3;sky++){
   Press(661+76*t,385);Press(987+82*sky,385);
   Ensure(weather==RRWeather.Mode(t,sky),"conditions menu "+t+","+sky);
   Ensure(grading.rainOnRoad==(sky==2),"rain follows UI");
  }
  ReviewCapture("settings",false,true);english=true;ReviewCapture("options",false,true);english=false;
  settings=false;
  int total=0,maxPixels=0;
  foreach(int t in new[]{0,1,2,3})foreach(int sky in new[]{0,1,2}){
   lightClock=SunPeriod*.55f;
   weather=RRWeather.Mode(t,sky);LightSetup();
   for(int i=0;i<9;i++)yield return null;
   Ensure(Shader.GetGlobalFloat("_Rain")== (sky==2?1:0),"rain state");
   Ensure(t<2?nightLight<.1f:nightLight>.9f,"sun state");
   ReviewCapture("convoy"+weather);
   FrameAt(Ground(XZ(373.6f,97.75f),.81f),Ground(XZ(387,97.91f),1.49f),44);
   if(sky==2){
    grading.rainOnRoad=false;ReviewCapture("dryLens"+weather);
    grading.rainOnRoad=true;grading.sampleFilm=true;
   }
   ReviewCapture("passing"+weather);
   if(sky==2){
    Ensure(!grading.sampleFilm,"GPU film readback");
    Debug.Log("FILM_READ "+weather+" reflected="+grading.reflectionPixels);
    total+=grading.reflectionPixels;maxPixels=Max(maxPixels,grading.reflectionPixels);
   }
   FrameAt(Ground(XZ(373.52f,94.98f),1.43f),lead.position+V.up*.83f,38);
   ReviewCapture("street"+weather);
  }
  Debug.Log("MIRROR_TOTAL "+total);
  Ensure(maxPixels>620&&total>2060,"wet reflections empty");
  weather=9;LightSetup();
  for(int q=2;q>=0;q--){
   quality=range=q;ApplyGraphics();yield return null;yield return null;
   ReviewCapture("preset"+q);
  }
  quality=range=2;ApplyGraphics();EmptyStreet();
  foreach(int mode in new[]{9,7,8,11}){
   yield return SetScene(XZ(426,-2.61f),V.right,mode,12);
   Place(1,XZ(444,3.7f),V.left,false);Place(10,XZ(452,-2.61f),V.right,true);
   yield return null;
   ReviewCapture("avenue"+mode);
   cameraMode=1;yield return null;
   ReviewCapture("driver"+mode);
   cameraMode=0;
   EmptyStreet();
  }
  weather=saved;LightSetup();
  Debug.Log("FILM_PASS 12 skies, legacy modes, settings, cockpit, presets and receiver mask");
 }
}
#endif
