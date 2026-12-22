using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 const int NightWeather=4, CycleWeather=5;
 const float SunPeriod=1800;
 float lightClock,nightLight,amberLight;
 Texture2D weatherField;
#if !RR_BOT
 FilmPass grading;
#endif
 // One repeating random lattice, filtered by the GPU. All octaves of clouds,
 // wind, material variation and drifting sun shadows share its coordinates.
 void PrepareWeather(){
  if(weatherField)return;
  var random=new System.Random(71639);
  var bytes=new Color32[256*256];
  for(int i=0;i<bytes.Length;i++)
   bytes[i]=new Color32((byte)random.Next(256),(byte)random.Next(256),(byte)random.Next(256),(byte)random.Next(256));
  weatherField=new Texture2D(256,256,TextureFormat.RGBA32,true,true){
   name="Valdoria weather field",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
  weatherField.SetPixels32(bytes);weatherField.Apply(true,true);
  Shader.SetGlobalTexture("_RRNoise",weatherField);
 }
 static Color BlendSun(Color cold,Color warm,Color night,float low,float dark)=>
  Color.Lerp(Color.Lerp(cold,warm,low),night,dark);
 void LightSetup(){
#if !RR_BOT
  PrepareWeather();
  if(!grading)grading=cam.gameObject.AddComponent<FilmPass>();
  grading.BeforeGrade=WheelsInView;grading.DrawHUD=PaintOverlay;grading.SetQuality(quality);
  Shader.SetGlobalFloat("_RRQuality",quality);
  RenderSettings.fog=driving;
  RenderSettings.fogMode=FogMode.ExponentialSquared;
  Shader.SetGlobalFloat("_Studio",driving?0:1);
  sun.shadowStrength=driving&&RRWeather.Wet(weather)?.68f:.93f;
  SkyFrame();
#endif
 }
 void SkyFrame(){
  float rain=driving&&RRWeather.Wet(weather)?1:0,fog=driving&&RRWeather.Sky(weather)==1?1:0;
#if !RR_BOT
  if(grading)grading.rainOnRoad=rain>.5f;
#endif
  float dark=0,sunset=0,altitude=40,azimuth=226;
  if(!driving){altitude=53;azimuth=-49;}
  else if(RRWeather.Hour(weather)==1){sunset=1;altitude=8;azimuth=46;}
  else if(RRWeather.Hour(weather)==2){dark=1;altitude=32;azimuth=174;}
  else if(RRWeather.Hour(weather)==3){
   // All players following a server share the same solar time.
   double mark=online&&playback.ready?playback.cursor:lightClock;
   float orbit=Repeat((float)(mark%SunPeriod)*360/SunPeriod+7,360);
   float sine=Cos(orbit*Deg2Rad);
   dark=1-SmoothStep(0,1,(sine+.22f)/.33f);
   sunset=1-SmoothStep(0,1,(Abs(sine)-.10f)/.53f);
   azimuth=Repeat(226-orbit,360);
   altitude=Max(3,Abs(sine)*51);
   if(sine<0)azimuth+=180;
  }
  nightLight=dark;amberLight=sunset*(1-dark);
  float cloud=Max(rain,fog*.78f);
  float mist=!driving?0:Lerp(Lerp(1.10f/sight[range],.00153f,rain),.00425f,fog);
  var overcast=BlendSun(C(0x9FADB6),C(0xB59986),C(0x27334B),sunset,dark);
  var horizon=Color.Lerp(BlendSun(C(0xCBDBE5),C(0xF9AE74),C(0x2B3752),sunset,dark),overcast,cloud);
  var zenith=Color.Lerp(BlendSun(C(0x2D6494),C(0x3D4C73),C(0x040B1C),sunset,dark),BlendSun(C(0x526176),C(0x565365),C(0x0A1226),sunset,dark),cloud);
  var bounce=Color.Lerp(BlendSun(C(0xBED2E4),C(0xB2A4AB),C(0x43547A),sunset,dark),BlendSun(C(0xACBDCC),C(0xAB9891),C(0x394A6B),sunset,dark),cloud);
  var sunColor=Color.Lerp(BlendSun(C(0xFFEDD5),C(0xFF9B52),C(0x99BEF4),sunset,dark),BlendSun(C(0xCCD3DE),C(0xEDA57A),C(0x849AB4),sunset,dark),cloud);
  if(!driving){sunColor=C(0xEFF5FF);bounce=C(0xBECBD9);}
  sun.transform.rotation=Q.Euler(altitude,azimuth,0);
  sun.color=sunColor;
  float twilight=RRWeather.Hour(weather)==3?SmoothStep(0,1,(altitude-3)/4):1;
  sun.intensity=!driving?1.05f:Lerp(Lerp(1.21f,1.03f,sunset),.26f,dark)*Lerp(1,.31f,cloud)*twilight;
  RenderSettings.fogColor=horizon;RenderSettings.fogDensity=mist;
  RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
  RenderSettings.ambientSkyColor=bounce*.75f;RenderSettings.ambientEquatorColor=bounce*.57f;
  RenderSettings.ambientGroundColor=bounce*.29f;
  V source=-sun.transform.forward;
  Shader.SetGlobalVector("_SunDir",source);
  Shader.SetGlobalFloat("_Rain",rain);
  Shader.SetGlobalVector("_RRClimate",new Vector4(dark,amberLight,rain,fog));
  Shader.SetGlobalVector("_RRHorizon",new Vector4(horizon.r,horizon.g,horizon.b,mist));
  Shader.SetGlobalColor("_RRZenith",zenith);
  Shader.SetGlobalColor("_RRSkyLight",bounce);
  Shader.SetGlobalColor("_RRSolar",sunColor*sun.intensity);
 }
 void AtmosphereTick(){
#if !RR_BOT
  if(driving&&RRWeather.Hour(weather)==3){
   if(online||!paused&&!settings&&!mapOpen)lightClock=Repeat(lightClock+Time.deltaTime,SunPeriod);
   SkyFrame();
  }
  Shelter();IlluminateStreets();
  V origin=driving?loc+drawResidual:V.zero;
  V face=driving?Q.Euler(0,angle,0)*V.forward:V.forward;
  Shader.SetGlobalVector("_RRHead",new Vector4(origin.x,origin.z,face.x,face.z));
  Shader.SetGlobalVector("_RRCar",new Vector4(origin.y,Max(insidePass,nightLight+.41f*amberLight),jetLevel,Clamp01(brakeLevel*6)));
#endif
 }
}
