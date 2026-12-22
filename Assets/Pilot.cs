using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Rivals {
 // Author the cuff and upper sleeve along local +Z, one metre long. The only
 // scale correction is along the bone. The wrist remains on the wheel rim.
 sealed class Arms {
  readonly Transform upper,lower,hand;
  readonly V shoulder,reach;
  readonly float side;
  public Arms(Transform body,string label,int sign){
   side=sign;
   upper=body.Find("Sleeve"+label);lower=body.Find("Cuff"+label);
   hand=body.Find("Grip"+label);
   shoulder=upper.localPosition;
   var wheel=body.Find("Handwheel");
   reach=hand.localPosition-wheel.localPosition;
   Follow(wheel);
  }
  public void Visible(bool show){
   if(upper.gameObject.activeSelf==show)return;
   upper.gameObject.SetActive(show);lower.gameObject.SetActive(show);hand.gameObject.SetActive(show);
  }
  public void Follow(Transform wheel){
   V wrist=wheel.localPosition+wheel.localRotation*reach;
   V offset=wrist-shoulder;
   float d=Max(.001f,offset.magnitude);
   V along=offset/d;
   V pole=V.ProjectOnPlane(new V(.38f*side,-1,-.13f),along).normalized;
   const float arm=.31f,sleeve=.281f;
   float t=Clamp((d*d+arm*arm-sleeve*sleeve)/(2*d),.078f,d*.598f);
   V elbow=shoulder+along*t+pole*Sqrt(Max(.0004f,arm*arm-t*t));
   Set(upper,shoulder,elbow);Set(lower,elbow,wrist);
   hand.SetLocalPositionAndRotation(wrist,wheel.localRotation);
  }
  static void Set(Transform piece,V from,V to){
   V span=to-from;
   piece.SetLocalPositionAndRotation(from,Q.FromToRotation(V.forward,span.normalized));
   piece.localScale=new V(1,1,span.magnitude);
  }
#if RR_VERIFY
  public bool Fitted(Transform wheel){
   V tip=lower.localRotation*V.forward*lower.localScale.z+lower.localPosition;
   V grip=wheel.localRotation*reach+wheel.localPosition;
   return (tip-hand.localPosition).sqrMagnitude<1e-6f&&(grip-tip).sqrMagnitude<1e-6f&&
    upper.localScale.z<.429f&&lower.localScale.z<.406f;
  }
#endif
 }
#if !RR_BOT
 Camera rearCamera;
 RenderTexture rearImage;
 float mirrorTime;
 readonly Vector4[] dashPath=new Vector4[24];
 void CabinTick(bool first){
  Shader.SetGlobalFloat("_RRInside",first?1:0);
  if(!first){mirrorTime=0;return;}
  Shader.SetGlobalVector("_RRDrive",new Vector4(Clamp(actual*3.6f,0,599),Clamp01(revs),nitro,1-damage));
  bool saved=wide;wide=OutsideCity;var center=Map(loc);
  Shader.SetGlobalTexture("_RRAtlas",wide?region:chart);
  Shader.SetGlobalVector("_RRPanel",new Vector4(center.x,center.y,wide?.011f:.064f,angle*Deg2Rad));
  wide=saved;
  float tau=angle*Deg2Rad;
  V forward=new V(Sin(tau),0,Cos(tau)),right=V.Cross(V.up,forward);
  int points=0;
  if(racing||HasGuide){
   float progress=racing?MyProgress():0;
   V old=loc;
   for(int j=0;j<dashPath.Length;j++){
    V next;
    if(racing)next=EventPoint(progress+(j+1)*14,0,out _,true);
    else if(j+1<gps.path.Count)next=gps.path[j+1];
    else break;
    V a=old-loc,b=next-loc;
    dashPath[points++]=new Vector4(V.Dot(right,a),V.Dot(forward,a),V.Dot(right,b),V.Dot(forward,b));
    old=next;
    if(b.sqrMagnitude>340*340)break;
   }
  }
  Shader.SetGlobalInt("_RRLegs",points);Shader.SetGlobalVectorArray("_RRNavigation",dashPath);
  int w=quality==0?256:quality==1?512:896;
  if(!rearCamera){
   rearCamera=new GameObject("Rearward view").AddComponent<Camera>();
   rearCamera.enabled=false;rearCamera.cullingMask=~(1<<11);
   rearCamera.allowHDR=false;rearCamera.allowMSAA=false;rearCamera.useOcclusionCulling=false;
   rearCamera.clearFlags=CameraClearFlags.Skybox;
   rearCamera.nearClipPlane=.12f;rearCamera.fieldOfView=38f;
  }
  if(!rearImage||rearImage.width!=w){
   if(rearImage){rearCamera.targetTexture=null;rearImage.Release();Destroy(rearImage);}
   rearImage=new RenderTexture(w,w/4,16,RenderTextureFormat.ARGB32){name="Cabin • rear",wrapMode=TextureWrapMode.Clamp};
   rearCamera.targetTexture=rearImage;mirrorTime=0;
  }
  if(mirrorTime>Time.time)return;
  mirrorTime=Time.time+(quality==2?.029f:quality==1?.05f:.091f);
  var q=car.rig.frame.rotation*Q.Inverse(car.correction);
  V eye=car.rig.fit.eye;
  rearCamera.transform.SetPositionAndRotation(car.rig.frame.position+q*new V(0,eye.y+.107f,-CarSpec.half*.7f),q*Q.Euler(2,180,0));
  rearCamera.farClipPlane=quality==2?396:quality==1?213:136;
  Shader.SetGlobalFloat("_RRInside",0);Shader.SetGlobalTexture("_RRRear",null);
  DrawWildland(rearCamera);
  rearCamera.Render();
  Shader.SetGlobalTexture("_RRRear",rearImage);Shader.SetGlobalFloat("_RRInside",1);
 }
#endif
}