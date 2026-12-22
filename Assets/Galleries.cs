using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 sealed class Gallery {
  public Route route;
  public int from,to;
  public string label;
  public float width;
  public V Middle=>route.path[(to+from)/2];
  public float Length=>route.metres[to]-route.metres[from];
  public V Point(int n,float x,float y){
   return route.path[n]+route.Side(n)*x+V.up*y;
  }
  public float Wall(int j){
   float u=(j-from)/(float)(to-from);
   return width+2.45f+Pow(SmoothStep(0,1,Min(u,1-u)*4.73f),.45f)*(46+9.4f*Sin(j*.216f)+4.73f*Sin(j*.563f));
  }
 }
 readonly List<Gallery> bores=new List<Gallery>();
 void CoverPasses(){
  void Add(string label,int id,int node,int radius){
   var r=routes[id];
   var tube=new Gallery{label=label,route=r,from=node-radius,to=node+radius,width=r.width+1.72f};
   bores.Add(tube);RenderBore(tube);
  }
  Add("T1 · Punta Alta",40,3568,30);
  Add("T2 · Cima Bianca",48,194,42);
  Add("T3 · Argento",141,1287,29);
  Add("T4 · San Teo",185,1071,39);
  Add("T5 · Scavo",183,126,29);
  Add("T6 · Marmora",176,765,28);
 }
 bool InBore(V p,float margin=0){
  foreach(var g in bores){
   V d=p-g.Middle;
   float reach=g.Length*.62f+margin+84;
   if(Abs(d.x)>reach||Abs(d.z)>reach)continue;
   for(int i=g.from;i<=g.to;i+=2){
    V delta=Flat(p-g.route.path[i]);
    float r=g.Wall(i)+margin+5;
    if(delta.sqrMagnitude<r*r)return true;
   }
  }
  return false;
 }
 float insidePass;
 Vector4 tunnelAxis,tunnelRange;
 float tunnelGrade;
 float TubePosition(V p,out float h,out float lateral){
  float x=p.x-tunnelAxis.x,z=p.z-tunnelAxis.y;
  lateral=Abs(x*tunnelAxis.w-z*tunnelAxis.z);
  float along=x*tunnelAxis.z+z*tunnelAxis.w;
  h=p.y-(tunnelRange.w+tunnelGrade*along);
  return Min(tunnelRange.x+along,tunnelRange.y-tunnelRange.x-along);
 }
 bool InShelter(V p){
  return tunnelRange.y>0&&TubePosition(p,out _,out float side)>=0&&side<=tunnelRange.z;
 }
 V TubeCamera(V target){
  if(tunnelRange.y<=0)return target;
  float d=TubePosition(loc,out _,out float at);
  if(d< -14||at>tunnelRange.z+.71f)return target;
  V focus=loc+drawResidual+V.up;
  for(int n=1;n<=20;n++){
   if(TubePosition(V.Lerp(focus,target,n*.05f),out float y,out float x)<-1.45f)continue;
   float a=(x+.44f)/tunnelRange.z,b=Max(0,y-3.91f)/4.08f;
   if(a*a+b*b>=.984f)return V.Lerp(focus,target,(n-1)*.05f);
  }
  return target;
 }
 void Shelter(){
  insidePass=0;
  var bounds=Vector4.zero;var vector=Vector4.zero;
  if(driving){
   float best=260*260;
   foreach(var g in bores){
    float limit=g.Length*.65f+265;
    V d=loc-g.Middle;
    if(Abs(d.x)>limit||Abs(d.z)>limit)continue;
    var r=g.route;
    for(int i=g.from;i<g.to;i++){
     V f=Flat(r.path[i+1]-r.path[i]);
     float length=f.magnitude;f/=length;
     float t=V.Dot(f,loc-r.path[i]);
     V offset=Flat(loc-r.path[i])-f*Clamp(t,0,length);
     if(offset.sqrMagnitude>=best)continue;
     best=offset.sqrMagnitude;
     float s=r.metres[i]-r.metres[g.from];
     vector=new Vector4(r.path[i].x,r.path[i].z,f.x,f.z);
     tunnelGrade=(r.path[i+1].y-r.path[i].y)/length;
     bounds=new Vector4(s,g.Length,g.width,r.path[i].y);
     float fromPortal=Min(s+t,g.Length-s-t);
     insidePass=SmoothStep(0,1,(fromPortal+.13f)/8)*(1-SmoothStep(0,1,(offset.magnitude-g.width)*.34f));
    }
   }
  }
  tunnelAxis=vector;tunnelRange=bounds;
  Shader.SetGlobalFloat("_RRGrade",tunnelGrade);
  Shader.SetGlobalVector("_RRBore",vector);
  Shader.SetGlobalVector("_RRBounds",bounds);
 }
 // Smooth elliptical lining with a vertical toe, coffered portals and a
 // rough cap extending down to the actual terrain at every cross-section.
 static Vector2 TunnelArc(float angle,float r,float thick){
  return new Vector2(Cos(angle)*(r+thick),4.05f+Sin(angle)*(4.63f+thick));
 }
 void RenderBore(Gallery g){
  const int bands=24,vert=bands+3;
  string tile=g.route.id==183?"8B8176/DeckConcrete":"A3A49C/DeckConcrete";
  string stripe=g.route.id==40||g.route.id==48?"518493":"BD703C";
  float w=g.width;
  var pv=new List<V>();var tv=new List<int>();
  var outer=new List<V>();var shell=new List<int>();
  V A(int j,int k,float thick=0){
   var r=TunnelArc(PI*k/bands,w,thick);
   return g.Point(j,r.x,r.y);
  }
  void Quad(List<int> buffer,int a,int b,int c,int d){
   buffer.Add(a);buffer.Add(b);buffer.Add(c);buffer.Add(c);buffer.Add(b);buffer.Add(d);
  }
  void MakeLining(List<V> vertices,List<int> triangles,string mat){
   var m=new Mesh{name=g.label};
   m.SetVertices(vertices);m.SetTriangles(triangles,0);
   m.RecalculateNormals();m.UploadMeshData(true);
   Surface(mat,m);
  }
  for(int i=g.from;i<=g.to;i++){
   float u=(i-g.from)/(float)(g.to-g.from);
   float crown=Pow(SmoothStep(0,1,Min(u,1-u)*4.75f),.433f);
   int idx=pv.Count;
   pv.Add(g.Point(i,w,-2.21f));
   for(int k=0;k<=bands;k++)pv.Add(A(i,k));
   pv.Add(g.Point(i,-w,-2.21f));
   if(i>g.from)for(int k=0;k<vert-1;k++){
    int a=idx+k;
    Quad(tv,a-vert,a,a+1-vert,a+1);
   }
   int row=outer.Count;
   for(int k=0;k<vert;k++){
    int j=k-1;
    var q=TunnelArc(PI*Clamp(j,0,bands)/bands,w,1.32f);
    float wide=g.Wall(i),m=q.x/(w+1.32f);
    // Jagged outcrops lead into gentler talus slopes. Offset ridgelines
    // from the lane rather than revolving the same arch around the road.
    float x=wide*Lerp(m,1-2*Clamp01((float)j/bands),.78f*crown);
    var v=g.Point(i,x,0);
    float ground=Height(v.x,v.z);
    float shake=PerlinNoise(.154f*i,.236f*k),stone=PerlinNoise(v.x*.096f,v.z*.103f);
    float summit=Sin(i*.13f)*.22f+.11f*Cos(i*.28f);
    float d=x/wide;
    float t=Clamp01(Abs(d-summit)/(1-Sign(d-summit)*summit));
    float rise=(34+15*Sin(i*.123f)+32*(shake-.25f)+8*(stone-.5f))*crown;
    float slope=Pow(1-t,.963f);
    float edge=Abs(x)-w;
    float minimal=q.y+1.49f*crown;
    float level=v.y+minimal;
    float target=Lerp(v.y,ground,1-slope)-3.2f+rise*slope;
    float cutoff=SmoothStep(0,1,Max(0,edge-1.67f)/9);
    v.y=(k==0||k==vert-1)?Min(v.y,ground)-3.8f:Max(Lerp(level,ground-2.49f,cutoff),target);
    outer.Add(v);
    if(i>g.from&&k>0){
     int a=row+k-1;
     Quad(shell,a-vert,a-vert+1,a,a+1);
    }
   }
   if(i==g.to||i==g.from){
    V side=g.route.Side(i);
    V f=V.Cross(side,V.up)*(i==g.from?-1:1);

    var face=new List<V>();var triangles=new List<int>();
    for(int k=0;k<vert;k++){
     V p=pv[idx+k],q=outer[row+k];
     face.Add(p+f*.18f);face.Add(q+f*.18f);
     if(k>0){
      int a=(k-1)*2;
      Quad(triangles,a,a+1,a+2,a+3);
      Girder("CACAC3",pv[idx+k-1]+f*.25f,p+f*.25f,.33f,.41f);
      Girder("777872",outer[row+k-1]+f*.16f,q+f*.16f,.39f,.38f);
     }
    }
    MakeLining(face,triangles,"BBB9AD/DeckConcrete");
    for(int s=-1;s<=1;s+=2){
     V pillar=g.Point(i,s*(w-.19f),0);
     Girder(tile,pillar-V.up*.34f,pillar+V.up*4.19f,.52f,.54f);
     for(int k=0;k<7;k++)Girder(k%2==0?"E9AC40":"313437",pillar+V.up*(.18f+k*.38f)+f*.34f,pillar+V.up*(.54f+k*.38f)+f*.34f,.47f,.09f);
     V arrow=g.Point(i,s*w*.47f,6.51f)+f*.49f;
     Girder("25313A",arrow-side*.98f,arrow+side*.98f,.35f,1.36f);
     if((i==g.from)==(s>0)){
      Girder("64FFB4/light",arrow+V.up*.42f+f*.24f,arrow-V.up*.34f+f*.24f,.174f,.135f);
      for(int t=-1;t<=1;t+=2)Girder("64FFB4/light",arrow-V.up*.34f+f*.24f,arrow+f*.24f+V.up*.07f+side*(.4f*t),.128f,.13f);
     }else for(int t=-1;t<=1;t+=2)Girder("FF4933/light",arrow-(V.up+side*t)*.36f+f*.24f,arrow+(V.up+side*t)*.36f+f*.24f,.13f,.128f);
    }
   }
   if(i==g.to)continue;

   V axis=Flat(g.route.path[i+1]-g.route.path[i]);
   float yaw=Atan2(axis.x,axis.z)*Rad2Deg;
   int j0=i-g.from;
   for(int s=-1;s<=1;s+=2){
    V a=g.Point(i,w*s,0),b=g.Point(i+1,w*s,0);
    V right=g.route.Side(i)*s;
    float reach=Max(1.57f,(g.Wall(i)+g.Wall(i+1))*.5f-w);
    float talus=reach;
    // Last few metres overlap the natural ground.
    reach=Max(1.57f,reach-4.3f*crown);
    if(j0%2==0||crown<.33f){
     int k=i*791+s*23;
     float r=5+11*crown+Sin(k)*1.71f;
     float ratio=.64f+.25f*Sin(k*.06f);
     V c=Ground(a+right*(Max(r+2.92f,talus*.57f)+2*Cos(k*.18f)));
     if(Clearance(c)>r+1.86f)
      RockShelf(c-V.up*.67f,r,ratio,r*(1.42f+.61f*Sin(k*.82f)),yaw+38*Cos(k*.41f),k);
     if(talus>23){
      r=4.75f+2.34f*Sin(k*.51f);c=Ground(a+right*(talus-3.02f));
      if(Clearance(c)>r+1.77f)RockShelf(c-V.up*.42f,r,.81f,r*1.54f,yaw+31,k+1);
     }
    }
    RegisterSolid((a+b)*.5f+right*(reach*.5f-.29f),"rail",reach*.5f,axis.magnitude*.5f+.27f,yaw,0);
#if !RR_BOT
    void EdgeTrim(string material,float x,float y,float width,float height){
     Girder(material,g.Point(i,(w+x)*s,y),g.Point(i+1,(w+x)*s,y),width,height,.045f);
    }
    EdgeTrim("6F716F/DeckConcrete",-.415f,.086f,1.12f,.24f);
    EdgeTrim("D4D0BF",-.96f,.16f,.07f,.117f);
    EdgeTrim(stripe,-.03f,1.25f,.088f,.354f);
    EdgeTrim("C1BFB6",-.04f,1.50f,.06f,.086f);
    EdgeTrim("404349",-.14f,3.74f,.32f,.172f);
    for(int z=0;z<3;z++)EdgeTrim(z==1?"CE5028":"5D6065",-.14f,3.46f-.093f*z,.099f,.071f);
    if((j0&1)==0){
     Girder("696C71",a-right*.07f+V.up*.26f,a-right*.07f+V.up*3.81f,.15f,.097f);
     Girder("FFE6A5/light",a-right*.17f+V.up*.59f,a-right*.17f+V.up*.78f,.103f,.086f);
    }
    if(j0%13==5){
     V door=a-right*.13f;
     Part("555A5C",door+V.up*1.38f,new V(.39f,2.35f,1.47f),yaw);
     Part("427466",door-right*.21f+V.up*1.33f,new V(.076f,2.23f,1.26f),yaw);
     Part("C6C7BA",door-right*.27f+V.up*1.31f,new V(.085f,.076f,.88f),yaw);
     Part("38D990/light",door-right*.17f+V.up*2.913f,new V(.27f,.53f,1.04f),yaw);
     Part("F4FFF6/light",door-right*.313f+V.up*2.913f,new V(.049f,.23f,.261f),yaw);
     V hydrant=door+Q.Euler(0,yaw,0)*V.forward*1.46f+V.up*1.31f;
     Part("BD392B",hydrant,new V(.45f,1.14f,.72f),yaw);
     Part("FFE8DA",hydrant-right*.232f,new V(.037f,.16f,.43f),yaw);
    }
    int at=s>0?7:bands-7;
    V p=A(i,at,-.216f),q=A(i+1,at,-.216f);
    Girder("555B62",p,q,.328f,.164f);
    if(j0%3==1||j0<5||i+5>g.to){
     V m=(q+p)*.5f-V.up*.149f;
     Girder("222A32",m-(q-p)*.344f,m+(q-p)*.344f,.578f,.18f);
     m-=V.up*.125f;
     Girder("FFF5DF/light",m-(q-p)*.325f,m+(q-p)*.325f,.46f,.122f);
    }
#endif
   }
#if !RR_BOT
   if(j0%4==2)for(int k=0;k<bands;k++)
    Girder("858680",A(i,k,-.066f),A(i,k+1,-.066f),.126f,.17f);
#endif
  }
#if !RR_BOT
  MakeLining(pv,tv,tile);MakeLining(outer,shell,"OpenGround");
#endif
 }
}
