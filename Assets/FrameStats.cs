using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals{
 bool showFps;int fps,frameCount,windowWidth=1440,windowHeight=810;float frameTimer;
 void FrameStats(){
  frameCount++;frameTimer+=Time.unscaledDeltaTime;
  if(frameTimer>=.4f){fps=RoundToInt(frameCount/frameTimer);frameCount=0;frameTimer=0;}
  if(testing)return;
  if(Tap(KeyCode.F3))showFps=!showFps;
  if(!Tap(KeyCode.F11))return;
  if(Screen.fullScreen)Screen.SetResolution(windowWidth,windowHeight,FullScreenMode.Windowed);
  else{
   windowWidth=Screen.width;windowHeight=Screen.height;
   Screen.SetResolution(Display.main.systemWidth,Display.main.systemHeight,FullScreenMode.FullScreenWindow);
  }
 }
 void WheelDetails(Vehicle v,int type){
  var rim=Variant(type,1);var tyre=Variant(type,2);
  if(rim==0&&tyre==0)return;
  foreach(var w in v.wheels){
   float s=Sign(w.localPosition.x);
   if(rim!=0){
    int count=4+rim*2;
    for(int j=0;j<count;j++){
     float a=360f*j/count;
     var q=Q.AngleAxis(a,V.right);
     Piece(w,Finish(type,1,"8793A3")+"/car",q*new V(.107f*s,.162f,0),new V(.008f,.182f,.013f+rim*.001f)).localRotation=Q.AngleAxis(a+rim*5,V.right);
    }
   }
   if(tyre!=0){
    int count=tyre==1?52:tyre==2?40:24;
    for(int j=0;j<count;j++){
     float a=360f*j/count;
     var q=Q.AngleAxis(a,V.right);
     Piece(w,tyre==1?"28292C":"393533",q*new V(-s*.023f,.37f,0),new V(.235f,.004f+.003f*tyre,.017f*tyre)).localRotation=q*Q.Euler(0,(j%2==0?1:-1)*tyre*3,0);
    }
   }
  }
 }
}
