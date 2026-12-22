using UnityEngine;
using V=UnityEngine.Vector3;
using U=UnityEngine.Vector2;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 static float Shore(float z)=>-1204+13*Sin(z*.013f)+12*Sin(z*.0064f+2)+4.7f*Sin(z*.037f)+1.6f*Sin(z*.078f);
 static float Dune(float x,float z){
  float edge=Shore(z),d=x-edge;
  if(d<0)return -.39f+d*.088f-.00062f*d*d;
  float dry=-.39f+d*.088f-.00056f*d*d;
  return Lerp(dry+.067f*Sin(z*.61f+x*.39f)*SmoothStep(0,1,d/21),2.2f,SmoothStep(0,1,d/(-1135-edge)));
 }
 void Swell(){
#if !RR_BOT
  Material water=new Material(Resources.Load<Shader>("Surf"));water.mainTexture=Resources.Load<Texture2D>("Water");
  Shader.SetGlobalVector("_SunDir",-sun.transform.forward);
  for(int tile=-25;tile<25;tile++){
   const int n=57,m=167;
   V[] v=new V[(m+1)*n];U[] uv=new U[v.Length];int[] tri=new int[m*(n-1)*6];int b=0;
   for(int j=0;j<=m;j++){
    float z=400*(tile+j/(float)m);
    for(int i=0;i<n;i++){
     float d=i<41?i*.92f-4:32.8f+Pow(i-40,2.45f)*4.5f;
     int k=j*n+i;v[k]=new V(Shore(z)-d,-.51f,z);uv[k]=new U(d,z);
     if(j==m||i==n-1)continue;
     tri[b++]=k;tri[b++]=k+1;tri[b++]=k+n;tri[b++]=k+n;tri[b++]=k+1;tri[b++]=k+1+n;
    }
   }
   var g=new GameObject("Tide",typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(world,false);
   g.layer=12;
   g.GetComponent<MeshFilter>().sharedMesh=new Mesh{vertices=v,uv=uv,triangles=tri};
   g.GetComponent<MeshRenderer>().sharedMaterial=water;
   g.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  }
#endif
 }
 Mesh cloth,leaf,shade;
 Mesh Woven(int rows,int cols,System.Func<float,float,V> point){
  var v=new V[(rows+1)*(cols+1)];var ix=new int[rows*cols*6];int t=0;
  for(int i=0;i<=rows;i++)for(int j=0;j<=cols;j++){
   int k=i*(cols+1)+j;v[k]=point(i/(float)rows,j/(float)cols);
   if(i*j==0)continue;
   ix[t++]=k-cols-2;ix[t++]=k-cols-1;ix[t++]=k;ix[t++]=k;ix[t++]=k-1;ix[t++]=k-cols-2;
  }
  var m=new Mesh{vertices=v,triangles=ix};m.RecalculateNormals();return m;
 }
 void Palm(V q,float h,float yaw){
  q=Ground(q,-.31f);
  if(Clearance(q)<3||Reserved(q))return;
  Block(q,"palm",.26f);
  V dir=Q.Euler(0,yaw,0)*V.forward;
  V top=q;
  for(int k=1;k<=11;k++){
   float u=k/11f;V p=q+V.up*(h*u)+dir*(u*u*h*.138f);
   Rod(k%2==0?"84502F/Stone":"9E6744/Stone",top,p,.44f-.2f*u);top=p;
  }
  for(int k=0;k<17;k++){
   float scale=(.87f+.23f*Sin(k*5.3f))*h*.147f;
   Part(k%3==0?"527D38":k%3==1?"275A39":"658C38",top+V.up*k*.023f,new V(scale,scale*(k<8?1:.34f),scale),yaw+k*137,leaf);
  }
  for(int k=0;k<3;k++)Part("79532D",top+Q.Euler(0,k*120,0)*V.forward*.195f-V.up*.17f,new V(.155f,.274f,.156f),yaw,broad);
 }
 void BeachSet(V p,string c,float a){
  // The umbrella, two loungers and towels share one knock-down base.
  Flush();p=Ground(p,-.1f);int id=barriers.Count;
  Block(p,"loungers",1.25f,1.53f);
  if(id==barriers.Count)return;
  Transform baseObj=new GameObject("Loungers").transform;baseObj.SetParent(world,false);baseObj.position=p;
  var group=new GameObject("Fabric").transform;group.SetParent(baseObj,true);root=group;
  Parasol(p,c,a);Flush();root=world;
  loose[id]=new Prop{t=baseObj,basePos=p,rest=Q.identity};
 }
 void Parasol(V p,string c,float a){
  p=Ground(p,-.14f);V tip=p+V.up*2.79f;
  Rod("B27D43",p,tip,.058f);
  for(int j=0;j<12;j++){
   Part(j%2==0?c:"FFF2DA",tip,V.one,a+j*30,shade);
   Rod("E3DDC9",tip,tip+Q.Euler(0,a+j*30,0)*new V(0,-.534f,1.86f),.019f);
  }
  Part("F7EACC",tip,new V(.08f,.14f,.08f),0,broad);
  for(int k=-1;k<=1;k+=2){
   V u=Ground(p+XZ(-.54f,k*1.1f),.16f);
   for(int sign=-1;sign<=1;sign+=2){
    V side=V.forward*sign*.354f;
    Rod("F1EBDA",u+side-V.right*1.03f,u+side+V.right*.56f,.057f,cube);
    Rod("F1EBDA",u+side+V.right*.37f,u+side+V.right*.925f+V.up*.53f,.057f,cube);
    for(int j=-1;j<=1;j+=2)Rod("EDF0ED",u+side+V.right*j*.46f,u+side+V.right*j*.59f-V.up*.37f,.054f,cube);
   }
   Part("F9E9CD",u-V.right*.31f,new V(1.405f,.086f,.68f));
   Rod(c,u+V.right*.396f,u+V.right*.919f+V.up*.521f,.65f,plank);
   Part(c,u-V.right*.42f+V.up*.05f,new V(.79f,.024f,.54f));
  }
 }
 Mesh plank;
 void Hammock(V p,float a){
  p=Ground(p);V dir=Q.Euler(0,a,0)*V.right;
  for(int k=-1;k<=1;k+=2){
   V end=p+dir*k*2.22f;
   Block(end,"hammock",.086f);
   Rod("8F5C3B",Ground(end,-.39f),end+V.up*1.98f,.14f);
   for(int j=-2;j<=2;j++)
    Rod("E4CF99",end+V.up*1.72f,p+dir*k*1.59f+V.up*1.18f+V.Cross(dir,V.up)*j*.116f,.014f);
  }
  Part("E66330",p,V.one,a,cloth);
  for(int k=-1;k<=1;k+=2)Part("FFD68E",p+V.Cross(dir,V.up)*k*.236f+V.up*.09f,new V(1,1,.144f),a,cloth);
 }
 void Cabana(V p,float yaw,string c){
  p=Ground(p);Q q=Q.Euler(0,yaw,0);
  if(Clearance(p)<7||Reserved(p))return;
  Block(p,"cabana",2.15f,1.74f,yaw);
  void B(string mat,float x,float y,float z,float w,float h,float d){
   Part(mat,p+q*new V(x,y,z),new V(w,h,d),yaw);
  }
  B("946043",0,.25f,0,4.85f,.33f,4.05f);B("C4A077",0,.31f,-2.1f,2.8f,.17f,.51f);
  B("AE825B",0,.14f,-2.5f,2.98f,.18f,.49f);
  B(c,0,1.77f,.66f,4.24f,2.72f,2.01f);
  B("FFF1D3",0,3.13f,0,5,.21f,4.53f);
  Part("B98444/Stone",p+V.up*3.21f,new V(5.36f,1.26f,4.95f),yaw,roof);
  for(int j=-1;j<=1;j+=2){
   for(int m=-1;m<=1;m+=2)B("FEF0D1",2.04f*j,1.72f,1.62f*m,.15f,2.85f,.15f);
   B("254C5E/glass",.88f*j,2,-.35f,1.65f,1.21f,.084f);
   B("FFF6E4",.88f*j,1.36f,-.58f,1.8f,.092f,.60f);
   B("F9E7CC",.88f*j,2.66f,-.43f,1.8f,.09f,.19f);
   for(int m=0;m<6;m++)B(m%2==0?c:"FFFADE",j*(m+.5f)*.362f,2.82f,-1.23f,.362f,.37f,1.84f);
  }
  for(int j=-2;j<=2;j++)B("EAB556/light",.74f*j,2.41f,-1.69f,.11f,.16f,.11f);
 }
 Transform[] school=new Transform[24];
 void Resort(){
  shade=Woven(7,7,(t,u)=>{
   float a=u*PI/6;return new V(1.86f*t*Sin(a),-.54f*Pow(t,1.52f)-.121f*Sin(PI*u)*Pow(t,7),1.86f*t*Cos(a));
  });
  leaf=Woven(17,4,(t,u)=>new V(3.19f*t,.51f*Sin(t*PI)-1.31f*t*t-Abs(u-.5f)*.52f*Sin(PI*t),(.89f*(u-.5f)+.21f*t)*Sin(PI*t)*(.8f+.19f*Cos(17*PI*t))));
  cloth=Woven(22,7,(t,u)=>new V((t-.5f)*3.2f,1.18f-.69f*Sin(PI*t)+.39f*(u-.5f)*(u-.5f),(.48f+.46f*Sin(PI*t))*(u-.5f)));
  plank=Instantiate(cube);var verts=plank.vertices;for(int j=0;j<verts.Length;j++)verts[j].x*=.12f;plank.vertices=verts;
  string[] colors={"E64A36","0CAEA5","F19F29","3A80B9"};
  for(int i=-35;i<=35;i++){
   float z=i*274+Sin(i*3.71f)*46+24;
   if(HarbourLimit(XZ(-1200,z),77)||Abs(z-4490)<98||Abs(z-6540)<98||Abs(z+6820)<98)continue;
   string color=colors[Abs(i)%4];
   Cabana(XZ(Shore(z)+34,z),90,color);
   for(int j=-3;j<=3;j++){
    float u=z+j*8.5f;
    BeachSet(XZ(Shore(u)+12+2*Cos(j+3*i),u),colors[Abs(i+j)%4],j*44);
    if(j%2==0)Hammock(XZ(Shore(u)+22,u+1),68+12*j);
    Palm(XZ(Shore(u)+25+3*Sin(j),u-3),6.5f+Sin(j*11+i),j*81);
   }
   for(int j=0;j<5;j++){
    float u=z+42+5*j;
    Palm(XZ(Shore(u)+20+8*Sin(j),u),6+2*Sin(i+j),j*127);
   }
   for(int j=-4;j<=4;j++){
    float u=z+j*6.8f;Part(j%2==0?"FE6E28":"FFF0CC",XZ(Shore(u)-17,u)-V.up*.53f,new V(.203f,.39f,.203f),0,broad);
   }
  }
  Flush();
  for(int j=0;j<school.Length;j++){
   var t=school[j]=new GameObject("Fish").transform;t.SetParent(world,false);
   Piece(t,j%3==0?"3E9A9A/car":"1C556D/car",V.zero,new V(.065f,.144f,.274f),broad);
   Piece(t,"E6B752",V.back*.259f,new V(.018f,.224f,.091f),broad);
   for(int side=-1;side<=1;side+=2){
    Piece(t,"090F14",new V(side*.048f,.029f,.156f),new V(.012f,.022f,.014f),broad);
    Piece(t,"89C2BD",new V(side*.065f,-.019f,.048f),new V(.054f,.019f,.055f),broad);
   }
   Piece(t,"EAC178",V.up*.082f,new V(.015f,.084f,.084f),broad);
  }
 }
 void Fish(){
  for(int i=0;i<school.Length;i++){
   if(loc.x> -1060){school[i].gameObject.SetActive(false);continue;}
   var f=school[i];f.gameObject.SetActive(true);
   float t=Time.time+i*.34f,center=(i/8)*27;
   float z=Round((loc.z-center)/81)*81+center+Sin(t*.33f)*6.1f+Sin(16*i)*2.46f;
   float d=5.25f+1.95f*Cos(t*.61f)+.89f*Cos(53*i);
   float jump=Pow(Max(0,Sin(t*.83f+i)),22)*.48f;
   f.SetPositionAndRotation(new V(Shore(z)-d,-.735f+.035f*Sin(t)+jump,z),
    Q.Euler(-jump*47*Cos(t*.88f+i),Atan2(1.19f*Sin(t*.61f),2*Cos(t*.33f))*Rad2Deg+11*Sin(t*15),0));
  }
 }
}
