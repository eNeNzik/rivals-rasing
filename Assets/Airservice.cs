using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals{
 // Service lanes clear of the runway and public terminal approach.
 void GroundCrew(){
  int n=0;
  for(int i=0;i<7;i++){
   V p=AirPt(4552+i*19,1116);
   for(int j=0;j<3;j++){
    V at=p+V.right*(j*4.142f);
    RegisterSolid(at,j==0?"tug":"freight",1.817f,.887f,0,0);
#if !RR_BOT
    var apron=Blocks(at);
    void Box(int key,int tint,float x,float y,float z,float w,float h,float d){
     apron.Box(key,tint,at+new V(x,y,z),new V(w,h,d),Q.identity);
    }
    Box(0,0x2A2E32,0,.447f,0,3.421f,.214f,1.73f);
    for(int x=-1;x<=1;x+=2){
     var hub=at+new V(x*1.17f,.31f,0);
     for(int s=-1;s<=1;s+=2){
      V offset=V.forward*s;
      apron.Tube(0,0x242321,hub+offset*.634f,hub+offset*.891f,.316f,.316f,12);
      apron.Tube(alloy,0xB0B5BA,hub+offset*.889f,hub+offset*.914f,.187f,.172f,9);
     }
    }
    if(j==0){
     Box(alloy,0xE3B535,0,.87f,0,3.548f,.657f,1.723f);
     Box(43,0x285169,-.334f,1.581f,0,1.814f,.954f,1.586f);
     Box(0,0xF0EEE6,-.334f,2.073f,0,1.99f,.094f,1.679f);
     Box(neon,0xEC8423,-.334f,2.211f,0,.241f,.216f,.236f);
     Box(0,0x4D4B47,-1.816f,.69f,0,.144f,.41f,1.742f);
     for(int s=-1;s<=1;s+=2){
      Box(neon,0xDED4B6,-1.789f,1.026f,s*.67f,.098f,.139f,.281f);
      for(int k=-1;k<=1;k+=2)Box(alloy,0xD7DEE1,-.334f+.897f*k,1.599f,s*.784f,.098f,1.02f,.088f);
     }
    }else{
     Box(alloy,0xE7E0C7,0,.625f,0,3.675f,.183f,1.78f);
     Box(0,0x414A49,-2.048f,.43f,0,.943f,.098f,.109f);
     int tint=(i+j)%3==0?0xBF5338:0x256988;
     if((i+j)%4==0){
      for(int k=-1;k<=1;k++)Box(0,k==0?tint:0xD9B36F,k*1.07f,1.163f,0,.964f,.881f,1.37f);
     }else{
      Box(industrialSheet,tint,0,1.352f,0,3.278f,1.334f,1.651f);
      Box(alloy,0xD1D8D8,0,2.063f,0,3.401f,.139f,1.68f);
      for(int x=-2;x<=2;x++)Box(alloy,0xA5B5B6,x*.815f,1.35f,0,.07f,1.319f,1.708f);
     }
    }
#endif
    n++;
   }
  }
  for(int i=0;i<4;i++){
   V p=AirPt(4417+i*10,1094);
   RegisterSolid(p,"tank",4.38f,0,0,0);
#if !RR_BOT
   var f=Blocks(p);
   f.Tube(alloy,0xDFE2D9,p-V.up*.9f,p+V.up*8.29f,4.359f,4.36f,24);
   f.Tube(0,0xBA3E2B,p+V.up*6.267f,p+V.up*7.124f,4.374f,4.374f,24);
   f.Tube(alloy,0x899294,p+V.up*8.244f,p+V.up*8.992f,4.38f,.417f,24);
   for(int k=0;k<2;k++){
    V a=p+new V(.703f*k,0,-4.441f);
    f.Beam(0,0x525A5B,a,a+V.up*9.027f,.052f,.053f);
   }
   for(int k=1;k<27;k++){
    V a=p+new V(0,k*.322f,-4.446f);
    f.Beam(0,0x373F41,a,a+V.right*.704f,.061f,.059f);
   }
#endif
  }
  for(int k=-1;k<=1;k+=2){
   V post=AtPaving(XZ(4490+k*7.53f,1348));
   RegisterSolid(post,"guide",.126f,0,0,0);
#if !RR_BOT
   var f=Blocks(post);
   f.Tube(alloy,0x808687,post-V.up*.51f,post+V.up*7.35f,.201f,.144f,12);
   f.Tube(0,0xF5DD91,post+V.up*1.5f,post+V.up*2.317f,.199f,.197f,12);
   if(k>0){
    V center=post+new V(-7.53f,6.371f,0);
    f.Box(0,0x1C3854,center,new V(15.611f,2.127f,.403f),Q.identity);
    Lettering(f,center+V.forward*.293f,V.forward,"AEROPORTO",1.147f);
    Lettering(f,center-V.forward*.294f,V.back,"USCITA",1.147f);
   }
#endif
  }
  for(int i=0;i<5;i++)for(int k=-1;k<=1;k+=2){
   var t=AtPaving(XZ(4490+k*8.742f,1201+i*35));
   Lamp(t,V.left*k,true);
  }
  Debug.Log($"APRON equipment={n}");
 }
}
