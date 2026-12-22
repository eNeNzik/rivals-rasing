using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals{
 int guards,pennants,rockPools;
 void Strand(){
  // Resort fronts flank the passenger piers. Leave the deltas, the
  // cargo terminals and the longest stretches of sand undeveloped.
  int[] colors={0xCA402B,0x149585,0xE89623,0x3478AE,0xB74E3C,0x12798D};
  void StrandFront(int index,float z,int rows){
   int paint=colors[index%colors.Length];
   int other=colors[(index+3)%colors.Length];
   Cabana(XZ(Shore(z)+33,z),90,paint.ToString("X6"));
   if(rows>5)WatchTower(XZ(Shore(z-9)+27,z-9),paint);
   if(rows>4){
    BeachMast(XZ(Shore(z+3)+28,z+3),index%2==1?0xECB72A:0x30906C,1);
    BeachMast(XZ(Shore(z+8)+28,z+8),paint,0);
   }
   for(int j=-rows;j<=rows;j++){
    int k=Abs(index*31+j*13);
    float s=z+6.18f*j;
    if(Abs(j)>0){
     float d=11.89f+1.821f*Sin(s*.1873f+index);
     BeachSet(XZ(Shore(s)+d,s),j>0?paint:other,k);
     if(rows>=6&&j%3!=1){
      float u=s+2.49f;
      BeachSet(XZ(Shore(u)+d+5.06f,u),j<0?paint:other,k+11);
     }
    }
    if(Abs(j)>2&&k%2==1)Hammock(XZ(Shore(s)+21.39f,s),75+11*Sin(k));
    if(Abs(j)>1&&j%2==0)Palm(XZ(Shore(s)+25+1.87f*Sin(j),s),7.99f+Sin(j*31+index),j*81);
    if(Abs(j)>1&&j%2==1)Palm(XZ(Shore(s)+32+1.87f*Sin(j+1),s),7.34f+Sin(j*11+index),j*97);
   }
   for(int j=0;j<5;j++){
    float s=z+(rows*6.18f+6+4.76f*j)*(index%2==0?-1:1);
    Palm(XZ(Shore(s)+22+7.6f*Sin(j+3),s),7.45f+2.07f*Sin(index+j),j*123);
   }
   for(int j=-rows;j<=rows;j++){
    float s=z+j*6.8f;
    Part(j%2==0?"F0682D":"FFF0D1",XZ(Shore(s)-16,s)-V.up*.47f,new V(.219f,.365f,.219f),0,broad);
   }
  }
  int n=0;
  foreach(var pier in wharves){
   if(!pier.resort)continue;
   StrandFront(n++,pier.z-88,n%2==0?8:6);
   StrandFront(n++,pier.z+96,n%2==0?4:7);
   for(int j=0;j<6;j++){
    for(int side=-1;side<=1;side+=2){
     float u=pier.z+(pier.half+3.92f)*side;
     Palm(XZ(pier.entry+4.89f+7.68f*j,u),7.6f+Cos(j*8),239+j*71);
    }
   }
  }
  foreach(int z in new[]{21,-218,-748,-1036,-1546,726,966,1462,5590+171,-5510})StrandFront(n++,z,n%3==0?6:4);
  // Dune rocks are grouped into short reefs and rock pools well away
  // from recreation areas. Each protruding stone has its own outline.
  foreach(int center in new[]{-9450,-8341,-7587,-6328,-5828,-4678,-4038,-2751,-2230,-1746,516,1868,2786,3635,4950,6097,6975,7157,8161,9461}){
   for(int j=-17;j<=17;j++){
    float z=center+j*2.89f+Sin(j*415+center);
    float d=4.55f+Sin(j*.315f+center)*6.243f+4.315f*Sin(93.14f*j);
    V p=XZ(Shore(z)+d,z);
    float radius=1.647f+1.162f*Cos(center*.911f-j*37);
    if(!Vacant(p,radius*1.08f)||HarbourLimit(p,13))continue;
    float rim=d<2?.787f:.437f;
    p=Ground(p,-radius*.099f);
    Part(j%3==1?"736E61/Stone":j%3==2?"827C6E/Stone":"99927E/Stone",p,new V(radius,radius*rim,radius),j*37+center,stone);
    Block(p,"rock",radius*.86f);
    rockPools++;
    if(d>5&&j%3==0)Palm(XZ(Shore(z)+14+d,z),6.5f+Sin(j*31),178+j*71);
   }
  }
  Debug.Log($"RIVIERA parasols={shadesAtSea} palms={palms} watches={guards} flags={pennants} rocks={rockPools}");
 }
 void BeachMast(V p,int color,int style){
  if(!Vacant(p,.512f))return;
  p=AtPaving(p);
  Block(p,"mast",.162f);
  pennants++;
#if !RR_BOT
  var b=Blocks(p);
  var top=p+V.up*6.932f;
  b.Tube(alloy,0xC6C8BE,p-V.up*.2f,top,.062f,.031f,10);
  b.Tube(0,0xD6CBA5,p, p+V.up*.173f,.218f,.163f,10);
  b.Tube(alloy,0xA6945E,top,top+V.up*.115f,.071f,.046f,9);
  ShorePennant(b,top-V.up*.197f,color,style,2.2f,1.33f);
#endif
 }
#if !RR_BOT
 void ShorePennant(Fabric b,V origin,int tint,int style,float width,float height){
  int n=11;
  V Banner(float x,float y)=>origin+new V(x*width,-y*height-x*.24f+.089f*Sin(5.17f*x),.184f*Sin(x*8.275f));
  for(int k=0;k<n;k++)for(int j=0;j<3;j++){
   float a=k/(float)n,c=(k+1f)/n,bottom=(1+j)/3f,top=j/3f;
   int color=(style==1&&j==1||style==2&&k<3)?0xECEADE:tint;
   V v=Banner(a,top),w=Banner(a,bottom),s=Banner(c,top),t=Banner(c,bottom);
   b.Quad(46,color,v,w,s,t,1,1,a,false,c);
   b.Quad(46,color,w,v,t,s,1,1,a,false,c);
  }
 }
#endif
 void WatchTower(V at,int color){
  if(!Vacant(at,3.7f)||HarbourLimit(at,5))return;
  V q=AtPaving(at);
  RegisterSolid(q,"guard",1.92f,1.836f,0,0);
  RegisterSolid(q+XZ(1.161f,2.416f),"stair",.483f,.595f,0,0);
  guards++;
#if !RR_BOT
  var b=Blocks(q);
  var d=Trimwork(q);
  const int wood=0x937050,cream=0xF1E9D8,red=0xA72B22;
  V At(float x,float y,float z)=>q+new V(x,y,z);
  void Box(int type,int c,float x,float y,float z,float w,float h,float l)=>
   b.Box(type,c,At(x,y,z),new V(w,h,l),Q.identity);
  for(int s=-1;s<=1;s+=2){
   for(int j=-1;j<=1;j+=2){
    V foot=At(s*1.415f,-.5f,j*1.521f);
    b.Beam(0,wood,foot,At(s*1.262f,2.199f,j*1.417f),.185f,.184f);
    b.Beam(0,wood,At(s*1.293f,.116f,j*1.428f),At(s*1.272f,2.159f,-j*1.388f),.126f,.133f);
   }
   b.Beam(0,cream,At(1.161f+s*.411f,-.112f,2.921f),At(1.161f+s*.411f,2.617f,1.708f),.119f,.151f);
   for(int j=0;j<=6;j++){
    float x=-1.871f+.299f*j;
    V p=At(x,2.216f,s*1.715f);
    d.Beam(0,cream,p,p+V.up*.879f,.067f,.078f);
   }
   b.Beam(0,cream,At(-1.875f,3.09f,s*1.715f),At(-.034f,3.09f,s*1.715f),.113f,.122f);
  }
  // Stair giving access on the shore-facing side.
  for(int k=0;k<9;k++){
   V p=At(1.168f,.146f+.245f*k,2.826f-.112f*k);
   b.Box(0,wood,p,new V(.898f,.062f,.263f),Q.identity);
  }
  Box(0,wood,0,2.136f,0,3.96f,.202f,3.678f);
  Box(lime,color,.368f,2.757f,0,2.787f,1.04f,2.768f);
  Box(shopGlass,0x226278,.368f,3.747f,0,2.736f,.983f,2.74f);
  for(int j=-2;j<=2;j++){
   Box(0,cream,-1.032f,3.731f,j*.677f,.086f,1.177f,.075f);
   for(int s=-1;s<=1;s+=2)Box(0,cream,.37f+j*.678f,3.74f,s*1.379f,.073f,1.117f,.07f);
  }
  Box(0,cream,.185f,4.3f,0,3.722f,.16f,3.443f);
  Box(industrialSheet,color,.185f,4.412f,0,3.762f,.089f,3.487f);
  Box(0,cream,-1.875f,2.857f,0,.082f,.713f,3.427f);
  Lettering(d,At(-1.925f,2.871f,0),V.left,"SALVATAGGIO",.321f,0,red);
  V mast=At(1,4.199f,-.88f);
  b.Tube(alloy,0xBFC4BE,mast,mast+V.up*2.84f,.043f,.031f);
  ShorePennant(b,mast+V.up*2.765f,0xE8BC33,0,1.645f,1.015f);
  pennants++;
  // Ring with four broad reflecting tapes.
  for(int k=0;k<24;k++){
   V Ring(int i)=>At(-1.936f,2.677f+.361f*Sin(i*PI/12),1.471f+.361f*Cos(i*PI/12));
   d.Tube(0,k%6<2?cream:0xD74E2F,Ring(k),Ring(k+1),.074f,.074f,6,false);
  }
#endif
 }
}