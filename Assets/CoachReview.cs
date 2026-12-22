#if RR_VERIFY
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 void Walkaround(Vehicle v,string key,bool road=false){
  V p=v.body.position;Q r=v.body.rotation*Q.Inverse(v.correction);
  float h=v.roofHeight;
  float size=Max(.852f,(h+2.2f)*.276f);
  void Capture(string side,V d,float y,float fov){
   FrameAt(p+r*d*size,p+V.up*y,fov);ReviewCapture(key+side);
  }
  Capture("-F",new V(4.38f,1.66f,6.13f),h*.482f,25);
  Capture("-B",new V(-3.89f,1.32f,-6.47f),h*.482f,25);
  if(!v.civil&&!road)Capture("-L",new V(-7.75f,1.25f,.09f),h*.46f,24);
 }
 IEnumerator Turntable(){
  BeginFrameSet("Turn",1600,900,4);
  owned=(1<<Fleet.Length)-1;
  int capture=0;
  foreach(int i in new[]{0,10,11}){
   SelectCar(i);
   yield return null;yield return null;
   for(int j=0;j<128;j++){
    float t=j/127f,u=SmoothStep(0,1,t);
    float offset=i==0?-.16f:i==10?-.839f:-2.169f;
    float angle=offset-u*1.503f;
    V orbit=new V(Sin(angle),0,Cos(angle));
    V pt=orbit*Lerp(7.62f,6.95f,u)+V.up*(1.183f+.877f*Sin(t*3.1416f));
    car.Show(V.zero,Q.identity,0,11*Sin(angle),0);
    FrameAt(pt,V.up*.677f,26);
    ReviewCapture((capture++).ToString("D4"),true);yield return null;
   }
  }
 }
 IEnumerator ReviewEvo(){
  BeginFrameSet("Evo",1920,1080,4);
  owned=(1<<Fleet.Length)-1;weather=0;quality=range=2;ApplyGraphics();SelectCar(11);
  yield return null;yield return null;
  Ensure(Fleet[car.type].asset=="Huracan","review vehicle");
  void Cut(string name,V pos,V target,float lens=24){
   V p=car.rig.frame.position;Q r=car.rig.frame.rotation*Q.Inverse(car.correction);
   FrameAt(p+r*pos,p+r*target,lens);ReviewCapture(name);
  }
  Walkaround(car,"EVO");
  Cut("Prow",new V(-.02f,.61f,6.35f),new V(0,.573f,1),19);
  Cut("Top",new V(2.31f,3.82f,4.57f),new V(0,.536f,.641f),32);
  Cut("Lamp",new V(1.35f,.901f,3.37f),new V(.492f,.389f,1.94f),29);
  Cut("Rim",new V(2.96f,.724f,1.58f),new V(.897f,.396f,1.434f),24);
  Drive();EmptyStreet();yield return SetScene(road[1],Forward(1),0,8);
  car.rig.VisibleDriver(true,false);
  car.Show(car.position,rideRotation,0,8,.016f);
  Walkaround(car,"V10",true);
  Cut("Drive",new V(3.93f,.894f,5.46f),V.up*.56f,23);
  Cut("Profile",new V(7.51f,.68f,.031f),V.up*.56f,22);
  Cut("Stance",new V(-4.21f,.694f,5.98f),V.up*.647f,24);
  Cut("Street",new V(-.02f,.802f,7.19f),new V(0,.511f,.52f),18);
  var eye=car.rig.fit.eye;
  var g=car.rig;Ensure(g.helmet&&g.helmet.parent==g.driver,"helmet hierarchy");
  for(int step=0;step<18;step++)g.Helm(18,21,.016f);
  Ensure(g.glance>8&&g.glance<15,"turn gaze");
  Cut("Glance",eye+new V(.434f,.062f,.491f),eye-V.up*.052f,41);
  for(int step=0;step<64;step++)g.Helm(0,0,.016f);
  Ensure(Abs(g.glance)<.04f,"neutral gaze");
  Debug.Log("RR_BODY size="+car.rig.panels.bounds.size+" wheel="+car.body.Find("WheelFL").localPosition+" eye="+eye);
  Cut("Side",eye+new V(-1.449f,.26f,.676f),eye-V.up*.073f,26);
  Cut("Pilot",eye+new V(.571f,.011f,.358f),eye-V.up*.077f,54);
  Cut("Harness",eye+new V(.437f,.084f,.133f),eye-V.up*.186f,67);
  Cut("Glove",eye+new V(.523f,.033f,.062f),eye+new V(.094f,-.237f,.548f),46);
  cameraMode=1;yield return null;
  Ensure(!g.helmet.gameObject.activeInHierarchy,"helmet hidden in first person");
  ReviewCapture("Cockpit");
 }
 IEnumerator ReviewCars(){
  BeginFrameSet("Motor",1440,810,4);
  owned=(1<<Fleet.Length)-1;
  weather=0;
  Ensure(coachFit.Length==Fleet.Length+civilianNames.Length,"coach count");
  for(int i=0;i<Fleet.Length;i++){
   if(driving)ToGarage();
   SelectCar(i);yield return null;yield return null;
   var g=car.rig;
   string name=Fleet[i].asset;
   Debug.Log($"RR_COACH {name} eye={g.fit.eye} shellScale={g.panels.transform.localScale} shellSize={g.panels.bounds.size} rotation={g.panels.transform.localRotation.eulerAngles} radius={g.fit.radius}");
   Ensure(g.helmet&&g.driver&&g.helmet.parent==g.driver&&!g.helmet.gameObject.activeInHierarchy,"parked driver "+name);
   Ensure(g.helmet.GetComponent<MeshFilter>().sharedMesh.vertexCount>300,"helmet mesh "+name);
   Ensure(car.wheels.Count==4&&g.left&&g.right&&g.steering,"rig "+name);
   Ensure(Abs(g.fit.eye.x-g.steering.localPosition.x)<.002f,"steering side "+name);
   Ensure(g.fit.eye.y>0&&g.fit.eye.y<car.roofHeight,"headroom "+name);
   Walkaround(car,name);
   if(i==0||i==11||i==10){
    V wheel=car.body.Find("WheelFL").position;
    FrameAt(wheel+(wheel.x>0?V.right:V.left)*1.75f+V.up*.37f+V.forward*.64f,wheel,29);
    ReviewCapture(name+"-tyre");
   }
   Drive();EmptyStreet();
   yield return SetScene(road[1],Forward(1),0,3);
   cameraMode=1;yield return null;
   Ensure(!g.helmet.gameObject.activeInHierarchy,"helmet in cockpit "+name);
   for(int angle=-32;angle<=32;angle+=2){
    car.Show(car.position,rideRotation,0,angle,.016f);
    foreach(var arm in g.hands)Ensure(arm.Fitted(g.steering),"arm reach "+name);
    if(angle==16&&i==0)ReviewCapture(name+"-turn");
   }
   car.Show(car.position,rideRotation,0,0,0);
   ReviewCapture(name+"-seat");
   cameraMode=0;yield return null;Walkaround(car,"sun"+name,true);
   Ensure(g.helmet.gameObject.activeInHierarchy,"driver outside cockpit "+name);
   var eye=g.fit.eye;
   var rot=g.frame.rotation*Q.Inverse(car.correction);
   V Seat(V local)=>g.frame.position+rot*(eye+local);
   FrameAt(Seat(new V(.521f,.013f,.33f)),Seat(-V.up*.094f),54);
   ReviewCapture(name+"-pilot");
   if(i==0||i==11){
    weather=3;LightSetup();cameraMode=1;yield return null;
    g.phase=.25f;g.Wipe(true,0,20);
    ReviewCapture(name+"-rain");
   }
   cameraMode=0;
  }
  ToGarage();
  car.body.gameObject.SetActive(false);
  for(int i=0;i<civilianNames.Length;i++){
   var b=Make(civilTypes[i],(i+2)%fleetColors.Length,civilianNames[i]);
   b.Show(V.zero,Q.identity,0,0,0);b.detail.ForceLOD(0);
   yield return null;
   Walkaround(b,civilianNames[i]);
   Ensure(b.rig.driver&&b.rig.driver.gameObject.activeInHierarchy&&!b.rig.helmet,"civilian "+i);
   if(i<4||i==11||i==17){
    var g=b.rig;var rot=g.frame.rotation*Q.Inverse(b.correction);
    var eye=g.frame.position+rot*g.fit.eye;
    FrameAt(eye+rot*new V(.492f,.048f,.327f),eye-V.up*.08f,55);
    ReviewCapture(civilianNames[i]+"-pilot");
   }
   if(i==0||i==2||i==11){
    for(int n=1;n<=2;n++){
     b.detail.ForceLOD(n);yield return null;
     Walkaround(b,civilianNames[i]+"-"+n);
    }
   }
   b.body.gameObject.SetActive(false);Destroy(b.body.gameObject);
  }
  for(int i=0;i<Fleet.Length;i++){
   SelectCar(i);yield return null;
   CheckPlateMount();
   var g=car.rig;
   float old=car.wheelAngle;
   float step=2*PI*g.fit.radius*.25f;
   car.Show(V.zero,Q.identity,step,18,1f);
   Ensure(Abs(DeltaAngle(car.wheelAngle,old)-(-90))<.002f,"wheel arc "+i);
   for(int j=0;j<4;j++){
    var t=car.wheels[j];
    Ensure(g.brakes[j]&&(t.localPosition-g.brakes[j].localPosition).sqrMagnitude<.00001f,"hub "+i);
    Ensure(Abs(t.localPosition.y-g.fit.radius)<.001f,"ride height "+i);
    Ensure(V.Angle(g.brakes[j].right,t.right)<.1f,"caliper "+i);
   }
  }
  Debug.Log("RR_COACH_PASS chassis=32 seat=12 plates=24 hands=792 helmets=12 commuters=20");
 }
}
#endif
