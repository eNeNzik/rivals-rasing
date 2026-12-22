using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 bool garageDrag,cashIn;
 float zoomGoal=8.55f;
 float orbitSpeed,viewDistance=8.55f,viewHeight=2.04f,idleView,returnFade,garageReveal;
 static float DragRate(float dx,float dt)=>Clamp(dx*2.5f/Max(.001f,dt),-260,260);
 void GarageOrbit(){
  if(settings){garageDrag=false;return;}
  if(Input.GetMouseButtonDown(0)&&pointer.x>(workshop?630:560)
   &&pointer.y<754&&(workshop||pointer.y<666||pointer.x>899))garageDrag=true;
  if(!Input.GetMouseButton(0))garageDrag=false;
  float dt=Min(.085f,Time.unscaledDeltaTime);
  float wheel=Input.mouseScrollDelta.y;
  if(wheel!=0)zoomGoal=Clamp(zoomGoal-wheel*.52f,5.95f,10.2f);
  viewDistance=Lerp(viewDistance,zoomGoal,1-Exp(-dt*16.6f));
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
}
