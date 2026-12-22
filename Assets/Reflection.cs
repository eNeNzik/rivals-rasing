using UnityEngine;
using V=UnityEngine.Vector3;
public partial class Rivals {
 RenderTexture reflected;Camera lens;bool outside;int faceNo,skyId=-1;
 void Reflections(){
#if !RR_BOT
  if(!lens){
   lens=new GameObject("Paint reflections").AddComponent<Camera>();lens.enabled=false;
   lens.cullingMask=1|(1<<8)|(1<<9)|(1<<10)|(1<<12);lens.farClipPlane=235;lens.nearClipPlane=.18f;lens.allowMSAA=false;lens.allowHDR=false;
   lens.clearFlags=CameraClearFlags.Skybox;
  }
  int size=quality==2?512:quality==1?256:128;
  bool refresh=outside!=driving||skyId!=weather;
  if(!reflected||reflected.width!=size){
   if(reflected){reflected.Release();Destroy(reflected);}
   reflected=new RenderTexture(size,size,16){dimension=UnityEngine.Rendering.TextureDimension.Cube,useMipMap=true,autoGenerateMips=true};refresh=true;
  }
  if(!refresh&&(!driving||paused||settings||mapOpen||Time.frameCount%(quality==0?10:quality==1?4:2)!=0))return;
  outside=driving;skyId=weather;
  lens.transform.position=(driving?loc:V.zero)+V.up*1.36f;
  Shader.SetGlobalTexture("_EnvRoad",null);Shader.SetGlobalFloat("_PaintProbe",0);
  if(quality>0)DrawWildland(lens,true);
  lens.RenderToCubemap(reflected,refresh?63:1<<(faceNo++%6));
  Shader.SetGlobalTexture("_EnvRoad",reflected);Shader.SetGlobalFloat("_PaintProbe",1);
#endif
 }
}
