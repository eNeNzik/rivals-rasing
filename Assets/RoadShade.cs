#if !RR_BOT
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 Mesh groundShade;
 Material shadeMat;
 readonly Matrix4x4[] shadesAt=new Matrix4x4[256];
 void DrawGrounding(){
  if(!groundShade){
   groundShade=new Mesh{name="Tyre contact and chassis shade"};
   groundShade.vertices=new[]{new V(-1,0,1),new V(1,0,1),new V(1,0,-1),new V(-1,0,-1)};
   groundShade.triangles=new[]{0,1,2,2,3,0};
   groundShade.RecalculateBounds();groundShade.UploadMeshData(true);
   shadeMat=new Material(Resources.Load<Shader>("RoadShade")){enableInstancing=true};
  }
  int count=0;
  void Add(Vehicle v){
   if(v==null||!v.body||!v.body.gameObject.activeInHierarchy||v.wheels.Count<4)return;
   V pt=v.body.position;
   if(driving&&(pt-loc).sqrMagnitude>95*95)return;
   var hub=v.wheels[0].localPosition;
   float x=Mathf.Abs(hub.x),z=Mathf.Abs(hub.z);
   Q q=v.body.rotation;
   if(driving&&v==car){
    q=rideRotation;
    pt=loc+drawResidual;
   }
   var m=Matrix4x4.TRS(pt+V.up*.029f,q,new V(x*1.93f,1,z*2.064f));
   shadesAt[count++]=m;
   if(count==shadesAt.Length)Flush();
  }
  void Flush(){
   if(count==0)return;
   var settings=new RenderParams(shadeMat){
    camera=cam,layer=10,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,
    lightProbeUsage=LightProbeUsage.Off,reflectionProbeUsage=ReflectionProbeUsage.Off
   };
   Graphics.RenderMeshInstanced(settings,groundShade,0,shadesAt,count);count=0;
  }
  Add(car);
  if(driving){
   foreach(var b in commuters)Add(b);
   foreach(var b in rivals)Add(b);
   foreach(var b in salvage)Add(b);
  }
  Flush();
 }
}
#endif
