#if !RR_BOT
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using W=UnityEngine.Vector4;
public partial class Rivals {
 Transform fanL,fanR;
 Camera floorEye;
 RenderTexture floorTexture;
 Material paving;
 V lastStudioEye;
 Quaternion lastStudioDirection;
 double lastStudioDraw=-1;
 int studioDraws;
 void PitDecor(){
  var group=Instantiate(Resources.Load<GameObject>("Officina"),studio,false);
  var wall=new Material(Resources.Load<Shader>("PaddockWall"));
  wall.SetTexture("_Print",Resources.Load<Texture2D>("Paddock"));
  wall.SetTexture("_Brick",Resources.Load<Texture2D>("ClayBrick"));
  wall.SetTexture("_Panels",Resources.Load<Texture2D>("Limewall"));
  var colors=new W[bayColors.Length];
  for(int i=0;i<colors.Length;i++)colors[i]=C(bayColors[i]);
  wall.SetVectorArray("_Swatch",colors);
  foreach(var part in group.GetComponentsInChildren<MeshRenderer>()){
   part.gameObject.layer=8;
   part.sharedMaterial=wall;
   part.shadowCastingMode=ShadowCastingMode.Off;
   part.lightProbeUsage=LightProbeUsage.Off;
   part.reflectionProbeUsage=ReflectionProbeUsage.Off;
   if(part.name=="Vent0")fanL=part.transform;
   else if(part.name=="Vent1")fanR=part.transform;
  }
  var slab=new GameObject("Resin and polished concrete",typeof(MeshRenderer),typeof(MeshFilter));
  slab.transform.SetParent(studio,false);slab.layer=9;
  var tile=new Mesh{name="Bay floor"};
  tile.vertices=new[]{new V(-14,-.009f,-14),new V(-14,-.009f,14),new V(14,-.009f,14),new V(14,-.009f,-14)};
  tile.triangles=new[]{0,1,2,2,3,0};tile.RecalculateBounds();tile.UploadMeshData(true);
  slab.GetComponent<MeshFilter>().sharedMesh=tile;
  var renderer=slab.GetComponent<MeshRenderer>();
  renderer.shadowCastingMode=ShadowCastingMode.Off;
  renderer.sharedMaterial=paving=new Material(Resources.Load<Shader>("Burnished"));
  var ao=new Texture2D(384,384,TextureFormat.R8,true,true){
   name="Officina • roof visibility",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
  ao.LoadRawTextureData(Resources.Load<TextAsset>("PlinthLight").bytes);ao.Apply(true,true);
  paving.SetTexture("_Shadow",ao);
  paving.SetTexture("_Stone",Resources.Load<Texture2D>("DeckConcrete"));
  paving.SetTexture("_Floor",Resources.Load<Texture2D>("CrackedYard"));
 }
 void ReleaseFloor(){
  if(!floorTexture)return;
  if(floorEye)floorEye.targetTexture=null;
  paving.SetTexture("_BayMirror",null);
  floorTexture.Release();Destroy(floorTexture);floorTexture=null;lastStudioDraw=-1;
 }
 void StudioLights(){
  if(!paving)return;
  grading.Gallery(!driving);
  if(driving){ReleaseFloor();return;}
  float dt=Min(.084f,Time.unscaledDeltaTime);
  fanL.Rotate(V.up,dt*37.08f,Space.World);fanR.Rotate(V.up,dt*31.6f,Space.World);
  if(quality<1){
   ReleaseFloor();paving.SetFloat("_FloorCoat",0);return;
  }
  if(!floorEye){
   floorEye=new GameObject("Garage • angle of reflection").AddComponent<Camera>();
   floorEye.enabled=false;floorEye.allowMSAA=false;floorEye.allowHDR=false;
   floorEye.useOcclusionCulling=false;floorEye.nearClipPlane=.036f;floorEye.farClipPlane=61;
   floorEye.cullingMask=cam.cullingMask&~(1<<9);
   floorEye.clearFlags=CameraClearFlags.SolidColor;floorEye.backgroundColor=C(0x161F27);
  }
  int w=quality==2?864:448;
  if(!floorTexture||floorTexture.width!=w){
   ReleaseFloor();
   floorTexture=new RenderTexture(w,w*9/16,16,RenderTextureFormat.ARGB32){
    name="Garage • polished floor",useMipMap=true,autoGenerateMips=true,
    filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
   floorEye.targetTexture=floorTexture;
  }
  var view=cam.transform;
  double now=Time.realtimeSinceStartupAsDouble;
  bool orbit=(view.position-lastStudioEye).sqrMagnitude>.0067f||Quaternion.Angle(lastStudioDirection,view.rotation)>.816f;
  if(!testing&&lastStudioDraw>=0&&!orbit&&now-lastStudioDraw<(quality==2?.024:.055))return;
  lastStudioEye=view.position;lastStudioDirection=view.rotation;
  if(view.position.y<=.06f){paving.SetFloat("_FloorCoat",0);return;}
  floorEye.fieldOfView=cam.fieldOfView;floorEye.aspect=cam.aspect;floorEye.ResetProjectionMatrix();
  var reflect=Matrix4x4.Scale(new V(1,-1,1));reflect.m13=-.018f;
  floorEye.transform.SetPositionAndRotation(reflect.MultiplyPoint(view.position),
   Quaternion.LookRotation(reflect.MultiplyVector(view.forward),-reflect.MultiplyVector(view.up)));
  var screen=cam.worldToCameraMatrix*reflect;
  floorEye.worldToCameraMatrix=screen;
  floorEye.projectionMatrix=floorEye.CalculateObliqueMatrix(screen.inverse.transpose*new W(0,1,0,.006f));
  bool old=GL.invertCulling;
  try{
   GL.invertCulling=!old;
   floorEye.Render();
   lastStudioDraw=now;studioDraws++;
  }finally{GL.invertCulling=old;}
  paving.SetFloat("_FloorCoat",1);
  paving.SetMatrix("_BayVP",floorEye.projectionMatrix*screen);
  paving.SetTexture("_BayMirror",floorTexture);
 }
}
#endif
