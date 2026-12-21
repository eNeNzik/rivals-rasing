using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals{
 void PitDecor(){
  for(int j=0;j<4;j++){
   Q q=Q.Euler(0,90*j,0);
   V P(float x,float y,float z)=>q*new V(x,y,z);
   void B(string m,float x,float y,float z,float w,float h,float d)=>Part(m,P(x,y,z),new V(w,h,d),90*j);
   string accent=j%2==0?"FA5B32/light":"40DAFF/light";
   B("0D1926",.05f,2.7f,10.18f,2.23f,3.46f,.18f);
   for(int k=-7;k<=7;k++)B("25374A",.04f,2.71f+k*.196f,10.06f,2.21f,.067f,.08f);
   for(int k=-1;k<=1;k++)Rod(k>0?"F9FCFC/light":accent,P(k*.45f-.26f,2.23f,9.97f),P(k*.45f+.37f,3.31f,9.97f),.237f,cube);
   for(int k=-1;k<=1;k+=2){
    B(accent,k*1.03f,2.66f,10,.042f,3.32f,.057f);
    B("A7B2BA/car",k*7,3.52f,6.66f,.53f,1.18f,.25f);
    B("252930",k*7,3.52f,6.5f,.48f,1.13f,.07f);
    B("FFF3D9/light",k*7,3.52f,6.45f,.185f,.87f,.048f);
    B(accent,k*3.89f,.021f,0,.044f,.012f,7.78f);
    B("D54A1B",k*4.06f,.016f,0,.072f,.015f,7.87f);
   }
   for(int k=0;k<3;k++){
    float x=7.12f+.83f*k;
    Part(k==1?"235D7B/car":"AC3524/car",P(x,.508f,8.87f),new V(.71f,1,.71f),0,pipe);
    foreach(float y in new[]{.08f,.32f,.71f,.987f})Part("8C969F/car",P(x,y,8.87f),new V(.736f,.042f,.736f),0,pipe);
    B("E8E4DB",x,.55f,8.516f,.31f,.2f,.017f);
    B("26343F",x,.59f,8.503f,.23f,.032f,.01f);
   }
   for(int k=0;k<9;k++){
    float x=-6.04f+k*.21f;
    float height=k%3==1?.31f:.213f;
    Part(k%3==1?"E3A333/car":k%3==0?"247B8B/car":"CC4124/car",P(x,1.45f+height*.5f,10.12f),new V(.144f,height,.144f),0,pipe);
    B("DBDFDB",x,1.54f,10.05f,.112f,.077f,.021f);
    Part("282B2E",P(x,1.46f+height,10.12f),new V(.103f,.054f,.103f),0,pipe);
   }
   for(int k=0;k<3;k++){
    float x=1.97f+2.03f*k;
    for(int h=0;h<4;h++){
     B(k==1?accent:"D3E7EF/light",x-.6f+.34f*h,3.13f,11.1f,.236f,.024f,.025f);
     B("6D899A",x-.54f+.306f*h,2.31f,11.1f,.24f,.018f,.027f);
    }
   }
   B("1A2A39",-7.82f,1.31f,8.57f,1.6f,2.64f,1.21f);
   for(int k=0;k<4;k++){
    B("D2D5C7",-7.82f,.29f+k*.57f,7.92f,1.6f,.047f,.09f);
    for(int i=0;i<2;i++){
     B(k%2==0?"956539":"BC8952",-8.2f+i*.75f,.563f+k*.57f,7.97f,.67f,.46f,.74f);
     B("F6D098",-8.2f+i*.75f,.563f+k*.57f,7.59f,.113f,.46f,.012f);
    }
   }
   for(int h=0;h<3;h++)for(int k=0;k<24;k++){
    V Reel(int i)=>P(-7+.386f*Cos(i*PI/12),2.18f+.386f*Sin(i*PI/12),6.58f-h*.049f);
    Rod(h==1?"182834":"E7671B",Reel(k),Reel(k+1),.057f);
   }
   Rod("F87324",P(-6.65f,2.2f,6.49f),P(-6.79f,.65f,6.47f),.046f);
   for(int k=-4;k<=4;k++){
    B("586777",k*.83f,.023f,4.6f,.802f,.018f,.24f);
    for(int s=-5;s<=5;s++)B("171E25",k*.83f+s*.071f,.037f,4.6f,.026f,.01f,.176f);
   }
  }
 }
}
