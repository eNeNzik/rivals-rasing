using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using R=UnityEngine.Random;
using static UnityEngine.Mathf;

public partial class Rivals {
 // Deterministic plant records independent of camera and quality. A tree
 // keeps the same trunk on the authoritative map and at all detail settings.
 const int CopseSize=144;
 struct Plant {
  public V p;
  public float height,cos,sin,dy,dz,trunk;
  public int species;
  public Plant(V at,int k,float h,float w,float rotation,float radius=0){
   p=at;species=k;height=h;trunk=radius;
   float a=rotation*Deg2Rad;
   cos=Cos(a)*w;sin=Sin(a)*w;
   dy=dz=0;
   if(k>=14){
    float x=(Height(at.x+.5f,at.z)-Height(at.x-.5f,at.z));
    float z=(Height(at.x,at.z+.5f)-Height(at.x,at.z-.5f));
    dy=cos*x-sin*z;dz=sin*x+cos*z;
   }
  }
 }
 sealed class Grove{
  public readonly List<Plant> trees=new List<Plant>(40);
  public bool active;
  public float low=9999,high=-9999;
  public void Add(Plant p){
   trees.Add(p);low=Min(low,p.p.y);high=Max(high,p.p.y+p.height);
  }
 }
 readonly Dictionary<int,Grove> groves=new Dictionary<int,Grove>(12530);
 static int RegionCell(int x,int z)=>x+z*1024;
 void Sow(Plant tree){
  int cx=FloorToInt(tree.p.x/CopseSize),cz=FloorToInt(tree.p.z/CopseSize);
  int key=RegionCell(cx,cz);
  if(!groves.TryGetValue(key,out var g))groves.Add(key,g=new Grove());
  g.Add(tree);
 }
 bool OccupiedPlot(V at,float gap){
  if(!blocks.TryGetValue(Cell(Tile(at.x),Tile(at.z)),out var list))return false;
  at.y=0;
  foreach(int j in list)if(barriers[j].Separation(at,gap).sqrMagnitude>0)return true;
  return false;
 }
 static bool Mesa(V p)=>p.x>6970+236*Sin(p.z*.0018f)&&p.z< -1330&&p.z> -4870;
 static int Cultivar(V p,int biome,float yaw){
  float r=Repeat(yaw*.00277778f+p.x*.21387f+p.z*.15643f,1);
  if(p.y>338||p.y>286&&p.x>3740&&p.z>4600)return 2;
  if(Mesa(p))return r<.465f?10:3;
  if(p.z< -5140&&p.y<135)return r<.3f?10:r<.67f?9:3;
  if(p.x< -768||p.x<1700&&p.z< -1734)return r<.64f?3:r<.84f?10:8;
  if(biome==0)return r<.51f?0:r<.88f?1:8;
  if(biome==1)return r<.75f?4:r<.89f?5:11;
  if(biome==3)return r<.34f?5:r<.67f?6:10;
  if(p.z>3920&&p.x<4440&&r<.39f)return 11;
  return r<.52f?6:r<.742f?7:r<.86f?8:r<.96f?5:11;
 }
 static float RadiusOf(int k)=>k==4||k==5?.0144f:k==6||k==10?.022f:.0187f;
 void Canopy(V p,float h,float yaw,int biome,bool remote=false){
  int kind=Cultivar(p,biome,yaw);
  if(kind==10)h*=.682f;
  if(kind==9)h*=1.18f;
  float w=h*(.87f+Repeat(yaw*.041f,1)*.27f);
  float r=Max(.097f,w*RadiusOf(kind));
  if(!remote)Block(p,"tree",r);
  Sow(new Plant(p,kind,h,w,yaw,remote?r:0));
 }
 void TreeLine(){
  var stream=R.state;
  int total=0;
  // A low-frequency rainfall band determines forest, clearings, or scrub.
  // The trunks are cheap records. Never allocate one GameObject per tree.
  for(int x=-8;x<=77;x++)for(int z=-70;z<=69;z++){
   int seed=unchecked(x*734371+z*121063);
   R.InitState(seed);
   float cover=PerlinNoise(x*.161f+58,z*.163f+77);
   int quantity=RoundToInt(Lerp(32,83,cover));
   for(int i=0;i<quantity;i++){
    V p=XZ((x+R.value)*CopseSize,(z+R.value)*CopseSize);
    if(p.x< -1126||p.x>11190||Abs(p.z)>9990)continue;
    float moisture=PerlinNoise(51+p.x*.0051f,32+p.z*.0067f);
    int zone=Biome(p);
    if(zone==3&&moisture<.77f||moisture<.34f||Mesa(p)&&moisture<.738f)continue;
    if(InWorks(p)||UrbanRoad(p.x,p.z)>.05f||Reserved(p)||Flat(p-overlook).sqrMagnitude<41*41)continue;
    if(WaterMargin(p,.87f)||Clearance(p)<8||OccupiedPlot(p,3.18f)||Ploughed(p)||CoversNotice(p)||Decked(p,1.61f))continue;
    p=Ground(p,-.11f);
    if(p.y>417&&moisture<.69f||p.y>484)continue;
    float h=R.Range(6.8f,17.7f)*Lerp(.84f,1.14f,moisture);
    if(p.y>336)h*=Lerp(1,.45f,InverseLerp(335,466,p.y));
    Canopy(p,h,360*R.value,zone,true);total++;
   }
  }
  R.state=stream;
  Debug.Log("WILDLAND trees="+total+" sectors="+groves.Count);
#if !RR_BOT
  OpenNursery();GroveFloor();
#endif
 }
 void NearTrunks(){
  int x=FloorToInt(loc.x/CopseSize),z=FloorToInt(loc.z/CopseSize);
  for(int j=z-2;j<=z+2;j++)for(int i=x-2;i<=x+2;i++){
   if(!groves.TryGetValue(RegionCell(i,j),out var g)||g.active)continue;
   g.active=true;
   foreach(var p in g.trees)if(p.trunk>0)RegisterSolid(p.p,"tree",p.trunk,0,0,0);
  }
 }
#if !RR_BOT
 sealed class PlantDraw{
  public Mesh mesh;
  public Material material;
  public ShadowCastingMode shadow;
  public int count,layer=10;
  public readonly Matrix4x4[] items=new Matrix4x4[463];
  public void Render(Camera lens){
   if(count==0)return;
   var settings=new RenderParams(material){
    camera=lens,layer=layer,shadowCastingMode=shadow,receiveShadows=true,
    lightProbeUsage=LightProbeUsage.Off,reflectionProbeUsage=ReflectionProbeUsage.Off
   };
   Graphics.RenderMeshInstanced(settings,mesh,0,items,count);
   count=0;
  }
  public void Add(Camera cam,in Matrix4x4 m){
   if(count==items.Length)Render(cam);
   items[count++]=m;
  }
 }
 PlantDraw[] greenery;
 readonly Dictionary<int,List<Plant>> floorCover=new Dictionary<int,List<Plant>>(86);
 readonly Stack<List<Plant>> sparePlants=new Stack<List<Plant>>();
 readonly List<int> oldCells=new List<int>();
 readonly Plane[] clipping=new Plane[6];
 // Match the meadow at a distance to the light reaching the forest
 // floor. A five metre texel is sufficient for broad canopy occlusion.
 void GroveFloor(){
  const int w=2560,h=4000;
  var texture=new Texture2D(w,h,TextureFormat.R8,true,true){name="Canopy cover",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
  var field=new byte[w*h];
  foreach(var g in groves.Values)foreach(var item in g.trees){
   if(item.species>=12)continue;
   float x=(item.p.x-OriginX)*.2f-.5f,z=(item.p.z-OriginZ)*.2f-.5f;
   float dim=Clamp01(item.height*.082f);
   float r=1/(.36f+dim*1.73f);
   for(int j=Max(0,(int)z-1);j<=Min(h-1,(int)z+2);j++){
    int n=j*w;
    float q=(j-z)*(j-z);
    for(int i=Max(0,(int)x-1);i<=Min(w-1,(int)x+2);i++){
     float strength=1-r*(q+(i-x)*(i-x));
     if(strength<=0)continue;
     field[n+i]=(byte)Min(255,(int)field[n+i]+RoundToInt(dim*strength*231));
    }
   }
  }
  texture.SetPixelData(field,0);texture.Apply(true,true);
  Shader.SetGlobalTexture("_RRCanopy",texture);
 }
 void OpenNursery(){
  var resource=Resources.Load<TextAsset>("Nursery");
  using var zip=new DeflateStream(new MemoryStream(resource.bytes,false),CompressionMode.Decompress);
  using var br=new BinaryReader(zip);
  if(br.ReadUInt32()!=0x32524756||br.ReadInt32()!=17)throw new InvalidDataException("Run Tools/nursery.py first");
  var bark=Resources.Load<Texture2D>("PineBark");var leaf=Resources.Load<Texture2D>("Sprays");
  var vista=Resources.Load<Texture2D>("Crown");
  var shader=Resources.Load<Shader>("Woodland");
  greenery=new PlantDraw[21*3];
  OpenSeedBank();
  for(int k=0;k<17;k++)for(int lod=0;lod<(k>=14?2:3);lod++){
   int n=br.ReadInt32();int t=br.ReadInt32();
   var xyz=new V[n];var normals=new V[n];var tex=new V[n];var tint=new Color32[n];var tri=new int[t];
   V Read()=>new V(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());
   for(int j=0;j<n;j++){
    xyz[j]=Read();normals[j]=Read();tex[j]=Read();
    tint[j]=new Color32(br.ReadByte(),br.ReadByte(),br.ReadByte(),br.ReadByte());
   }
   for(int j=0;j<t;j++)tri[j]=br.ReadUInt16();
   var m=new Mesh{name="Habitat "+k+" / "+lod};
   m.SetVertices(xyz);m.SetNormals(normals);m.SetUVs(0,tex);m.SetColors(tint);m.SetTriangles(tri,0);
   m.bounds=new Bounds(V.up*.5f,new V(3.6f,2.08f,3.6f));
   m.UploadMeshData(true);
   var paint=new Material(shader){enableInstancing=true};
   paint.mainTexture=lod==2?vista:leaf;
   paint.SetTexture("_Trunk",bark);paint.SetFloat("_Species",k);paint.SetFloat("_Band",lod);
   greenery[k*3+lod]=new PlantDraw{mesh=m,material=paint};
  }
  Resources.UnloadAsset(resource);
 }

 const int plot=48;
 void SowMeadow(int x,int z){
  var group=sparePlants.Count>0?sparePlants.Pop():new List<Plant>(281);
  floorCover.Add(RegionCell(x,z),group);
  SowField(x,z,group);
  var original=R.state;R.InitState(unchecked(x*952109+z*910201));
  for(int j=0;j<274;j++){
   V p=XZ((x+R.value)*plot,(z+R.value)*plot);
   if(p.x< -1147||p.x>=11166||Abs(p.z)>9990||UrbanRoad(p.x,p.z)>.12f||Ploughed(p)||IndustrialGround(p))continue;
   float moisture=PerlinNoise(p.x*.067f+51,p.z*.065f+32);
   int zone=Biome(p);
   if(moisture<.34f&&zone!=3||moisture<.698f&&Mesa(p))continue;
   bool scrub=Mesa(p);
   if(j>5&&moisture<.41f&&j%5!=0)continue;
   bool bush=(j%13==0)&&zone!=3&&moisture>.47f;
   float h=bush?R.Range(.82f,2.25f):R.Range(.153f,.659f)*Lerp(.52f,1.33f,moisture);
   if(!bush)h*=zone==3?.94f:zone==0?.73f:.92f;
   float radius=bush?h*1.34f:h*3.34f;
   if(!PlantFits(p,radius,radius)||OccupiedPlot(p,h*.51f)||Decked(p,radius*.815f))continue;
   p=Ground(p,.008f);
   if(p.y>312)continue;
   int kind=bush?(j%2==0?12:13):!scrub&&moisture>.55f&&j%3==1?(p.z>1200?16:14):15;
   group.Add(new Plant(p,kind,h,h*(bush?1.36f:1.37f),R.value*360));
  }
  R.state=original;
 }
 void Understory(){
  int x=FloorToInt(loc.x/plot),z=FloorToInt(loc.z/plot);
  int radius=2+quality;
  oldCells.Clear();
  foreach(var kv in floorCover){
   int cx=(kv.Key+512&1023)-512,cz=(kv.Key-cx)/1024;
   if(Abs(cx-x)>radius||Abs(cz-z)>radius){
    kv.Value.Clear();sparePlants.Push(kv.Value);oldCells.Add(kv.Key);
   }
  }
  for(int i=0;i<oldCells.Count;i++)floorCover.Remove(oldCells[i]);
  int budget=quality+2;
  for(int k=0;k<=radius;k++)for(int i=-k;i<=k;i++)for(int j=-k;j<=k;j++){
   if(Max(Abs(i),Abs(j))<k||floorCover.ContainsKey(RegionCell(x+i,z+j)))continue;
   SowMeadow(x+i,z+j);if(--budget<=0)return;
  }
 }
 int treesInView;
 void DrawWildland(Camera lens,bool panoramic=false){
  if(!driving||!world.gameObject.activeSelf||!lens||greenery==null)return;
  if(lens==cam){
   Shader.SetGlobalFloat("_RRFoamTime",(float)(SceneryTime%32768));
   SeaGlass(lens);
  }
  Shader.SetGlobalFloat("_RRCyclePhase",(float)(TrafficTime%16));
  var t=lens.transform;
  V eye=t.position;
  float far=Min(sight[range],lens.farClipPlane+37);
  float near=quality==0?26:quality==1?52:85;
  float middle=quality==0?106:quality==1?196:288;
  float reach=quality==0?62:quality==1?108:162;
  Shader.SetGlobalVector("_RRTreeRange",new Vector4(near,middle,far,reach));
  GeometryUtility.CalculateFrustumPlanes(lens,clipping);
  DrawPosts(lens,panoramic);DrawBuildings(lens,panoramic);DrawTurbines(lens);DrawAirTraffic(lens);DrawSailing(lens);PalmDraw(lens);Birds(lens);
  for(int i=0;i<greenery.Length;i++)if(greenery[i]!=null)
   greenery[i].shadow=i/3>=14||i%3==2||quality==0&&i%3>0?ShadowCastingMode.Off:ShadowCastingMode.On;
  V look=t.forward;
  float tangent=Tan(lens.fieldOfView*.5f*Deg2Rad);
  float angleGuard=1/Sqrt(1+tangent*tangent*(1+lens.aspect*lens.aspect));
  float r2=far*far*1.07f;
  float c2=(far+168)*(far+168);
  int x=FloorToInt(eye.x/CopseSize),z=FloorToInt(eye.z/CopseSize),r=CeilToInt(far/CopseSize)+1;
  if(lens==cam)treesInView=0;
  for(int j=z-r;j<=z+r;j++)for(int i=x-r;i<=x+r;i++){
   float cx=(i+.5f)*CopseSize,cz=(j+.5f)*CopseSize;
   float d=(cx-eye.x)*(cx-eye.x)+(cz-eye.z)*(cz-eye.z);
   if(d>c2||!groves.TryGetValue(RegionCell(i,j),out var g))continue;
   float h=(g.high+g.low)*.5f;
   var box=new Bounds(new V(cx,h,cz),new V(CopseSize+46,g.high-g.low+12,CopseSize+46));
   // Keep an offscreen belt for long shadows before frustum culling.
   if(!panoramic&&d>275*275&&!GeometryUtility.TestPlanesAABB(clipping,box))continue;
   var plants=g.trees;
   for(int k=0;k<plants.Count;k++)Submit(plants[k]);
  }
  if(lens==cam)foreach(var kv in floorCover){
   var plants=kv.Value;
   for(int k=0;k<plants.Count;k++)Submit(plants[k]);
  }
  for(int i=0;i<greenery.Length;i++)greenery[i]?.Render(lens);

  void Submit(in Plant p){
   V gap=p.p-eye;float s=gap.sqrMagnitude;
   int kind=p.species;bool small=kind>=14;
   if(s>r2||small&&s>reach*reach||kind>=12&&s>reach*reach*5)return;
   float m=small?reach*.31f:kind>=12?near*.58f:near;
   float end=kind>=12?Min(middle,reach):middle;
   int lod=s<m*m?0:small||s<end*end?1:2;
   if(!panoramic&&(small||s>245*245)){
    float front=V.Dot(look,gap)+p.height*1.31f+1.17f;
    if(front<0||front*front<angleGuard*angleGuard*s)return;
   }
   Matrix4x4 matrix=default;
   matrix.m00=p.cos;matrix.m02=p.sin;matrix.m20=-p.sin;matrix.m22=p.cos;
   matrix.m11=p.height;matrix.m10=p.dy;matrix.m12=p.dz;
   matrix.m03=p.p.x;matrix.m13=p.p.y;matrix.m23=p.p.z;matrix.m33=1;
   if(!small&&lens==cam)treesInView++;
   float jitter=Max(1,m*.158f),edge=end*.125f;
   if(s<(m+jitter)*(m+jitter)&&s>(m-jitter)*(m-jitter)){
    greenery[kind*3].Add(lens,matrix);greenery[kind*3+1].Add(lens,matrix);
   }else if(!small&&s<(end+edge)*(end+edge)&&s>(end-edge)*(end-edge)){
    greenery[kind*3+1].Add(lens,matrix);greenery[kind*3+2].Add(lens,matrix);
   }else greenery[kind*3+lod].Add(lens,matrix);
  }
 }
#endif
}
