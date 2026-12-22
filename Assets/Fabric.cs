using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using W=UnityEngine.Vector4;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 // Local Z points toward the front door. All faces share the town atlas.
 // Shell, silhouette and railings are collected separately so withdrawing
 // small details never has to unload a street or change its collision map.
 const int lime=1,clay=2,quay=3,tileRoof=4,shopGlass=5,alloy=6,neon=7,weatherboard=8,trackSlab=9;
 const int windowRow=10,industrialSheet=20,portalGlass=21,streetTile=22,parkFloor=23;
 const int facadeSign=64;
 static Color32 Pigment(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
 sealed class Fabric{
  readonly List<V> xyz=new List<V>(),norms=new List<V>();
  readonly List<int> tri=new List<int>();
  readonly List<Color32> paint=new List<Color32>();
  readonly List<W> tex=new List<W>();
  public int Count=>xyz.Count;
  public void Quad(int mat,int color,V a,V b,V c,V d,float u,float v,float seed=0,bool triangle=false,float outer=float.NaN){
   if(float.IsNaN(outer))outer=seed;
   int i=xyz.Count;
   V normal=V.Cross(b-a,c-a).normalized;
   Color32 ink=Pigment(color);
   xyz.Add(a);xyz.Add(b);xyz.Add(c);
   norms.Add(normal);norms.Add(normal);norms.Add(normal);
   paint.Add(ink);paint.Add(ink);paint.Add(ink);
   tex.Add(new W(0,0,mat,seed));tex.Add(new W(0,v,mat,seed));tex.Add(new W(u,0,mat,outer));
   tri.Add(i);tri.Add(i+1);tri.Add(i+2);
   if(!triangle){
    xyz.Add(d);norms.Add(normal);paint.Add(ink);tex.Add(new W(u,v,mat,outer));
    tri.Add(i+2);tri.Add(i+1);tri.Add(i+3);
   }
  }
  public void Shade(V a,V b,V c,V d){
   int i=norms.Count-4;
   norms[i]=a;norms[i+1]=b;norms[i+2]=c;norms[i+3]=d;
  }
  public void Plane(int mat,int c,V point,V right,V up,float across=1,float rise=1,float seed=0){
   V p=point-(right+up)*.5f;
   Quad(mat,c,p,p+up,p+right,p+right+up,across,rise,seed);
  }
  public void Box(int mat,int c,V p,V size,Q q,bool baseFace=true){
   V x=q*V.right*size.x,y=q*V.up*size.y,z=q*V.forward*size.z;
   Plane(mat,c,p+z*.5f,-x,y,size.x,size.y);
   Plane(mat,c,p-z*.5f,x,y,size.x,size.y);
   Plane(mat,c,p+x*.5f,z,y,size.z,size.y);
   Plane(mat,c,p-x*.5f,-z,y,size.z,size.y);
   Plane(mat,c,p+y*.5f,x,z,size.x,size.z);
   if(baseFace)Plane(mat,c,p-y*.5f,x,-z,size.x,size.z);
  }
  public void Slab(int mat,int c,float x,float y,float z,float w,float h,float d){
   Box(mat,c,new V(x,y,z),new V(w,h,d),Q.identity);
  }
  public void Beam(int mat,int c,V a,V b,float w,float h){
   V f=b-a;var axis=Q.LookRotation(f,Abs(f.normalized.y)>.987f?V.right:V.up);
   Box(mat,c,(a+b)*.5f,new V(w,h,f.magnitude+.014f),axis);
  }
  public void Disc(int mat,int tint,V point,V right,V up,float radius,int edges=24){
   var n=V.Cross(up,right).normalized;
   int start=xyz.Count;
   for(int j=-1;j<edges;j++){
    float a=2*PI*j/edges;
    float x=j==-1?0:Cos(a),y=j==-1?0:Sin(a);
    xyz.Add(point+right*(radius*x)+up*(radius*y));
    norms.Add(n);paint.Add(Pigment(tint));tex.Add(new W(.5f+x*.5f,.5f+y*.5f,mat,0));
    if(j<0)continue;
    tri.Add(start);tri.Add(start+1+(j+1)%edges);tri.Add(start+1+j);
   }
  }
  public void Tube(int mat,int c,V start,V end,float r1,float r2,int edges=14,bool caps=true){
   V axis=(end-start).normalized;
   if(axis.sqrMagnitude<.5f)return;
   V x=V.Cross(axis,Abs(axis.y)>.97f?V.right:V.up).normalized,y=V.Cross(axis,x);
   float leg=(end-start).magnitude;
   for(int j=0;j<edges;j++){
    float a=2*PI*j/edges,b=2*PI*(j+1)/edges;
    V s=x*Cos(a)+y*Sin(a),t=x*Cos(b)+y*Sin(b);
    Quad(mat,c,start+s*r1,start+t*r1,end+s*r2,end+t*r2,leg,2*PI*r1/edges);
   }
   if(!caps)return;
   if(r1>.002f)Disc(mat,c,start,x,y,r1,edges);
   if(r2>.002f)Disc(mat,c,end,-x,y,r2,edges);
  }
  public Mesh Finish(string name){
   if(xyz.Count==0)return null;
   var m=new Mesh{name=name};
   if(xyz.Count>65000)m.indexFormat=IndexFormat.UInt32;
   m.SetVertices(xyz);m.SetNormals(norms);m.SetColors(paint);m.SetUVs(0,tex);m.SetTriangles(tri,0);
   m.UploadMeshData(true);
   return m;
  }
 }
 static int StableLot(V p,int s=0){
  unchecked{
   uint n=(uint)(RoundToInt(p.x*17)*73856093^RoundToInt(p.z*11)*19349663^s*83492791);
   n^=n>>16;n*=0x7feb352d;n^=n>>15;n*=0x846ca68b;n^=n>>16;
   return (int)(n&0x7fffffffu);
  }
 }
 enum Form{Arcade,Balcony,Marble,Sky,Inn,Chalet,Loft,Market,Hangar,Expo,Cottage,LoftGarden}
 struct BlockFace {
  public Form style;
  public int floors,number,window;
  public BlockFace(Form f,int n,int alt){style=f;floors=n;number=alt;window=0;}
  public int Id=>((int)style*100+floors)*16+number*4+window;
  public float Bay=>style==Form.Sky||style==Form.Marble?3.88f:style==Form.Hangar?4.97f:3.37f;
  public float Height=>Bay*floors;
  public float W=>style switch{Form.Hangar=>36,Form.Market=>28,Form.Sky=>23,Form.Cottage=>13,Form.Loft=>23,Form.Expo=>30,_=>18};
  public float D=>style switch{Form.Hangar=>24,Form.Market=>25,Form.Sky=>20,Form.Cottage=>11,Form.Loft=>19,Form.Expo=>21,_=>14};
  public bool Sloped=>style==Form.Chalet||style==Form.Cottage||style==Form.Arcade||style==Form.Inn&&number%2==0;
  public bool Commerce=>style==Form.Arcade||style==Form.Market||style==Form.Inn||style==Form.Expo||style==Form.LoftGarden;
  public bool Office=>style==Form.Sky||style==Form.Marble||style==Form.Expo;
  public bool Works=>style==Form.Hangar||style==Form.Loft;
 }
 struct Parcel {
  public Matrix4x4 transform;
  public V position;
  public float size;
 }
#if !RR_BOT
 sealed class FacadeGroup {
  public readonly List<Parcel> list=new List<Parcel>(16);
  public PlantDraw shell,trim,hardware;
 }
 readonly Dictionary<int,FacadeGroup> catalogue=new Dictionary<int,FacadeGroup>();
 readonly Dictionary<int,Fabric> townLots=new Dictionary<int,Fabric>();
 readonly Dictionary<int,Fabric> finishLots=new Dictionary<int,Fabric>();
 Material facadePaint;
 Fabric Trimwork(V p){
  int tag=Cell(FloorToInt(p.x/104),FloorToInt(p.z/104));
  if(!finishLots.TryGetValue(tag,out var book))finishLots[tag]=book=new Fabric();
  return book;
 }
 Fabric Blocks(V p){
  int tag=Cell(FloorToInt(p.x/154),FloorToInt(p.z/154));
  if(!townLots.TryGetValue(tag,out var book))townLots[tag]=book=new Fabric();
  return book;
 }
 void StreetSign(V point,Q yaw,int i,float width,float height,bool electric){
  Blocks(point).Plane(facadeSign+i,0xffffff,point,yaw*V.left*width,V.up*height,1,1,electric?1:0);
 }
 void OpenShops(){
  var material=new Material(Resources.Load<Shader>("Townscape")){enableInstancing=true};
  string[] source={"Shopfront","Interiors","CityPosters","ClayBrick","Rooftile","Limewall","QuayStone","DeckConcrete","PineBark","CrackedYard"};
  foreach(string map in source)material.SetTexture("_"+map,Resources.Load<Texture2D>(map));
  mats["Townscape"]=facadePaint=material;
  var detail=mats["Town trim"]=new Material(material);
  detail.SetFloat("_Cut",1);
  FlushStreets();
 }
 void FlushStreets(){
  foreach(var kv in townLots){
   Mesh mesh=kv.Value.Finish("Street "+kv.Key);
   if(mesh)Surface("Townscape",mesh,true);
  }
  townLots.Clear();
  foreach(var kv in finishLots){
   Mesh mesh=kv.Value.Finish("Front garden "+kv.Key);
   if(mesh)Surface("Town trim",mesh,true);
  }
  finishLots.Clear();
 }
 void PlaceHouse(V at,Q rotation,float width,float depth,BlockFace design){
  if(!catalogue.TryGetValue(design.Id,out var group)){
   Fabric a=new Fabric(),b=new Fabric(),c=new Fabric();
   Elevation(design,a,b,c);
   group=new FacadeGroup();
   PlantDraw MakeBatch(Fabric book,int band){
    Mesh m=book.Finish(design.style+" "+design.Id+" L"+band);
    if(!m)return null;
    var coat=new Material(facadePaint){enableInstancing=true};
    coat.SetFloat("_Cut",band);
    return new PlantDraw{mesh=m,material=coat,shadow=band==2?ShadowCastingMode.Off:ShadowCastingMode.On};
   }
   group.shell=MakeBatch(a,0);group.trim=MakeBatch(b,1);group.hardware=MakeBatch(c,2);
   catalogue.Add(design.Id,group);
  }
  group.list.Add(new Parcel{transform=Matrix4x4.TRS(at,rotation,new V(width/design.W,1,depth/design.D)),
   position=at+V.up*(design.Height*.5f),size=1+Max(Max(width,depth),design.Height)*.81f});
 }
 void DrawBuildings(Camera camera,bool panoramic){
  V p=camera.transform.position;
  float edge=Min(sight[range],camera.farClipPlane+37),trim=quality==0?132:quality==1?263:427;
  float bits=quality==0?41:quality==1?108:187;
  Shader.SetGlobalVector("_RRTownRange",new W(edge,trim,bits,0));
  foreach(var a in catalogue.Values){
   var row=a.list;
   for(int j=0;j<row.Count;j++){
    var r=row[j];
    float sq=(r.position-p).sqrMagnitude;
    if(sq>(edge+r.size)*(edge+r.size))continue;
    if(!panoramic&&sq>213*213&&!GeometryUtility.TestPlanesAABB(clipping,new Bounds(r.position,V.one*(r.size*2))))continue;
    a.shell.Add(camera,r.transform);
    if(sq<(trim+r.size)*(trim+r.size))a.trim?.Add(camera,r.transform);
    if(sq<(bits+r.size)*(bits+r.size))a.hardware?.Add(camera,r.transform);
   }
   a.shell.Render(camera);a.trim?.Render(camera);a.hardware?.Render(camera);
  }
 }
#endif
}
