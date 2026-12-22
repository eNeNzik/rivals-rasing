using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using R=UnityEngine.Random;
public partial class Rivals : MonoBehaviour {
 Shader paint; Material sky;
 Dictionary<string,Material> mats=new Dictionary<string,Material>();
 Material Mat(string key){
  if(mats.TryGetValue(key,out var old))return old;
  string[] p=key.Split('/');
  ColorUtility.TryParseHtmlString("#"+p[0],out Color color);
  var m=new Material(paint){color=color,name=key};
#if !RR_BOT
  if(p.Length>1){
   if(p[1]=="light")m.SetFloat("_Glow",1);
   else if(p[1]=="car")m.SetFloat("_Gloss",.52f);
   else if(p[1]=="chrome"){m.SetFloat("_Gloss",.91f);m.SetFloat("_Finish",3);}
   else if(p[1]=="window"){m.SetFloat("_Glow",2);m.SetFloat("_Gloss",.58f);m.SetFloat("_Finish",2);}
   else if(p[1]=="rear"){m.SetFloat("_Glow",3);m.SetFloat("_Gloss",.63f);}
   else if(p[1]=="paint"||p[1]=="glass"){m.SetFloat("_Gloss",p[1]=="glass"?1.2f:.91f);m.SetFloat("_Finish",p[1]=="glass"?2:1);}
   else if(p[1]=="leaf"||p[1]=="birch"||p[1]=="blade"){m.SetFloat("_Foliage",p[1]=="leaf"?1:p[1]=="birch"?2:3);}

   else {
    m.mainTexture=Resources.Load<Texture2D>(p[1]);m.mainTexture.anisoLevel=8;
    m.SetFloat("_Scale",p[1] switch {"Road"=>-1,"DeckConcrete"=>.216f,"Grass"=>.055f,"Stone"=>.037f,"Strata"=>.127f,"Concrete"=>.26f,"Water"=>.02f,_=>2});
    if(p[1]=="Strata")m.SetFloat("_Finish",5);
    if(p[1]=="Water") m.SetFloat("_Gloss",.48f);
    if(p[1]=="Tread"){m.SetFloat("_Gloss",.16f);m.SetFloat("_Finish",4);}
   }
  }
#endif
  mats[key]=m;return m;
 }
 Mesh cube,cone;
 Transform root;
 Dictionary<(string,int,int),List<CombineInstance>> batches=new Dictionary<(string,int,int),List<CombineInstance>>();

 void Part(string col,V pos,V size,float yaw=0,Mesh mesh=null){
  var k=(col,FloorToInt(pos.x/360),FloorToInt(pos.z/360));
  if(!batches.ContainsKey(k))batches[k]=new List<CombineInstance>();
  batches[k].Add(new CombineInstance{mesh=mesh??cube,transform=Matrix4x4.TRS(pos,Q.Euler(0,yaw,0),size)});
 }
 void Surface(string key,Mesh mesh,bool details=false){
  var obj=new GameObject(key,typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(root,false);if(details)obj.layer=8;
  obj.GetComponent<MeshFilter>().sharedMesh=mesh;obj.GetComponent<MeshRenderer>().sharedMaterial=Mat(key);
 }
 void Flush(){
  foreach(var kv in batches){
   var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
   mesh.CombineMeshes(kv.Value.ToArray());Surface(kv.Key.Item1,mesh,kv.Key.Item1!="277F99/Water");
  }batches.Clear();
 }
 void InitMesh(){
  var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);cube=obj.GetComponent<MeshFilter>().sharedMesh;Destroy(obj);
  var a=new List<V>();var tri=new List<int>();
  for(int i=0;i<9;i++){
   float t=i*PI*2/9,b=(i+1)*PI*2/9;
   a.Add(new V(Cos(t),0,Sin(t)));a.Add(V.up);a.Add(new V(Cos(b),0,Sin(b)));tri.Add(i*3);tri.Add(i*3+1);tri.Add(i*3+2);
  }
  cone=new Mesh{vertices=a.ToArray(),triangles=tri.ToArray()};cone.RecalculateNormals();
 }
 void Garage(){
  root=studio=new GameObject("Hangar 07").transform;
  Part("59616B/Concrete",new V(0,-.11f,0),new V(45,.2f,45));
  for(int s=0;s<4;s++){
   Q rot=Q.Euler(0,s*90,0);
   Part("273345/Concrete",rot*new V(0,4,12),new V(25,8,.25f),s*90);
   for(int j=-10;j<=10;j+=4){
    Part("192234",rot*new V(j,4,11.5f),new V(.34f,8,.52f),s*90);
    Part("82E6FF/light",rot*new V(j,3,11.21f),new V(.075f,5.3f,.04f),s*90);
    for(int i=0;i<9;i++) Part("324258",rot*new V(j+2,i*.42f+.2f,11.7f),new V(3.7f,.036f,.1f),s*90);
   }
   Part("FFC456/light",rot*new V(0,.25f,11.1f),new V(23,.06f,.07f),s*90);
   Part("CBD9E0",rot*new V(0,.002f,3.7f),new V(7.48f,.008f,.057f),s*90);
  }
  for(int j=-7;j<=7;j++){
   Part("101A29",new V(j*1.5f,6.3f,0),new V(.25f,.3f,24));
   Part("E2FAFF/light",new V(j*1.5f,6.1f,0),new V(.12f,.04f,19));
   for(int s=-1;s<=1;s+=2)Part("F4A742",new V(s*3.34f,.006f,j*.45f),new V(.25f,.012f,.16f),-30);
  }
  for(int i=0;i<100;i++){
   var r=Q.Euler(0,3.6f*i,0);
   Part(i%5==0?"FAD86B/light":"C0CDD5",r*new V(0,.015f,3),new V(.15f,.016f,i%5==0?.14f:.033f),i*3.6f);
  }
  pipe=Rings(28,new[]{-.5f,-.5f,.5f,.5f},new[]{0,.5f,.5f,0},0);
  ServiceBays();PitDecor();Flush();
 }
 const int N=1200;
 V[] road=new V[N]; float[] dist=new float[N+1];
 float length=>dist[N];
 int Mod(int i)=>(i%N+N)%N;
 V Forward(int i)=>(road[Mod(i+1)]-road[Mod(i-1)]).normalized;
 V Right(int i)=>V.Cross(V.up,Forward(i)).normalized;
 int Near(V pos){
  int at=0;float best=float.MaxValue;
  for(int i=0;i<N;i++){float d=(pos-road[i]).sqrMagnitude;if(d<best){at=i;best=d;}}
  return at;
 }
 V Along(float d,float offset,out Q yaw){
  d=Repeat(d,length);int a=0,b=N;
  while(b-a>1){int k=(a+b)/2;if(dist[k]>d)b=k;else a=k;}
  float t=InverseLerp(dist[a],dist[b],d);
  V dir=V.Lerp(Forward(a),Forward(b),t).normalized;
  V pt=Ground(V.Lerp(road[a],road[b%N],t)+V.Cross(V.up,dir).normalized*offset); yaw=Incline(pt,dir);return pt;
 }
}
