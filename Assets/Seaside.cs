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
 Mesh cloth;
 Mesh Woven(int rows,int cols,System.Func<float,float,V> point){
  var v=new V[(rows+1)*(cols+1)];var ix=new int[rows*cols*6];int t=0;
  for(int i=0;i<=rows;i++)for(int j=0;j<=cols;j++){
   int k=i*(cols+1)+j;v[k]=point(i/(float)rows,j/(float)cols);
   if(i*j==0)continue;
   ix[t++]=k-cols-2;ix[t++]=k-cols-1;ix[t++]=k;ix[t++]=k;ix[t++]=k-1;ix[t++]=k-cols-2;
  }
  var m=new Mesh{vertices=v,triangles=ix};m.RecalculateNormals();return m;
 }
 void Hammock(V p,float a){
  if(!Vacant(p,2.55f)||HarbourLimit(p,3))return;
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
  if(!Vacant(p,3.87f)||HarbourLimit(p,4))return;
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
  cloth=Woven(22,7,(t,u)=>new V((t-.5f)*3.2f,1.18f-.69f*Sin(PI*t)+.39f*(u-.5f)*(u-.5f),(.48f+.46f*Sin(PI*t))*(u-.5f)));
  Strand();Flush();
  for(int j=0;j<school.Length;j++){
   var t=school[j]=new GameObject("Sea bream").transform;t.SetParent(world,false);
#if !RR_BOT
   t.gameObject.SetActive(false);
   if(shoalKit==null){
    shoalKit=new Mesh[3];
    for(int n=0;n<3;n++)shoalKit[n]=Bream(n);
   }
   t.gameObject.AddComponent<MeshFilter>().sharedMesh=shoalKit[j%3];
   t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=facadePaint;
#endif
  }
 }
#if !RR_BOT
 Mesh[] shoalKit;
 Mesh Bream(int index){
  var b=new Fabric();
  int stripe=index==0?0x337577:index==1?0x27485A:0xB6C3C2;
  int tint=index==0?0x95703E:index==1?0xB79646:0xD4C491;
  float[] profile={.002f,.027f,.089f,.102f,.091f,.059f,.008f};
  V Spot(int j,int k){
   float v=2*PI*k/10,r=profile[j];
   return new V(.562f*r*Cos(v),r*Sin(v),j*.071f-.216f);
  }
  for(int j=0;j<6;j++)for(int k=0;k<10;k++){
   int c=k==0||k==4?stripe:k<5?0x426074:k==5||k==9?tint:0xB7CABF;
   b.Quad(alloy,c,Spot(j,k),Spot(j,k+1),Spot(j+1,k),Spot(j+1,k+1),1,1);
  }
  b.Quad(47,tint,Spot(1,2),Spot(1,7),new V(0,.102f,-.313f),new V(0,-.095f,-.318f),1,1,0,false,1);
  b.Quad(47,tint,Spot(1,7),Spot(1,2),new V(0,-.095f,-.318f),new V(0,.102f,-.313f),1,1,0,false,1);
  for(int s=-1;s<=1;s+=2){
   V x=new V(s*.038f,.026f,.12f);
   b.Tube(shopGlass,0x0A181A,x*.948f,x+V.right*s*.007f,.014f,.013f,8);
   b.Beam(0,tint,new V(.056f*s,-.019f,.067f),new V(.098f*s,-.037f,-.003f),.023f,.011f);
  }
  b.Beam(0,0x596B6E,new V(0,.086f,-.053f),new V(0,.141f,.038f),.008f,.035f);
  return b.Finish("Dorada • "+index);
 }
#endif
 void Fish(){
#if !RR_BOT
  V eye=cam.transform.position;
  for(int i=0;i<school.Length;i++){
   var f=school[i];
   if(eye.x> -1093||quality==0&&i%2==1){
    if(f.gameObject.activeSelf)f.gameObject.SetActive(false);
    continue;
   }
   // Recycle groups only outside their visible radius. The same patch
   // at the same server time has the same movement on every client.
   int offset=(i/8)*43;
   float origin=Round((eye.z-offset)/129)*129+offset;
   float t=(float)(SceneryTime%8192)+origin*.486f+i*.302f;
   float z=origin+Sin(t*.33f)*6.1f+Sin(16*i)*2.46f;
   float d=5.25f+1.95f*Cos(t*.61f)+.89f*Cos(53*i);
   float jump=Pow(Max(0,Sin(t*.83f+i)),22)*.57f;
   V p=new V(Shore(z)-d,-.759f+.051f*Sin(t)+jump,z);
   float dist=(p-eye).sqrMagnitude;
   bool visible=dist<54*54&&!HarbourLimit(p,3);
   if(visible!=f.gameObject.activeSelf)f.gameObject.SetActive(visible);
   if(!visible)continue;
   f.localScale=V.one*((1.09f+.193f*Cos(i))*(1-SmoothStep(0,1,(dist-1671)/1245)));
   float dz=2.013f*Cos(t*.33f);
   float dx=1.1895f*Sin(t*.61f)+dz*(Shore(z+.5f)-Shore(z-.5f));
   f.SetPositionAndRotation(p,Q.Euler(-jump*69*Sin((t*.83f+i)*2),Atan2(dx,dz)*Rad2Deg+7*Sin(t*15),0));
  }
#endif
 }
}
