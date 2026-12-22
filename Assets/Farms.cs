using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals{
 bool PowerPlant(V at)=>Abs(at.x-4700)<754&&Abs(at.z-1025)<311||Abs(at.x-7550)<486&&Abs(at.z+3060)<451;
 bool RuralLot(V at,Q q,float w,float d,out float y){
  y=0;
  if(PowerPlant(at)||!FarmAccess(at,9)||Ploughed(at,2))return false;
  for(int i=-2;i<=2;i++)for(int k=-2;k<=2;k++)
   if(Ploughed(at+q*new V(i*w*.25f,0,k*d*.25f),2))return false;
  return SurveyPlot(at,q,w,d,2.871f,out y);
 }
 void Steadings(){
  int[] regions={127,130,132,133,134,136,137,155,157,163,166,169,172,173,174,175,176,190,191,192,193,197,199,200};
  foreach(int id in regions){
   var road=routes[id];
   int seed=StableLot(road.path[15],50);
   float dist=Extent(road),baseAt=dist*(.27f+seed%31*.015f);
   for(int i=0;i<54;i++){
    float s=baseAt+(i%2==0?1:-1)*(i/2)*27.41f;
    if(s<78||s>dist-73)continue;
    V p=StreetAt(road,s,1,out V dir,out _);
    V front=V.Cross(dir,V.up)*((seed+i/3)%2==0?1:-1);
    V site=p-front*(road.width+26.76f);
    if(!RuralLot(site,Q.LookRotation(front),23.21f,14.42f,out float y))continue;
    bool gate=true;
    for(float off=9;off<25;off+=2){
     V test=site+front*off;
     if(Ploughed(test,3)||OccupiedPlot(test,3.1f)||WaterMargin(test)||Abs(Height(test.x,test.z)-y)>3.41f){gate=false;break;}
    }
    if(!gate)continue;
    site.y=y;
    Granary(site,front,id,road.width);
    break;
   }
  }
 }
 void Granary(V p,V f,int id,float verge){
  var q=Q.LookRotation(f);V side=q*V.right;
  float yaw=q.eulerAngles.y;
  bool milk=id%2==0;
  livestockBarns++;
  dairy.Add(p);
  int c=milk?0xA44E36:0xBD9256,wood=0x6D4831,tile=milk?0x536471:0x984531;
  RegisterSolid(p,"barn",11.695f,7.234f,yaw,0);
  V Pt(float x,float y,float z)=>p+q*new V(x,y,z);
  Driveway(Pt(0,0,6.8f),p+f*(26.236f+.04f*verge),5.918f,parkFloor,0xAB9785);
#if !RR_BOT
  var m=Blocks(p);var detail=Trimwork(p);
  void B(int mat,int color,float x,float y,float z,float w,float h,float d)=>m.Box(mat,color,Pt(x,y,z),new V(w,h,d),q);
  B(quay,0xCCC2A9,0,-1.191f,0,23.42f,3.47f,14.578f);
  B(1,c,0,2.998f,0,23.179f,5.671f,14.314f);
  B(industrialSheet,0x48433A,0,2.296f,7.209f,7.15f,4.529f,.149f);
  for(int s=-1;s<=1;s+=2){
   for(int k=-7;k<=7;k++)B(0,wood,k*1.585f,3.072f,7.212f*s,.13f,5.8f,.108f);
   V e=Pt(12.17f,5.714f,7.77f*s);
   V h=Pt(12.17f,8.416f,0);
   V u=Pt(-12.17f,5.714f,7.77f*s);
   V v=Pt(-12.17f,8.416f,0);
   m.Quad(tileRoof,tile,s>0?e:u,s>0?h:v,s>0?u:e,s>0?v:h,24.3f,8.47f);
   m.Beam(alloy,0x52575A,u,e,.195f,.248f);
   V ridge=Pt(11.52f*s,8.416f,0);
   V a=Pt(11.52f*s,5.797f,-7.256f*s),b=Pt(11.52f*s,5.797f,7.256f*s);
   m.Quad(lime,c,a,ridge,b,ridge,14.54f,2.758f,0,true);
   m.Beam(0,wood,ridge,a,.201f,.183f);
   m.Beam(0,wood,ridge,b,.202f,.171f);
   B(alloy,0xF2E3CD,0,5.561f,7.297f*s,23.54f,.309f,.15f);
   B(0,wood,s*1.791f,2.285f,7.338f,3.462f,4.397f,.174f);
   m.Beam(0,0xE7DEC5,Pt(3.457f*s,.128f,7.465f),Pt(.087f*s,4.381f,7.465f),.193f,.181f);
   m.Beam(0,0xE7DEC5,Pt(.087f*s,.128f,7.465f),Pt(3.457f*s,4.381f,7.465f),.193f,.181f);
   for(int j=0;j<3;j++){
    float x=(5+j*2.411f)*s;
    B(0,0xEFE4C7,x,3.019f,7.314f,1.698f,1.521f,.176f);
    B(shopGlass,0x28434D,x,3.019f,7.414f,1.399f,1.285f,.091f);
    B(0,0xD3D4C1,x,3.042f,7.483f,.086f,1.243f,.043f);
    B(0,0xD1D2BF,x,3.018f,7.487f,1.365f,.079f,.04f);
   }
   for(int k=-5;k<=5;k++){
    detail.Box(0,wood,Pt(11.69f*s,2.978f,k*1.28f),new V(.17f,5.934f,.129f),q);
   }
  }
  B(0,0xFAEBCF,0,5.19f,7.483f,5.371f,1.147f,.1f);
  StreetSign(Pt(0,5.19f,7.55f),q,milk?29:28,5.275f,1.07f,false);
  B(tileRoof,tile,0,8.373f,0,24.513f,.216f,.245f);
  RegisterLight(-1,Pt(0,4.576f,7.8f),Pt(0,0,10.32f),true,true);
#endif
  for(int j=0;j<2;j++){
   var site=Pt(16.945f+j*7.542f,0,-1.613f);
   V pt=AtPaving(site,-.366f);
   if(Ploughed(site,4.273f)||!Vacant(site,3.736f)||PowerPlant(site))continue;
   silos++;
   RegisterSolid(pt,"silo",3.21f,0,0,0);
#if !RR_BOT
   V top=pt+V.up*(12.72f+j*2.707f);
   m.Tube(quay,0xCCC4AC,pt-V.up*1.629f,pt+V.up*.95f,3.424f,3.424f,22);
   m.Tube(industrialSheet,0xB6B7AC,pt,top,3.175f,3.175f,26);
   m.Tube(alloy,0xA9AFB1,top,top+V.up*2.016f,3.351f,.532f,26);
   m.Tube(alloy,0x404D51,top+V.up*1.85f,top+V.up*2.502f,.573f,.573f);
   for(int k=0;k<=8;k++){
    V band=V.Lerp(pt,top,k/8f);
    detail.Tube(0,0x506064,band,band+V.up*.088f,3.21f,3.21f,24,false);
   }
   for(int k=-1;k<=1;k+=2){
    V offset=f*3.276f+side*(k*.297f);
    m.Beam(alloy,0x596570,pt+offset,top+offset+V.up*.817f,.058f,.078f);
   }
   for(float y=1.142f;y<top.y-pt.y+.61f;y+=.363f){
    V step=pt+f*3.276f+V.up*y;
    detail.Beam(alloy,0x425565,step-side*.31f,step+side*.31f,.049f,.046f);
   }
#endif
  }
  V tractor=Pt(-7.138f,0,12.61f);
  if(!Ploughed(tractor,3.43f)&&Vacant(tractor,3.32f))Tractor(AtPaving(tractor),Q.Euler(0,yaw+24,0),id);
  V shed=Pt(-24.278f,0,0);
  if(RuralLot(shed,q,12.74f,10.17f,out _))Premises(shed,12.74f,10.17f,2,yaw,Form.Chalet);
  for(int s=-1;s<=1;s+=2){
   V start=Pt(4.537f*s,0,20.113f);
   if(!Ploughed(start,1.732f))Fence(start,start+side*(9.423f*s),2,1.227f);
  }
 }
 void Tractor(V p,Q q,int id){
  RegisterSolid(p,"tractor",1.135f,2.229f,q.eulerAngles.y,0);
#if !RR_BOT
  q=Q.FromToRotation(V.up,Up(p))*q;
  var m=Blocks(p);var trim=Trimwork(p);
  int accent=id%3==0?0xBA452E:0x447545,tire=0x252931,steel=0x373F45;
  V right=q*V.right;
  V Pt(float x,float y,float z)=>p+q*new V(x,y,z);
  void B(int mat,int color,float x,float y,float z,float w,float h,float d)=>m.Box(mat,color,Pt(x,y,z),new V(w,h,d),q);
  B(alloy,steel,0,.821f,0,1.374f,.63f,3.441f);
  B(alloy,accent,0,1.424f,.841f,1.187f,.787f,2.297f);
  B(industrialSheet,steel,0,1.369f,2.021f,.98f,.541f,.1f);
  B(alloy,0x586062,0,.814f,1.986f,.97f,.463f,.459f);
  B(shopGlass,0x496571,0,2.161f,-.77f,1.384f,1.421f,1.351f);
  B(alloy,accent,0,2.953f,-.741f,1.678f,.162f,1.712f);
  B(neon,0xE18430,-.49f,3.094f,-.806f,.152f,.187f,.157f);
  m.Tube(alloy,steel,Pt(.526f,1.648f,.249f),Pt(.526f,2.833f,.249f),.064f,.072f);
  for(int s=-1;s<=1;s+=2){
   B(shopGlass,0xFCF3EA,.431f*s,1.653f,2.043f,.193f,.133f,.063f);
   B(alloy,accent,s*.958f,1.652f,-1.13f,.586f,.086f,1.823f);
   B(0,0xBA322B,s*.898f,1.556f,-2.016f,.268f,.136f,.066f);
   for(int j=0;j<2;j++){
    B(alloy,steel,s*.699f,2.194f,-.12f-j*1.37f,.078f,1.559f,.092f);
    float rad=j==0?.785f:.509f;
    V hub=Pt(.915f*s,rad-.036f,j==0?-1.147f:1.255f),edge=hub+right*s*.266f;
    m.Tube(0,tire,hub-right*.223f,hub+right*.226f,rad,rad,20);
    m.Tube(alloy,0xD2AD61,edge-right*s*.1f,edge,rad*.527f,rad*.516f,18);
    m.Tube(alloy,steel,edge,edge+right*s*.076f,.121f,.123f);
    for(int k=0;k<19;k++){
     var spin=q*Q.Euler(k*360/19,0,0);
     trim.Box(0,0x303236,hub+spin*V.up*rad,new V(.475f,.075f,.08f),spin*Q.Euler(0,21*s,0));
    }
   }
  }
#endif
 }
}
