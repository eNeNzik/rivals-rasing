#if !RR_BOT
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using W=UnityEngine.Vector4;

public partial class Rivals {
 // Only spend a second render where the horizon is visible. At the two
 // cheaper settings the water reflects the sky and uses the local probe.
 const float tideHeight=-.51f;
 Camera saltMirror;
 RenderTexture silver;
 Vector3 tideEye,tideRay;
 Matrix4x4 waterVP;
 double lastReflection=-100;
 static readonly int crest=Shader.PropertyToID("_RRTide");
 int coastRenders;
 void SeaGlass(Camera source){
  Shader.SetGlobalFloat("_RRSeaShine",0);
  Transform view=source.transform;
  V eye=view.position;
  if(quality<2||!driving||eye.x> -798||eye.y<tideHeight+.23f||eye.y>199)return;
  if(eye.x> -1145&&view.forward.x>.458f)return;
  if(!saltMirror){
   saltMirror=new GameObject("Ocean • reflected skyline").AddComponent<Camera>();
   saltMirror.enabled=false;
   silver=new RenderTexture(768,432,16,RenderTextureFormat.ARGB32){
    wrapMode=TextureWrapMode.Clamp,name="Ocean • reflected skyline",useMipMap=true,autoGenerateMips=true};
  }
  double now=Time.realtimeSinceStartupAsDouble;
  if(now-lastReflection>.033||(tideEye-eye).sqrMagnitude>2.47f||V.Dot(tideRay,view.forward)<.9981f||
      Abs(saltMirror.fieldOfView-source.fieldOfView)>.76f||testing){
   tideEye=eye;tideRay=view.forward;
   var target=saltMirror;
   target.targetTexture=silver;target.allowHDR=false;target.allowMSAA=false;
   target.clearFlags=CameraClearFlags.Skybox;
   target.aspect=source.aspect;target.fieldOfView=source.fieldOfView;
   target.cullingMask=source.cullingMask&~(1<<12);
   target.farClipPlane=Min(source.farClipPlane,1084);target.nearClipPlane=.12f;
   target.useOcclusionCulling=false;
   target.ResetProjectionMatrix();
   var reflect=Matrix4x4.Scale(new V(1,-1,1));
   reflect.m13=tideHeight*2;
   var flip=reflect.MultiplyPoint(eye);
   target.transform.SetPositionAndRotation(flip,Quaternion.LookRotation(reflect.MultiplyVector(view.forward),-reflect.MultiplyVector(view.up)));
   var world=source.worldToCameraMatrix*reflect;
   target.worldToCameraMatrix=world;
   var oblique=world.inverse.transpose*new W(0,1,0,-tideHeight-.022f);
   target.projectionMatrix=target.CalculateObliqueMatrix(oblique);
   waterVP=target.projectionMatrix*world;
   bool prior=GL.invertCulling;
   Shader.SetGlobalTexture(crest,null);
   try{
    GL.invertCulling=!prior;
    DrawWildland(target);target.Render();
    lastReflection=now;coastRenders++;
   }finally{
    GL.invertCulling=prior;
   }
  }
  Shader.SetGlobalMatrix("_RRSeaVP",waterVP);
  Shader.SetGlobalTexture(crest,silver);
  Shader.SetGlobalFloat("_RRSeaShine",1-SmoothStep(0,1,(eye.x+973)/175));
 }
}
#endif
