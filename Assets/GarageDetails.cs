using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 bool garageDrag,cashIn;
 float orbitSpeed,viewDistance=8.55f,viewHeight=2.04f,idleView,returnFade,garageReveal;
 static float DragRate(float dx,float dt)=>Clamp(dx*2.5f/Max(.001f,dt),-260,260);
 void GarageOrbit(){
  if(settings){garageDrag=false;return;}
  if(Input.GetMouseButtonDown(0)&&pointer.x>(workshop?630:560)&&pointer.y<754)garageDrag=true;
  if(!Input.GetMouseButton(0))garageDrag=false;
  float dt=Time.unscaledDeltaTime;
  float wheel=Input.mouseScrollDelta.y;
  viewDistance=Clamp(viewDistance-wheel*.48f,5.95f,10.2f);
  if(garageDrag){
   idleView=0;
   orbitSpeed=Lerp(orbitSpeed,DragRate(Input.GetAxisRaw("Mouse X"),dt),1-Exp(-18*dt));
   viewHeight=Clamp(viewHeight-Input.GetAxisRaw("Mouse Y")*.08f,1.03f,3.62f);
  }else{
   idleView=wheel==0?idleView+dt:0;
   orbitSpeed=Lerp(orbitSpeed,idleView>3?5.2f:0,1-Exp(-(idleView>3?2:9)*dt));
  }
  previewAngle=Repeat(previewAngle+orbitSpeed*dt,360);
 }
 void ServiceBays(){
  for(int side=0;side<4;side++){
   Q q=Q.Euler(0,side*90,0);
   void B(string c,float x,float y,float z,float w,float h,float d)=>Part(c,q*new V(x,y,z),new V(w,h,d),90*side);
   string enamel=side%2==0?"B53827/car":"20657B/car";
   for(int j=-1;j<=1;j++){
    float x=-4+j*1.74f;
    B("19212B",x,.68f,10.42f,1.7f,1.32f,1.16f);
    for(int k=0;k<5;k++){
     B(enamel,x,.23f+k*.225f,9.804f,1.59f,.20f,.11f);
     B("ADB9BD/car",x,.29f+k*.225f,9.725f,.91f,.026f,.046f);
    }
    B("8D9396/car",x,1.39f,10.36f,1.79f,.11f,1.38f);
    B("303D46",x,2.44f,11.01f,1.74f,1.93f,.13f);
    for(int k=0;k<7;k++){
     B("A3B6BA/car",x-.6f+k*.19f,2.67f,10.907f,.042f,.26f+k*.052f,.055f);
     B("D88F37",x-.6f+k*.19f,2.39f-k*.027f,10.886f,.086f,.18f,.079f);
    }
    B("D1F8FF/light",x,3.32f,10.676f,1.71f,.059f,.239f);
   }
   for(int j=0;j<3;j++){
    float x=1.92f+2.03f*j;
    for(int k=0;k<5;k++){
     Part("17191E",q*new V(x,.16f+k*.29f,10),new V(.816f,.266f,.816f),0,pipe);
     Part("292B2E",q*new V(x,.198f+k*.29f,10),new V(.824f,.044f,.824f),0,pipe);
    }
    B("242E39",x,2.68f,11.4f,1.86f,1.39f,.18f);
    B("0D4C69/car",x,2.68f,11.24f,1.66f,1.17f,.18f);
    for(int k=0;k<10;k++)B(k%4==1?"FFA256/light":"65C5E3/light",x-.66f+.145f*k,2.52f+.17f*Sin(j+k*.73f),11.13f,.112f,.07f,.012f);
   }
   for(int sign=-1;sign<=1;sign+=2){
    B("273545",sign*7,2.45f,7,.461f,5.38f,.45f);
    B("EAA034",sign*7,1.03f,6.728f,.463f,.84f,.09f);
    for(int k=0;k<4;k++)B("15191E",sign*7,.7f+.23f*k,6.665f,.46f,.085f,.032f);
   }
   B("A9C4CC/car",0,5.14f,7,14.55f,.21f,.23f);
   B("E5F9FF/light",0,4.96f,6.892f,11.32f,.062f,.13f);
   for(int i=-3;i<=3;i++)B("405365",i*2,.001f,6,.018f,.004f,5.7f);
  }
 }
}
