using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 bool garageDrag,cashIn;
 float zoomGoal=8.55f;
 float orbitSpeed,viewDistance=8.55f,viewHeight=2.04f,idleView,returnFade,garageReveal;
 static float DragRate(float dx,float dt)=>Clamp(dx*2.5f/Max(.001f,dt),-260,260);
 // Keep even the longest body inside the unmasked section on 4:3 and
 // ultrawide screens. Solve the horizontal angular span in camera space.
 void FrameGarage(Transform lens){
  float a=previewAngle*Deg2Rad;
  lens.position=new V(viewDistance*Sin(a),viewHeight+.124f*Sin(a*2),viewDistance*Cos(a));
  lens.LookAt(V.up*(.723f+.061f*InverseLerp(5.95f,8,viewDistance)));
  float left=1.5f,right=-1.5f,vertical=0;
  var spec=CarSpec;
  Quaternion inverse=Quaternion.Inverse(lens.rotation);
  for(int j=0;j<8;j++){
   V corner=new V((spec.width+.051f)*((j&1)==0?-1:1),(j&2)==0?.011f:1.54f,(spec.half+.088f)*((j&4)==0?-1:1));
   V eye=inverse*(corner-lens.position);
   float x=Atan2(eye.x,eye.z);
   left=Min(left,x);right=Max(right,x);
   vertical=Max(vertical,Abs(eye.y)/Max(.1f,eye.z));
  }
  float s=Min(1,cam.aspect*(9f/16));
  float lo=(workshop?-.353f:-.483f)*s,hi=1.697f*s;
  float zoom=1-SmoothStep(0,1,(viewDistance-5.95f)/2.6f);
  float focal=Tan((18-2*zoom)*Deg2Rad)/s;
  // Near-side corners are the closest to the lens after the yaw shift.
  focal=Max(focal,vertical*1.19f);
  for(int n=0;n<3;n++){
   float span=Atan(hi*focal)-Atan(lo*focal);
   float slope=hi/(1+hi*hi*focal*focal)-lo/(1+lo*lo*focal*focal);
   focal+=Max(0,(right-left-span)/slope);
  }
  float low=Atan(lo*focal)-left,high=Atan(hi*focal)-right;
  float target=Atan(focal*(lo+hi)*.5f)-.77f*(left+right)*.5f;
  float yaw=Clamp(target,low,Max(low,high));
  lens.Rotate(0,-yaw*Rad2Deg,0,Space.Self);
  // Keep the near bumper out of the join and workshop buttons.
  inverse=Quaternion.Inverse(lens.rotation);
  float bottom=0,top=0;
  for(int j=0;j<8;j++){
   bool upper=(j&2)!=0;
   V corner=new V(spec.width*((j&1)==0?-1:1),upper?1.54f:.007f,
                   spec.half*(upper?.63f:1.006f)*((j&4)==0?-1:1));
   V eye=inverse*(corner-lens.position);
   float y=Atan2(eye.y,eye.z);
   top=Max(top,y);bottom=Max(bottom,-y);
  }
  float baseline=workshop?.645f:.451f;
  float t=Atan(.698f*s*focal),b=Atan(baseline*s*focal);
  if(top+bottom>t+b)focal*=1.034f*(top+bottom)/(t+b);
  float tilt=Max(0,bottom-Atan(baseline*s*focal));
  // Protect the outside wing as pitch changes perspective.
  focal*=1+tilt*vertical;
  lens.Rotate(tilt*Rad2Deg,0,0,Space.Self);
  cam.fieldOfView=2*Atan(focal)*Rad2Deg;
 }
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
