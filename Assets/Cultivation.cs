using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals{
 // A single oriented rectangle defines the far ground pattern, individual
 // plants and the wood line. Access strips separate adjacent plots.
 readonly struct Furrow {
  public readonly V center,across,axis;
  public readonly float half,length;
  public readonly int crop;
  public Furrow(V at,V dir,float x,float z,int k){
   center=Flat(at);axis=dir;across=V.Cross(V.up,dir);half=x;length=z;crop=k;
  }
  public bool Contains(V v,float d){
   float x=v.x-center.x,z=v.z-center.z;
   return Abs(across.x*x+across.z*z)<half+d&&Abs(axis.x*x+axis.z*z)<length+d;
  }
  public V At(float x,float z)=>center+across*x+axis*z;
 }
 readonly Dictionary<int,List<int>> farms=new Dictionary<int,List<int>>();
 readonly List<Furrow> rows=new List<Furrow>();
 readonly List<V> dairy=new List<V>();
 int livestockBarns,orchardCount,silos,bales;
 bool Ploughed(V p,float d=1.53f){
  if(!farms.TryGetValue(Cell(Tile(p.x),Tile(p.z)),out var list))return false;
  foreach(int i in list)if(rows[i].Contains(p,d))return true;
  return false;
 }
 bool FarmAccess(V p,float range){
  if(p.x< -1088||p.x>11080||Abs(p.z)>9860||Height(p.x,p.z)>319)return false;
  if(Abs(p.x-4700)<673&&Abs(p.z-1110)<337||Abs(p.x-7550)<466&&Abs(p.z+3060)<465)return false;
  return !Reserved(p)&&!WaterMargin(p,2.2f)&&Clearance(p)>range&&UrbanRoad(p.x,p.z)<.2f;
 }
 bool LayField(Furrow plot){
  if(!FarmAccess(plot.center,15)||Ploughed(plot.center,5)||OccupiedPlot(plot.center,4))return false;
  int nx=CeilToInt(plot.half*.245f),nz=CeilToInt(plot.length*.245f);
  float low=999,high=-999;
  for(int i=0;i<=nx;i++)for(int j=0;j<=nz;j++){
   V p=plot.At((2f*i/nx-1)*plot.half,(2f*j/nz-1)*plot.length);
   if(!FarmAccess(p,6.38f)||Ploughed(p,10.37f)||OccupiedPlot(p,4.17f))return false;
   float y=Height(p.x,p.z);
   low=Min(low,y);high=Max(high,y);
   if(high-low>31||Up(p).y<(plot.crop==1?.942f:.965f))return false;
  }
  int id=rows.Count;
  Insert(farms,id,plot.center,plot.half+plot.length+17);
  rows.Add(plot);
  int k=plot.crop;
  if(k==4){
   for(float s=-plot.length+5.9f;s<plot.length-3.3f;s+=7.7f)
    for(float b=-plot.half+4.45f;b<plot.half-3.1f;b+=6.45f){
     V p=plot.At(b,s);
     int variant=StableLot(p,8);
     if(variant%43==0)continue;
     float h=3.131f+variant%18*.056f;
     p=AtPaving(p,-.086f);
     RegisterSolid(p,"tree",.134f,0,0,0);
     Sow(new Plant(p,variant%8==0?11:5,h,h*1.25f,variant%358));
     orchardCount++;
    }
  }else if(k==5){
   for(int s=0;s<5+id%7;s++){
    V p=plot.At(Sin(s*43+id)*plot.half*.77f,Cos(s*4+id)*plot.length*.76f);
    if(OccupiedPlot(p,1.391f))continue;
    Hay(p,plot.axis);
   }
  }else if(k==1){
   // Rows grow between short paired stakes. Upper wires run away from
   // the access road. Roots are projected from the same lane spacing.
   for(float x=-plot.half+2.5f;x<=plot.half-1.78f;x+=3.8125f){
    V prev=V.zero;
    for(float z=-plot.length+2;z<=plot.length-1.5f;z+=8){
     V p=AtPaving(plot.At(x,z));
     RegisterSolid(p,"trellis",.064f,0,0,0);
#if !RR_BOT
     var book=Trimwork(p);
     book.Beam(0,0x8A704A,p-V.up*.28f,p+V.up*1.54f,.098f,.097f);
     if(prev!=V.zero)book.Beam(alloy,0x4D5352,p+V.up*1.197f,prev+V.up*1.197f,.021f,.019f);
     prev=p;
#endif
    }
   }
  }
  return true;
 }
 void Hay(V p,V f){
  p=AtPaving(p,.605f);
  RegisterSolid(p,"hay",.733f,.674f,Q.LookRotation(f).eulerAngles.y,0);bales++;
#if !RR_BOT
  V side=V.Cross(V.up,f);
  var b=Blocks(p);var trim=Trimwork(p);
  float r=.685f;
  for(int i=0;i<14;i++){
   float a=i*(PI/7),t=a+PI/7;
   V s=V.up*Sin(a)+side*Cos(a),e=V.up*Sin(t)+side*Cos(t);
   V lo=p-f*.69f,hi=p+f*.69f;
   b.Quad(41,0xC89C54,lo+s*r,lo+e*r,hi+s*r,hi+e*r,.91f,.36f);
   for(int j=-1;j<=1;j+=2)trim.Beam(0,0xA18348,p+f*j*.471f+s*(r+.01f),p+f*j*.471f+e*(r+.01f),.034f,.042f);
  }
  for(int s=-1;s<=1;s+=2)b.Disc(42,0xD7B56A,p+f*s*.692f,-side*s,V.up,r,14);
#endif
 }
 void SeedField(Route road,float distance,int side,int crop,int seed){
  V p=StreetAt(road,distance,1,out V along,out _);
  V outwards=V.Cross(V.up,along)*side;
  float half=41.4f+seed%23,length=crop==4?25.3f+seed%8:36.1f+seed%29;
  for(int attempt=0;attempt<6;attempt++){
   float setback=road.width+10+(attempt==1?22:attempt==2?14:attempt==3?68:attempt==4?115:attempt==5?38:0);
   if(attempt==3){half=31+seed%8;length=24.93f+seed%16;}
   var focus=p+outwards*(length+setback);
   var lot=new Furrow(focus,outwards,half,length,crop);
   if(LayField(lot)){
    if(half>35&&seed%4==0)Fence(lot.At(-half+4,-length-1.92f),lot.At(half-9,-length-1.91f),2,.95f);
    if(attempt==0&&seed%5==1)
     LayField(new Furrow(focus+outwards*(length*2+13),outwards,half,length,crop==1?3:crop==4?2:0));
    return;
   }
   half*=.801f;length*=.827f;
  }
 }
 void Agriculture(){
  void OrchardRoad(int id,int crop,float spacing,float start=129){
   Route r=routes[id];
   float d=Extent(r);
   for(float m=start;m<d-95;m+=spacing){
    int seed=StableLot(XZ(m,id))%45672;
    int sign=(seed%2)*2-1;
    int type=seed%4==1?(crop+1)%6:seed%6==0?5:crop;
    SeedField(r,m,sign,type,seed+113);
    if(seed%9<6)SeedField(r,m+26,-sign,(type+3)%6,seed+73);
   }
  }
  // Olive groves on the southern ebb, grains on the flat western
  // terraces, sunflowers beside Girasole and vines near Barolo.
  OrchardRoad(128,0,171);OrchardRoad(127,2,275);
  OrchardRoad(130,2,232);OrchardRoad(131,2,208);OrchardRoad(132,1,179);
  OrchardRoad(133,5,326);OrchardRoad(134,0,211);OrchardRoad(135,5,312);
  OrchardRoad(136,2,217);OrchardRoad(137,2,184);OrchardRoad(155,2,271);
  OrchardRoad(156,4,297);OrchardRoad(157,0,285);OrchardRoad(163,0,205);
  OrchardRoad(166,4,214);OrchardRoad(169,2,311);OrchardRoad(170,2,265);
  OrchardRoad(172,0,202);OrchardRoad(173,1,197);OrchardRoad(174,1,233);
  OrchardRoad(175,4,197);OrchardRoad(176,0,214);
  OrchardRoad(190,3,172);OrchardRoad(191,3,194);OrchardRoad(192,1,213);
  OrchardRoad(193,4,161);OrchardRoad(197,0,276);OrchardRoad(198,5,222);
  OrchardRoad(199,2,268);OrchardRoad(200,5,267);OrchardRoad(210,4,190);
  for(int i=0;i<villages.Count;i++){
   var a=villages[i];if(i==3||i==9||i==10)continue;
   OrchardRoad(a.street,i==12?1:i==11?3:i%6,147,85);
  }
  Steadings();
  int[] totals=new int[6];
  float area=0;
  foreach(var f in rows){totals[f.crop]++;area+=f.half*f.length*.0004f;}
  Debug.Log($"CROPS fields={rows.Count} ha={area:F2} types={string.Join("/",totals)} olives={orchardCount} rolls={bales} barns={livestockBarns} silos={silos}");
#if !RR_BOT
  MarkFields();
#endif
 }
#if !RR_BOT
 const int PlotStep=10,RowsWide=1280,RowsTall=2000;
 void MarkFields(){
  var lookup=new Texture2D(RowsWide,RowsTall,TextureFormat.R16,false,true){
   name="Crop index",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Point};
  var markers=new ushort[RowsWide*RowsTall];
  const int width=128,height=64;
  if(rows.Count>=width*height/2)throw new System.InvalidOperationException("Field atlas dimensions");
  var shapes=new Texture2D(width,height,TextureFormat.RGBAFloat,false,true){
   name="Field boundaries",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Point};
  Color[] curve=new Color[width*height];
  for(int j=0;j<rows.Count;j++){
   var f=rows[j];
   int slot=j+1;
   curve[slot*2]=new Color(f.center.x,f.center.z,f.across.x,f.across.z);
   curve[slot*2+1]=new Color(f.half,f.length,f.crop,.92f+StableLot(f.center)%17*.01f);
   int x=FloorToInt((f.center.x-OriginX)/PlotStep),z=FloorToInt((f.center.z-OriginZ)/PlotStep);
   int n=CeilToInt((f.length+f.half)*.1f)+2;
   for(int a=Max(0,x-n);a<=Min(RowsWide-1,x+n);a++)for(int b=Max(0,z-n);b<=Min(RowsTall-1,z+n);b++){
    V q=XZ(OriginX+a*PlotStep+5,OriginZ+b*PlotStep+5);
    if(f.Contains(q,7.3f))markers[b*RowsWide+a]=(ushort)slot;
   }
  }
  shapes.SetPixels(curve);shapes.Apply(false,true);
  lookup.SetPixelData(markers,0);lookup.Apply(false,true);
  Shader.SetGlobalTexture("_RRParcel",lookup);Shader.SetGlobalTexture("_RRPlot",shapes);
 }
 void OpenSeedBank(){
  var art=Resources.Load<Texture2D>("Crops");
  var shader=Resources.Load<Shader>("Woodland");
  for(int i=0;i<4;i++)for(int lod=0;lod<2;lod++){
   var m=new Mesh{name="Crops "+i+" L"+lod};
   var v=new List<V>();var normal=new List<V>();var dye=new List<Color32>();var st=new List<V>();var tri=new List<int>();
   // Mesh axes follow the planted rows. Each stem group draws its thin
   // profile as well, so an oblique viewpoint does not erase whole rows.
   void Row(float x,float z,float w,float angle,float h,int shade){
    int start=v.Count;
    V side=XZ(Sin(angle),Cos(angle));
    V n=V.Cross(V.up,side);
    for(int j=0;j<4;j++){
     float u=j%2,y=j/2;
     v.Add(XZ(x,z)+side*((u-.5f)*w)+V.up*(y*h-.067f));
     normal.Add((V.up*(.619f+y)+n*.214f).normalized);
     st.Add(new V((i%2+.002f+u*.996f)*.5f,(1-i/2+.002f+y*.996f)*.5f,1.62f));
     dye.Add(Pigment(shade));
    }
    tri.Add(start);tri.Add(start+2);tri.Add(start+1);
    tri.Add(start+2);tri.Add(start+3);tri.Add(start+1);
   }
   int cards=lod==0?i==1?3:7:i==1||i==3?2:4;
   for(int j=0;j<cards;j++){
    float x=(j-(cards-1)*.5f)/(cards-1)*(i==1?.135f:i==3?.502f:.896f);
    float angle=i==0||i==2?.364f:.143f;
    Row(x,Sin(4.6f*j)*.038f,1.24f,Sin(j*7)*angle,.931f+Cos(j*3)*.084f,
      i==0?j%2==0?0x989582:0x817B68:i==3?0xB6AE91:j%2==0?0xBFBAB1:0xB6B0AA);
   }
   for(int j=0;j<(lod==0?3:1);j++)
    Row(.026f,lod==0?(j-1)*.317f:0,i==1?.366f:i==3?.794f:1.135f,1.546f,.94f,i==0?0x948461:0xB9B59E);
   m.SetVertices(v);m.SetNormals(normal);m.SetColors(dye);m.SetUVs(0,st);m.SetTriangles(tri,0);
   m.bounds=new Bounds(V.up*.48f,new V(2.12f,2.413f,2.17f));m.UploadMeshData(true);
   var coat=new Material(shader){enableInstancing=true,mainTexture=art};
   coat.SetFloat("_Species",17+i);coat.SetFloat("_Band",lod);
   greenery[(17+i)*3+lod]=new PlantDraw{mesh=m,material=coat};
  }
 }
 // Harvest a cell at a time as the active region follows the car.
 // Restrict loops to the intersection of the tile and the field.
 void SowField(int x,int z,List<Plant> group){
  V mid=XZ(x*plot+plot*.5f,z*plot+plot*.5f);
  if(!farms.TryGetValue(Cell(Tile(mid.x),Tile(mid.z)),out var ids)){
   bool possible=false;
   for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
    if(farms.ContainsKey(Cell(Tile(mid.x+i*plot*.5f),Tile(mid.z+j*plot*.5f))))possible=true;
   if(!possible)return;
  }
  // A cell can touch two fields. Project each corner in farm coordinates.
  foreach(var f in rows){
   if(f.crop>=4||!f.Contains(mid,35))continue;
   float a=V.Dot(mid-f.center,f.across),b=V.Dot(mid-f.center,f.axis);
   float spacing=f.crop==1?3.8125f:f.crop==3?2.576f:2.78125f;
   float row=f.crop==1?2.87f:f.crop==3?2.54f:2.716f;
   float x0=-f.half+(f.crop==1?2.5f:1.916f),z0=-f.length+2.043f;
   float yaw=Q.LookRotation(f.axis).eulerAngles.y;
   float h=f.crop==1?1.69f:f.crop==3?1.805f:f.crop==0?1.338f:1.082f;
   int i0=Max(0,FloorToInt((a-35-x0)/spacing)),j0=Max(0,FloorToInt((b-35-z0)/row));
   for(int i=i0;x0+i*spacing<Min(f.half-1.78f,a+35);i++)for(int j=j0;z0+j*row<Min(f.length-1.736f,b+35);j++){
    V p=f.At(x0+i*spacing,z0+j*row);
    if(p.x<plot*x||p.x>=plot*(x+1)||p.z<plot*z||p.z>=plot*(z+1))continue;
    int seed=StableLot(p,9);
    if(f.crop!=1){
     p+=f.axis*(seed%19-9)*.026f;
     p+=f.across*((seed>>6)%15-7)*(f.crop==3?.008f:.016f);
    }
    p=AtPaving(p);
    float bend=f.crop==1?.046f:f.crop==3?1.237f:3.1f;
    group.Add(new Plant(p,f.crop+17,h*(.874f+seed%17*.014f),row*(f.crop==0||f.crop==2?1.095f:1),yaw+((seed>>7)%17-8)*bend));
   }
  }
 }
#endif
}
