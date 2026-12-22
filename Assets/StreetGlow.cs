using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using U=UnityEngine.Vector2;
public partial class Rivals {
#if !RR_BOT
 struct StreetEmitter {
  public V bulb,foot;
  public int id;
  public bool amber,store;
 }
 const int LightSide=384;
 readonly Dictionary<Vector2Int,List<StreetEmitter>> lampGrid=new Dictionary<Vector2Int,List<StreetEmitter>>();
 readonly List<V> bloomPoints=new List<V>(3000);
 readonly List<U> bloomCorners=new List<U>(3000);
 readonly List<Color32> bloomTints=new List<Color32>(3000);
 readonly List<int> bloomIndex=new List<int>(4500);
 readonly Color32[] streetEnergy=new Color32[LightSide*LightSide];
 Mesh corona;
 Texture2D poolLight;
 int lastX=int.MinValue,lastZ=int.MinValue,lastBroken=-1;
 static Vector2Int LampAddress(V at)=>new Vector2Int(FloorToInt(at.x/128),FloorToInt(at.z/128));
 void RegisterLight(int id,V top,V foot,bool warm,bool store=false){
  var address=LampAddress(foot);
  if(!lampGrid.TryGetValue(address,out var row))lampGrid[address]=row=new List<StreetEmitter>();
  row.Add(new StreetEmitter{id=id,bulb=top,foot=foot,amber=warm,store=store});
 }
 void PrepareStreetLight(){
  if(poolLight)return;
  poolLight=new Texture2D(LightSide,LightSide,TextureFormat.RGBA32,false,true){
   name="Street light projection",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
  Shader.SetGlobalTexture("_RRStreets",poolLight);
  var go=new GameObject("Lamp halos",typeof(MeshFilter),typeof(MeshRenderer));
  go.transform.SetParent(world,false);
  go.layer=10;
  var renderer=go.GetComponent<MeshRenderer>();
  renderer.sharedMaterial=new Material(Resources.Load<Shader>("LampHalos"));
  renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  renderer.receiveShadows=false;
  corona=new Mesh{name="Visible street lamps"};corona.MarkDynamic();
  go.GetComponent<MeshFilter>().sharedMesh=corona;
 }
 void PaintStreetPool(StreetEmitter source,int ox,int oz){
  float a=source.foot.x-ox-.5f,b=source.foot.z-oz-.5f;
  int r=source.store?9:source.amber?15:20;
  float radius=1f/(r*r);
  int lx=Max(0,FloorToInt(a)-r),ux=Min(LightSide-1,CeilToInt(a)+r);
  int lz=Max(0,FloorToInt(b)-r),uz=Min(LightSide-1,CeilToInt(b)+r);
  float y=source.bulb.y;
  for(int j=lz;j<=uz;j++){
   float z2=(j-b)*(j-b);
   for(int i=lx;i<=ux;i++){
    float dist=((i-a)*(i-a)+z2)*radius;
    if(dist>=1)continue;
    ref var pixel=ref streetEnergy[j*LightSide+i];
    int k=RoundToInt((source.store?112:243)*(1-dist)*(1-dist)/(1+dist*3.7f));
    // Local height gates stop the same lamp lighting crests above it.
    if(k>Max(pixel.r,pixel.g)){
     pixel.b=(byte)Clamp(RoundToInt(y*.5f),0,255);
     pixel.a=255;
    }
    if(source.amber)pixel.r=(byte)Min(255,pixel.r+k);
    else pixel.g=(byte)Min(255,pixel.g+k);
   }
  }
 }
 void AddHalo(StreetEmitter emitter){
  int j=bloomPoints.Count;
  var color=emitter.amber?new Color32(255,191,107,255):new Color32(182,216,255,255);
  for(int i=0;i<4;i++){
   bloomPoints.Add(emitter.bulb);
   bloomCorners.Add(new U(i==1||i==2?1:-1,i>=2?1:-1));
   bloomTints.Add(color);
  }
  bloomIndex.Add(j);bloomIndex.Add(j+1);bloomIndex.Add(j+2);
  bloomIndex.Add(j);bloomIndex.Add(j+2);bloomIndex.Add(j+3);
 }
 void IlluminateStreets(){
  if(!driving||nightLight+amberLight+RainGlow<.024f)return;
  int x=RoundToInt(loc.x/24)*24,z=RoundToInt(loc.z/24)*24;
  if(lastX==x&&lastZ==z&&lastBroken==broken.Count)return;
  lastX=x;lastZ=z;lastBroken=broken.Count;
  PrepareStreetLight();
  System.Array.Clear(streetEnergy,0,streetEnergy.Length);
  bloomPoints.Clear();bloomCorners.Clear();bloomTints.Clear();bloomIndex.Clear();
  int ox=x-LightSide/2,oz=z-LightSide/2;
  Shader.SetGlobalVector("_RRStreetOrigin",new Vector4(ox,oz,1f/LightSide,1));
  var center=LampAddress(loc);
  int cells=quality==2?5:quality==1?4:3;
  float meterRange=quality==2?488:quality==1?355:238;
  for(int a=-cells;a<=cells;a++)for(int b=-cells;b<=cells;b++){
   var key=new Vector2Int(center.x+a,center.y+b);
   if(!lampGrid.TryGetValue(key,out var lamps))continue;
   foreach(var lamp in lamps){
    if(lamp.id>=0&&broken.Contains(lamp.id))continue;
    if((lamp.foot-loc).sqrMagnitude>meterRange*meterRange)continue;
    if(!lamp.store)AddHalo(lamp);
    if(Abs(lamp.foot.x-x)<214&&Abs(lamp.foot.z-z)<214)PaintStreetPool(lamp,ox,oz);
   }
  }
  poolLight.SetPixels32(streetEnergy);poolLight.Apply(false);
  corona.Clear(false);
  corona.SetVertices(bloomPoints);corona.SetUVs(0,bloomCorners);corona.SetColors(bloomTints);
  corona.SetTriangles(bloomIndex,0,false);
  corona.bounds=new Bounds(loc,V.one*(meterRange*2+40));
 }
 float RainGlow=>RRWeather.Wet(weather)?.32f:RRWeather.Sky(weather)==1?.54f:0;
#endif
}
