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
}
