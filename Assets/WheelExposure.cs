#if !RR_BOT
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 readonly Vector4[] rimAxes=new Vector4[4];
 readonly Vector4[] rimScreens=new Vector4[4];
 void WheelsInView(Camera lens,Material effect){
  int count=0;
  if(quality==2&&driving){
   var eye=lens.transform.position;
   Vehicle close=null;
   float best=14*14;
   void Consider(Vehicle b){
    if(!b.body||!b.body.gameObject.activeInHierarchy||b.hp<=0||b.rig==null||Abs(b.rig.lastSpeed)<5)return;
    V v=b.position-eye;
    if(V.Dot(v,lens.transform.forward)<1)return;
    if(v.sqrMagnitude>=best)return;
    best=v.sqrMagnitude;close=b;
   }
   void Add(Vehicle v){
    var rig=v.rig;
    float speed=Abs(rig.lastSpeed);
    if(speed<4.2f||rig.burn>.18f)return;
    float shutter=Clamp(speed*.00667f/v.radius,0,1.17f);
    float side=Max(.07f,Fleet[v.type].width-Abs(rig.rest[0].x)-.022f);
    float rim=v.radius*(v.civil?.622f:.677f);
    for(int j=0;j<4&&count<4;j++){
     Transform axle=v.wheels[j];
     V outwards=axle.right*Sign(rig.rest[j].x);
     V c=axle.position+outwards*side;
     if(V.Dot(eye-c,outwards)<=.02f)continue;
     var p=lens.WorldToViewportPoint(c);
     if(p.z<.57f||p.x<-.07f||p.x>1.07f||p.y<-.07f||p.y>1.07f)continue;
     // Describe the ellipse by two projected radii. Tilt and steering are
     // already present in the basis and only the spokes receive exposure.
     V major=V.Cross((c-eye).normalized,outwards);
     if(major.sqrMagnitude<.001f)major=V.up;
     major=major.normalized;
     var a=lens.WorldToViewportPoint(c+major*rim)-p;
     var b=lens.WorldToViewportPoint(c+V.Cross(major,outwards)*rim)-p;
     if(Abs(a.x*b.y-b.x*a.y)<.000007f)continue;
     rimAxes[count]=new Vector4(a.x,a.y,b.x,b.y);
     rimScreens[count++]=new Vector4(p.x,p.y,p.z,shutter);
    }
   }
   if(car!=null&&cameraMode!=1)Add(car);
   foreach(var r in rivals)Consider(r);
   foreach(var b in commuters)Consider(b);
   if(close!=null)Add(close);
  }
  effect.SetInt("_SpinCount",count);
  if(count>0){effect.SetVectorArray("_Rim",rimScreens);effect.SetVectorArray("_Axes",rimAxes);}
 }
}
#endif
