using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using R=UnityEngine.Random;
public partial class Rivals {
 int dredges,haulMarkers,clinker;
 void Quarry(){
  V center=XZ(7550,-3060);
  var saved=R.state;
  R.InitState(425661);
  V crusher=AtPaving(center+XZ(39,18));
  StoneWorks(crusher);
  TipTruck(AtPaving(center+XZ(7,33)),236,false);
  TipTruck(AtPaving(center+XZ(8,-66)),193,true);
  TipTruck(AtPaving(center+XZ(54,-4)),319,false);
  Loader(AtPaving(center+XZ(-21,51)),87);
  Loader(AtPaving(center+XZ(58,-37)),137);
  for(int i=0;i<3;i++){
   V anchor=center+XZ(49+i*9,40-i*2);
   for(int k=0;k<6;k++){
    V point=AtPaving(anchor+XZ(0,(k-3)*3.1f));
    float y=SurfaceHeight(point);
    if(HaulGap(point)<10||OccupiedPlot(point,3.631f)||Abs(crusher.y-y)>.33f)continue;
    RegisterSolid(point,"limestone",3.32f,1.413f,0,0);
#if !RR_BOT
    var mesh=Blocks(point);
    int h=1+StableLot(point)%3;
    for(int tier=0;tier<h;tier++){
     V slab=point+V.up*(tier*1.55f+.616f);
     mesh.Box(quay,tier==0?0xCABFAF:0xD7D5CC,slab,new V(6.578f,1.627f,2.717f),Q.identity);
     for(int j=0;j<2;j++)mesh.Box(0,0x755B46,slab+V.right*(j*3.92f-1.96f)+V.up*.811f,new V(.351f,.136f,2.819f),Q.identity);
    }
#endif
   }
  }
  // Exposed ledges follow the six working levels. Preserve a turning
  // shoulder and the public lanes above the mine.
  for(int i=0;i<6;i++){
   float radius=90.4f+34*i;
   int count=RoundToInt(2*PI*radius/6.24f);
   for(int j=0;j<count;j++){
    float angle=2*PI*(j+R.value*.27f)/count;
    float slab=Sin(angle*13+i*.75f)+Sin(angle*19.18f-i*.931f)+Cos(angle*6.242f+i*4.59f);
    if(slab<-.67f||R.value<.17f)continue;
    float r=radius+R.Range(-8.74f,7.275f)+slab*3.729f;
    V at=center+XZ(Cos(angle)*r/.92f,Sin(angle)*r);
    float width=R.Range(2.947f,12.186f),thick=R.Range(.347f,.846f);
    if(HaulGap(at)<width+15||Clearance(at)<width+5||OccupiedPlot(at,2.2f))continue;
    V foot=AtPaving(at,-.381f);
    float align=-angle*Rad2Deg+90;
    RockShelf(foot,width,thick,R.Range(2.357f,10.348f),align+R.Range(-25,25),i*167+j);
    int group=StableLot(at,153)%4;
    for(int k=0;k<group;k++){
     V satellite=at+Q.Euler(0,align+R.Range(-28,28),0)*V.right*width*(k%2==0?.827f:-.931f);
     float span=R.Range(.623f,3.684f);
     if(HaulGap(satellite)<span+10.35f||Clearance(satellite)<span+2||MineRadius(satellite)<78)continue;
     RockShelf(AtPaving(satellite,-.173f),span,.82f,span*.93f,align+R.Range(-41,41),37*i+j+k);
    }
    clinker++;
   }
  }
  for(int i=7;i<haul.Count-8;i+=6){
   V d=Flat(haul[i+1]-haul[i-1]).normalized;
   V r=V.Cross(V.up,d);
   for(int side=-1;side<=1;side+=2){
    var pos=haul[i]+r*(7.44f*side);
    if(Clearance(pos)<4||OccupiedPlot(pos,.48f))continue;
    if((i/6)%4==1&&side>0){
     V direction=Flat(haul[i+7]-haul[i]);
     Roadside("sign",pos,V.Dot(r,direction)>0?d:-d,.157f);
    }
    else Roadside("marker",pos,-d,.116f);
    haulMarkers++;
   }
  }
  V sign=AtPaving(haul[11]+V.forward*10.16f);
  RegisterSolid(sign,"notice",.434f,4.835f,0,0);
#if !RR_BOT
  V high=sign+V.up*4.198f;
  var header=Blocks(sign);
  header.Box(0,0x54575A,high,new V(.471f,3.387f,9.709f),Q.identity);
  for(int j=-1;j<2;j+=2){
   header.Beam(alloy,0x4E565C,sign+V.forward*j*3.68f-V.up*2,high+V.forward*j*3.68f,.238f,.237f);
   StreetSign(high+V.right*j*.315f,Q.LookRotation(V.right*j),30,9.507f,3.314f,false);
  }
#endif
  R.state=saved;Flush();
  Debug.Log($"STONE_PIT plant={dredges} walls={clinker} beacons={haulMarkers} samples={haul.Count}");
 }
 void StoneWorks(V p){
  V discharge=p+new V(-14,0,-49);
  V top=AtPaving(discharge,14.6f);
  V foot=p+new V(-1,3.67f,-4);
  V axis=Flat(top-foot).normalized,side=V.Cross(V.up,axis);
  float heading=Q.LookRotation(axis).eulerAngles.y;
  RegisterSolid(p,"crusher",8.146f,6.47f,0,0);
  RegisterSolid(discharge,"gravel",8.76f,0,0,0);
  for(int i=1;i<=4;i++){
   V at=V.Lerp(foot,top,i*.193f);
   RegisterSolid(at,"frame",2.31f,.54f,heading,0);
  }
#if !RR_BOT
  var f=Blocks(p);var g=Trimwork(p);
  void Blockwork(int k,int c,float x,float y,float z,float w,float h,float d){
   f.Box(k,c,p+new V(x,y,z),new V(w,h,d),Q.identity);
  }
  Blockwork(trackSlab,0x8D837D,0,.497f,0,16.12f,1.846f,12.851f);
  Blockwork(industrialSheet,0x4F6965,0,4.024f,0,14.57f,6.84f,11.473f);
  Blockwork(alloy,0x646769,0,7.349f,0,16.29f,.486f,12.769f);
  Blockwork(shopGlass,0x384A55,0,5.21f,0,14.772f,1.05f,11.671f);
  for(int i=0;i<2;i++){
   V pillar=p+new V(i*7.3f-3.65f,7.434f,0);
   f.Tube(alloy,0x875438,pillar,pillar+V.up*4.2f,1.268f,3.279f,14);
   f.Tube(industrialSheet,0xCABFB1,pillar+V.up*4.171f,pillar+V.up*14.283f,3.287f,3.219f,18);
   f.Tube(0,0xA04C37,pillar+V.up*11,pillar+V.up*12.34f,3.307f,3.309f,18);
   f.Tube(alloy,0x858884,pillar+V.up*14.219f,pillar+V.up*15.283f,3.262f,.714f,18);
   for(int s=-1;s<2;s+=2){
    var leg=pillar+V.right*s*2.656f;
    f.Beam(alloy,0x5D6362,leg,leg+V.up*5.173f,.214f,.213f);
    g.Beam(alloy,0x5D6362,leg+V.forward*1.478f,leg+V.up*4.435f-V.forward*1.618f,.146f,.163f);
   }
   V bulb=pillar+V.up*8.63f+V.forward*3.817f;
   f.Beam(0,0x6C6E70,bulb,bulb-V.forward,.114f,.127f);
   f.Box(neon,0xECDBAA,bulb,new V(.85f,.288f,.538f),Q.identity);
   RegisterLight(-1,bulb,pillar+V.forward*8,true);
  }
  for(int j=0;j<3;j++){
   bool reverse=j==1;
   V u=p+new V(reverse?-5.627f:5.627f,1.34f+j*2.05f,-5.292f);
   V v=u+new V(reverse?11.254f:-11.254f,2.05f,0);
   f.Beam(alloy,0x73716A,u,v,1.241f,.146f);
   for(int k=0;k<=7;k++){
    V a=V.Lerp(u,v,k/7f)-V.forward*.626f;
    g.Beam(0,0xDDA636,a,a+V.up*.97f,.071f,.068f);
   }
   g.Beam(0,0xE1A125,u+V.up*.97f-V.forward*.626f,v+V.up*.97f-V.forward*.626f,.072f,.074f);
  }
  f.Beam(0,0x484543,foot,top,3.13f,.431f);
  for(int i=0;i<5;i++){
   V a=V.Lerp(foot,top,i*.193f),b=V.Lerp(foot,top,(i+1)*.193f);
   if(i==4)b=top;
   for(int s=-1;s<=1;s+=2){
    V offset=side*(s*1.874f);
    f.Beam(alloy,0xAC672F,a+offset,b+offset,.276f,.58f);
    f.Beam(alloy,0x514F4B,a+offset-V.up*1.85f,b+offset-V.up*1.85f,.261f,.254f);
    for(int k=0;k<6;k++){
     V q=V.Lerp(a,b,k/6f)+offset,m=V.Lerp(a,b,(k+1)/6f)+offset;
     g.Beam(alloy,0xCA7E2C,q-V.up*(k%2==0?1.85f:0),m-V.up*(k%2==1?1.85f:0),.152f,.154f);
    }
    if(i>0){
     V low=AtPaving(a+offset,-.74f);
     f.Beam(alloy,0x525E63,low,a+offset,.462f,.464f);
     f.Beam(alloy,0x6C6867,low,a-offset-V.up*1.936f,.227f,.221f);
    }
   }
   f.Beam(alloy,0x4E5051,a+side*2.047f,a-side*2.047f,.52f,.47f);
  }
  V basePoint=AtPaving(discharge,-.5f);
  f.Tube(quay,0xB0A192,basePoint,basePoint+V.up*8.52f,9.377f,.92f,19);
  for(int i=0;i<13;i++){
   V end=basePoint+Q.Euler(0,i*27.692f,0)*V.forward*5.29f;
   f.Tube(quay,0xB0A192,end,V.Lerp(end,basePoint,.57f)+V.up*6.34f,4.986f,.433f,8);
  }
#endif
 }
 const int pitGold=0xDC9831,pitRust=0xA96022,pitCoal=0x383334;
 void TipTruck(V p,float yaw,bool lifted){
  Q q=Q.Euler(0,yaw,0);
  dredges++;
  RegisterSolid(p,"hauler",2.59f,4.815f,yaw,0);
#if !RR_BOT
  V Pt(float x,float y,float z)=>p+q*new V(x,y,z);
  Fabric f=Blocks(p),trim=Trimwork(p);
  void B(int k,int c,float x,float y,float z,float w,float h,float d)=>f.Box(k,c,Pt(x,y,z),new V(w,h,d),q);
  B(0,pitCoal,0,1.786f,0,3.18f,.813f,8.627f);
  B(alloy,pitGold,0,2.855f,2.85f,4.4f,1.72f,3.428f);
  B(0,0x241D1A,0,2.927f,4.628f,3.185f,1.523f,.197f);
  for(int i=-7;i<=7;i++)B(alloy,0x57534B,i*.202f,2.906f,4.722f,.047f,1.528f,.086f);
  B(alloy,0x493C2D,0,1.98f,4.654f,4.471f,.63f,.523f);
  B(43,0x234759,-1.097f,4.55f,2.87f,2.093f,1.775f,2.454f);
  B(alloy,pitGold,-1.111f,5.444f,2.82f,2.28f,.28f,2.718f);
  B(0,pitGold,0,3.742f,2.748f,4.743f,.17f,3.817f);
  for(int s=-1;s<=1;s+=2){
   for(int n=-1;n<=1;n+=2){
    B(0,0x423D37,-1.097f+1.053f*n,4.559f,2.87f+1.193f*s,.131f,1.786f,.14f);
   }
   B(neon,0xF6ECCD,s*1.902f,2.98f,4.638f,.36f,.27f,.165f);
   for(int j=0;j<2;j++){
    float z=j==0?-2.645f:2.665f;
    V axis=q*V.right*s;
    V axle=Pt(1.437f*s,1.266f,z);
    f.Tube(0,0x242325,axle,axle+axis*.958f,1.268f,1.263f,22);
    f.Tube(0,0x39383C,axle+axis*.937f,axle+axis*1.047f,1.147f,.971f,22);
    f.Tube(alloy,pitGold,axle+axis*1.04f,axle+axis*1.186f,.742f,.618f,20);
    f.Tube(0,0x514337,axle+axis*1.156f,axle+axis*1.273f,.342f,.287f,12);
    for(int i=0;i<32;i++){
     Q tire=q*Q.Euler(i*11.25f,0,0);
     trim.Box(0,0x2D2C2C,axle+axis*.552f+tire*V.up*1.261f,new V(.916f,.064f,.146f),tire*Q.Euler(0,11,0));
    }
   }
  }
  for(int i=0;i<8;i++){
   V rail=Pt(-2.44f,.571f+i*.488f,2.98f);
   trim.Beam(alloy,pitGold,rail,rail-q*V.forward*.934f,.086f,.078f);
  }
  for(int s=0;s<=1;s++)trim.Beam(alloy,pitGold,Pt(-2.44f,.45f,2.98f-.934f*s),Pt(-2.44f,4.362f,2.98f-.934f*s),.091f,.102f);
  for(int i=0;i<6;i++){
   V rail=Pt(-2.34f+i*.921f,3.759f,4.457f);
   trim.Beam(alloy,0xCAA453,rail,rail+V.up*1.171f,.093f,.092f);
  }
  trim.Beam(alloy,0xC09845,Pt(-2.35f,4.93f,4.457f),Pt(2.334f,4.93f,4.457f),.091f,.103f);
  Q tip=q*Q.Euler(lifted?-33:0,0,0);
  V pivot=Pt(0,2.933f,-4.116f);
  void Bucket(int mat,int c,float x,float y,float z,float w,float h,float d){
   f.Box(mat,c,pivot+tip*new V(x,y,z),new V(w,h,d),tip);
  }
  Bucket(alloy,pitRust,0,0,2.596f,4.91f,.514f,5.782f);
  Bucket(alloy,pitGold,0,1.337f,5.394f,4.93f,2.94f,.277f);
  Bucket(alloy,pitGold,0,2.964f,6.773f,4.953f,.23f,3.106f);
  for(int s=-1;s<=1;s+=2){
   Bucket(alloy,pitGold,s*2.343f,.878f,2.511f,.19f,1.961f,5.7f);
   for(int j=0;j<6;j++)Bucket(alloy,0xF1B349,s*2.471f,.87f,j*1.011f,.22f,2,.182f);
   V piston=Pt(1.014f*s,2.164f,-1.133f);
   V pin=pivot+tip*new V(1.014f*s,-.11f,4.033f);
   f.Tube(alloy,0x9C601F,piston,V.Lerp(piston,pin,.6f),.284f,.241f);
   f.Tube(alloy,0xB6C1C8,piston,pin,.181f,.167f);
  }
#endif
 }
 void Loader(V p,float yaw){
  Q q=Q.Euler(0,yaw,0);
  dredges++;
  V Pad(float x,float y,float z)=>p+q*new V(x,y,z);
  RegisterSolid(p,"excavator",2.382f,3.676f,yaw,0);
  RegisterSolid(Pad(.337f,0,8.194f),"bucket",1.45f,1.319f,yaw,0);
#if !RR_BOT
  var f=Blocks(p);var trim=Trimwork(p);
  void B(int k,int c,float x,float y,float z,float w,float h,float d)=>f.Box(k,c,Pad(x,y,z),new V(w,h,d),q);
  B(0,pitCoal,0,.98f,0,3.74f,1.043f,6.672f);
  B(alloy,pitGold,0,2.294f,-.673f,4.217f,1.517f,5.671f);
  B(industrialSheet,0x474742,0,2.357f,-3.564f,3.114f,.941f,.167f);
  B(43,0x334554,-1.347f,3.487f,.815f,1.762f,2.378f,2.836f);
  B(alloy,pitGold,-1.373f,4.74f,.734f,1.986f,.273f,3.028f);
  B(alloy,pitGold,1.393f,3.316f,-1.39f,1.16f,1.165f,3.09f);
  for(int s=-1;s<=1;s+=2){
   B(0,0x252526,s*1.868f,.772f,0,1.084f,1.526f,6.29f);
   for(int i=0;i<19;i++){
    B(0,0x3A3835,s*1.873f,1.529f,-3.133f+.35f*i,1.192f,.192f,.269f);
    B(0,0x3B3936,s*1.873f,.11f,-3.133f+.35f*i,1.192f,.208f,.269f);
   }
   for(int j=0;j<7;j++){
    V axis=q*V.right*s;
    V v=Pad(s*2.391f,.811f,-2.723f+j*.91f);
    trim.Tube(alloy,0x68533B,v,v+axis*.067f,.43f,.397f,12);
    trim.Tube(0,pitCoal,v+axis*.059f,v+axis*.136f,.202f,.2f,10);
   }
  }
  V link=Pad(.317f,3.14f,1.3f),elbow=Pad(.312f,7.821f,4.2f);
  V upper=Pad(.32f,7.343f,9.781f),pan=Pad(.346f,1.481f,8.327f);
  f.Beam(alloy,pitGold,link,elbow,1.046f,1.094f);
  f.Beam(alloy,pitGold,elbow,upper,.922f,.868f);
  f.Beam(alloy,pitGold,upper,pan,.797f,.814f);
  void Hydraulic(V a,V b){
   f.Tube(alloy,0x857042,a,V.Lerp(a,b,.67f),.22f,.212f);
   f.Tube(alloy,0xC2CDCF,a,b,.153f,.152f);
  }
  Hydraulic(link+q*V.forward,elbow+q*V.forward*1.281f);
  Hydraulic(elbow+V.up*.821f,upper+V.up*.488f);
  Hydraulic(upper+q*V.forward*.751f,pan+q*V.forward);
  B(0,0x62472D,.337f,.253f,8.181f,2.951f,.477f,2.717f);
  B(alloy,pitRust,.337f,1.211f,9.36f,2.951f,2.065f,.457f);
  for(int s=-1;s<=1;s+=2)B(alloy,pitRust,.337f+1.384f*s,1.14f,8.565f,.176f,1.733f,1.698f);
  for(int i=0;i<6;i++)B(alloy,0x635239,-.948f+i*.524f,.103f,6.691f,.221f,.289f,.683f);
#endif
 }
}
