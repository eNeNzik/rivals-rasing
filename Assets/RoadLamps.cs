using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using F=UnityEngine.Vector4;
using U=UnityEngine.Vector2;
public partial class Rivals {
 static void ShiftLights(Rig g,Crush stamp){
  var sockets=lightPairs[g.coachId];
  for(int k=0;k<4;k++){
   V seat=k<2?sockets.head:sockets.tail;
   if((k&1)!=0)seat.x=-seat.x;
   V dent=V.ClampMagnitude(g.bulb[k]-seat+stamp.Push(seat),.597f);
   dent.y=Max(-seat.y*.613f,dent.y);
   g.bulb[k]=seat+dent;
   g.filaments[k]=Min(g.filaments[k],1-SmoothStep(0,1,InverseLerp(.138f,.26f,dent.magnitude)));
  }
 }
#if !RR_BOT
 // The footprint of a moving beam is a trapezoid in xz. The second UV pair
 // carries its height at each end. Overpasses never receive light from below.
 sealed class OpticBatch {
  readonly List<V> points=new List<V>(512);
  readonly List<V> normals=new List<V>(512);
  readonly List<F> uv=new List<F>(512);
  readonly List<Color> colors=new List<Color>(512);
  readonly List<int> indices=new List<int>(768);
  public Mesh mesh;
  public Material mat;
  public int Count=>points.Count/4;
  public void Start(){
   points.Clear();normals.Clear();uv.Clear();colors.Clear();indices.Clear();
  }
  public void Quad(V a,V b,F near,F far,V axis,Color color){
   int n=points.Count;
   V transverse=axis==V.zero?V.Cross(V.up,b-a).normalized:V.zero;
   for(int i=0;i<4;i++){
    bool bottom=i<2;
    int sign=(i==0||i==3)?-1:1;
    F u=bottom?near:far;
    u.x*=sign;
    V anchor=bottom?a:b;
    anchor+=transverse*u.x;
    points.Add(anchor);normals.Add(axis);uv.Add(u);colors.Add(color);
   }
   indices.Add(n);indices.Add(n+1);indices.Add(n+2);
   indices.Add(n);indices.Add(n+2);indices.Add(n+3);
  }
  public Mesh Upload(V center,string shader){
   if(!mesh){
    mesh=new Mesh{name=shader};mesh.MarkDynamic();
    mat=new Material(Resources.Load<Shader>(shader));
   }
   mesh.Clear(false);
   if(Count!=0){
    mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetColors(colors);
    mesh.SetTriangles(indices,0,false);mesh.bounds=new Bounds(center,V.one*696);
   }
   return mesh;
  }
  public void Dispose(){
   if(mesh)Object.Destroy(mesh);
   if(mat)Object.Destroy(mat);
  }
 }
 readonly OpticBatch headlights=new OpticBatch(),runningBulbs=new OpticBatch();
 RenderTexture roadGlow;
 MeshRenderer lampGlass;
 readonly static int lampColour=Shader.PropertyToID("_LED");
 void ReleaseBeams(){
  if(roadGlow){roadGlow.Release();Destroy(roadGlow);roadGlow=null;}
  Shader.SetGlobalTexture("_RRTrafficLight",Texture2D.blackTexture);
  Shader.SetGlobalVector("_RRCover",F.zero);
  if(lampGlass)lampGlass.enabled=false;
 }
 void BeamTarget(int size){
  if(roadGlow&&roadGlow.width==size&&roadGlow.IsCreated())return;
  ReleaseBeams();
  roadGlow=new RenderTexture(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){
   name="Traffic lighting",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
  roadGlow.Create();
  Shader.SetGlobalTexture("_RRTrafficLight",roadGlow);
 }
 void ProjectCars(V center,float span){
  if(headlights.Count>0){
   BeamTarget(quality==0?256:quality==1?512:768);
   var box=new F(center.x-span*.5f,center.z-span*.5f,1/span,center.y);
   Shader.SetGlobalVector("_RRCover",box);
   RenderTexture prior=RenderTexture.active;
   bool srgb=GL.sRGBWrite;
   try{
    GL.sRGBWrite=false;RenderTexture.active=roadGlow;GL.Clear(false,true,Color.clear);
    var m=headlights.Upload(center,"BeamField");
    if(headlights.mat.SetPass(0))Graphics.DrawMeshNow(m,Matrix4x4.identity);
   }finally{RenderTexture.active=prior;GL.sRGBWrite=srgb;}
  }else Shader.SetGlobalVector("_RRCover",F.zero);
  if(runningBulbs.Count>0){
   var m=runningBulbs.Upload(center,"DaylightRun");
   if(!lampGlass){
    var go=new GameObject("Visible vehicle lamps",typeof(MeshFilter),typeof(MeshRenderer));
    go.transform.SetParent(world,false);go.layer=10;
    go.GetComponent<MeshFilter>().sharedMesh=m;
    lampGlass=go.GetComponent<MeshRenderer>();
    lampGlass.sharedMaterial=runningBulbs.mat;
    lampGlass.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    lampGlass.receiveShadows=false;
   }
   lampGlass.enabled=true;
  }else if(lampGlass)lampGlass.enabled=false;
 }
 // Find the leading obstruction per lobe. Limit the near shadow calculation
 // to cars whose beams or bodies can reach the visible patch.
 readonly Vehicle[] litCars=new Vehicle[320];
 int litCount;
 float Sight(Vehicle owner,V pos,V dir,float distance){
  V side=V.Cross(V.up,dir);
  for(int n=0;n<litCount;n++){
   Vehicle v=litCars[n];
   if(v==owner)continue;
   V delta=v.position-pos;
   float along=V.Dot(dir,delta);
   if(along<.21f||along>=distance+3||Abs(delta.y+pos.y-owner.position.y)>3.25f+along*.26f)continue;
   float gap=Abs(V.Dot(side,delta));
   if(gap>2.9f)continue;
   V axis=v.body.forward;
   float extent=Abs(V.Dot(side,axis));
   float wide=Fleet[v.type].width+extent*1.286f;
   if(gap<wide+.22f){
    float solid=Max(.65f,along-Fleet[v.type].half+extent*1.31f);
    distance=Min(distance,solid+1.61f);
   }
  }
  return distance;
 }
 void Headlamps(){
  headlights.Start();runningBulbs.Start();
  float mode=Clamp01(nightLight+amberLight*.41f+RainGlow);
  bool lit=driving&&car!=null&&car.rig!=null&&world.gameObject.activeInHierarchy;
  Shader.SetGlobalVector("_RRBeamPair",F.zero);
  if(lit){
   var own=car.rig;
   for(int k=2;k<4;k++){
    V place=own.frame.TransformPoint(own.bulb[k]);
    float intensity=wrecked?0:own.stop*own.filaments[k];
    Shader.SetGlobalVector(k==2?"_RRTailR":"_RRTailL",new F(place.x,place.y,place.z,intensity));
   }
  }
  if(!lit||mode<.001f&&tunnelRange.y<=0){
   if(roadGlow||lampGlass&&lampGlass.enabled)ReleaseBeams();
   if(litCount>0){System.Array.Clear(litCars,0,litCount);litCount=0;}
   return;
  }
  V center=loc+drawResidual;
  float span=quality==2?204:quality==1?154:104;
  // Snap the projected texels in world space. This also avoids flicker
  // when the driver's chassis idles over a static line of traffic.
  float pixel=span/(quality==2?768:quality==1?512:256);
  center.x=Round(center.x/pixel)*pixel;center.z=Round(center.z/pixel)*pixel;
  System.Array.Clear(litCars,0,litCount);litCount=0;
  Gather(car);
  foreach(var b in rivals)Gather(b);
  foreach(var b in commuters)Gather(b);
  for(int i=0;i<litCount;i++)Shine(litCars[i]);
  ProjectCars(center,span);
  void Gather(Vehicle v){
   if(v==null||v.rig==null||!v.body||!v.body.gameObject.activeInHierarchy||litCount>=litCars.Length)return;
   float limit=quality==0?105:quality==1?174:267;
   if((v.position-center).sqrMagnitude<limit*limit)litCars[litCount++]=v;
  }
  void Shine(Vehicle v){
   var g=v.rig;
   if(g.local?wrecked:v.hp<=0||v.charred)return;
   float dist=(v.position-center).sqrMagnitude;
   bool project=dist<span*span*.41f;
   float amount=Max(mode,g.local?insidePass:InShelter(v.position)?1:0);
   if(amount<.005f)return;
   V f=g.frame.forward*(v.forwardZ?1:-1);
   V tangent=Flat(f).normalized;
   Color tint=g.tint.GetColor(lampColour);
   F pair=F.zero;
   for(int k=0;k<4;k++){
    bool front=k<2;
    float strength=g.filaments[k];
    if(strength<=.001f)continue;
    float gain=strength*amount;
    V lens=g.frame.TransformPoint(g.bulb[k]);
    V axis=front?tangent:-tangent;
    Color c=front?tint:new Color(1,.055f,.019f);
    float rear=.23f+.94f*g.stop;
    Color bulb=c*(gain*(front?1:rear));
    runningBulbs.Quad(lens,lens,new F(1,-1,front?1:0,0),new F(1,1,front?1:0,0),axis,bulb);
    if(!project)continue;
    float slope=Clamp((front?1:-1)*f.y,-.3f,.3f);
    if(front&&g.local){
     pair[k]=strength;pair[k+2]=Sight(v,lens,axis,64)+2.5f;
     continue;
    }
    float length=front?Sight(v,lens,axis,quality==2?42:quality==1?32:23):4.16f+2.53f*g.stop;
    float w=front?.78f:.59f;
    float end=w+(front?.292f:.32f)*length;
    float power=front?.707f:.353f+.628f*g.stop;
    V ray=lens+axis*length+V.up*(slope*length);
    headlights.Quad(lens,ray,new F(w,0,lens.y,front?length:-length),
     new F(end,length,ray.y,front?length:-length),V.zero,c*(power*gain));
   }
   if(g.local){
    Shader.SetGlobalVector("_RRBeamPair",pair);
    Shader.SetGlobalVector("_RRBeamTint",new F(tint.r,tint.g,tint.b,Clamp(f.y,-.3f,.3f)));
    Shader.SetGlobalVector("_RRHead",new F(v.position.x,v.position.z,tangent.x,tangent.z));
   }
  }
 }
#endif
}
