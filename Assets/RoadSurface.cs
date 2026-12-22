using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using UV=UnityEngine.Vector4;
using static UnityEngine.Mathf;
public partial class Rivals {
 // One terrain skin. Negative distance is asphalt, the outer bands are curb and shoulder.
 // Intersections take the union of all the road corridors, including rounded endpoints.
 float UrbanRoad(float x,float z) {
  if(x<135)return 0;
  if(x<1435&&Abs(z)<535)return SmoothStep(0,1,Min(Min(x-135,1435-x),535-Abs(z))*.05f);
  for(int j=0;j<suburbs.Length;j++){
   float margin=Min(326-Abs(x-suburbs[j].x),360-Abs(z-suburbs[j].z));
   if(margin>0)return SmoothStep(0,1,margin/20);
  }
  return 0;
 }
 float DrivePad(float x,float z) {
  float pad=8;
  for(int j=0;j<garages.Length;j++){
   V g=garages[j];
   float dx=x-g.x,dz=z-g.z;
   if(Abs(dx)>32||Abs(dz)>32)continue;
   V f=Flat(exits[j]-g).normalized;
   pad=Min(pad,Max(Abs(dx*f.z-dz*f.x)-10.2f,Abs(dx*f.x+dz*f.z-6)-12));
  }
  return Max(-8,pad);
 }
 static float PavedGrade(float d,float town,float apron){
  float urban=town*SmoothStep(0,1,apron*.5f);
  float height=Lerp(.015f,Lerp(-.034f,.063f,urban),SmoothStep(0,1,d*.86f));
  float edge=Max(Lerp(1.3f,4.9f,town)-d,-apron);
  return Lerp(-.118f,Lerp(height,.015f,SmoothStep(0,1,1-apron)),SmoothStep(0,1,(edge+2)*.5f));
 }
 float PavementLift(V point){
  return PavedGrade(Clearance(point),UrbanRoad(point.x,point.z),DrivePad(point.x,point.z));
 }
 const int AcrossTiles=32,DownTiles=50,Cells=40,Pitch=Cells*4+1;
 const int OriginX=-1600,OriginZ=-10000;
 const float SubStep=2.5f;
 const int sizeX=Cells*AcrossTiles,sizeZ=Cells*DownTiles;
 readonly byte[] groundDetail=new byte[sizeX*sizeZ];
 int Divisions(int a,int b) {
  if(a<0||b<0||a>=sizeX||b>=sizeZ)return 1;
  if(groundDetail[b*sizeX+a]!=0)return 4;
  return a<40||a<520&&b>=800&&b<1160?2:1;
 }
 void EdgeParts(int a,int b,int n,out int left,out int right,out int top,out int bottom){
  left=right=top=bottom=1;
  if(n==4)return;
  left=Max(1,Divisions(a-1,b)/n);right=Max(1,Divisions(a+1,b)/n);
  top=Max(1,Divisions(a,b+1)/n);bottom=Max(1,Divisions(a,b-1)/n);
 }
 static bool FanCell(int u,int v,int n,int left,int right,int top,int bottom)=>
  u==0&&left>1||u==n-1&&right>1||v==0&&bottom>1||v==n-1&&top>1;

 // Direct-mapped 80 m window. The player and tyre tracks reuse the same
 // terrain vertices without keeping a CPU copy of every rendered tile.
 struct SurfaceVertex { public int id;public float height; }
 readonly SurfaceVertex[] groundCache=new SurfaceVertex[32*32];
 float VertexHeight(int x,int z){
  int id=1+x+z*(sizeX*4+1);
  ref var entry=ref groundCache[(x&31)+((z&31)<<5)];
  if(entry.id!=id){
   V p=XZ(OriginX+x*SubStep,OriginZ+z*SubStep);
   entry.height=RoadLevel(p.x,p.z)+PavementLift(p);entry.id=id;
  }
  return entry.height;
 }
 float SurfaceHeight(V point){
  if(Jetty(point,out float deck))return deck;
  float top=PlaneAt(point);
  float cut=landform.Cut(point.x,point.z,out float margin);
  return (margin>BridgeEdge?top-cut:top)+FloorRise(point);
 }
 float PlaneAt(V point){
  int a=Min(sizeX-1,Max(0,FloorToInt(point.x/10)-OriginX/10));
  int b=Min(sizeZ-1,Max(0,FloorToInt(point.z/10)-OriginZ/10));
  int n=Divisions(a,b),s=4/n;
  float fx=Clamp((point.x-(OriginX+a*10))/(s*SubStep),0,n);
  float fz=Clamp((point.z-(OriginZ+b*10))/(s*SubStep),0,n);
  int u=Min(n-1,FloorToInt(fx)),v=Min(n-1,FloorToInt(fz));
  int x=a*4+u*s,z=b*4+v*s;
  fx-=u;fz-=v;
  EdgeParts(a,b,n,out int left,out int right,out int top,out int bottom);
  if(!FanCell(u,v,n,left,right,top,bottom)){
   float nw=VertexHeight(x,z+s),se=VertexHeight(x+s,z);
   if(fx+fz<=1)return VertexHeight(x,z)*(1-fx-fz)+nw*fz+se*fx;
   return VertexHeight(x+s,z+s)*(fx+fz-1)+nw*(1-fx)+se*(1-fz);
  }
  // Project the sample from the fan centre onto its boundary segment.
  // Both interpolations are linear within the exact triangle used by Fan.
  float center=VertexHeight(x+s/2,z+s/2),dx=fx-.5f,dz=fz-.5f;
  float radius=2*Max(Abs(dx),Abs(dz));
  if(radius==0)return center;
  bool vertical=Abs(dx)>Abs(dz);
  int parts;
  if(vertical){
   if(dx>0){x+=s;parts=u==n-1?right:1;}else parts=u==0?left:1;
  }else{
   if(dz>0){z+=s;parts=v==n-1?top:1;}else parts=v==0?bottom:1;
  }
  float t=Clamp(.5f+(vertical?dz:dx)/radius,0,1)*parts;
  int i=Min(parts-1,FloorToInt(t)),step=s/parts;
  int sx=vertical?0:step,sz=vertical?step:0;
  x+=sx*i;z+=sz*i;
  return Lerp(center,Lerp(VertexHeight(x,z),VertexHeight(x+sx,z+sz),t-i),radius);
 }
 struct RoadSample {
  public float d,other,across,along,width;
  public int owner;
 }
 // Stamp only the small bounds of each segment, once per tile it touches.
 // 'other' is the closest DIFFERENT street, which masks markings at junctions.
 static void Stamp(RoadSample[] field,int x0,int z0,Edge e,float traveled){
  float pad=e.width+9;
  float x=e.a.x-x0,z=e.a.z-z0;
  int firstX=Max(0,CeilToInt((Min(x,e.b.x-x0)-pad)/SubStep));
  int lastX=Min(Pitch-1,FloorToInt((Max(x,e.b.x-x0)+pad)/SubStep));
  int firstZ=Max(0,CeilToInt((Min(z,e.b.z-z0)-pad)/SubStep));
  int lastZ=Min(Pitch-1,FloorToInt((Max(z,e.b.z-z0)+pad)/SubStep));
  for(int j=firstZ;j<=lastZ;j++){
   float dz=z0+SubStep*j-e.a.z;
   for(int i=firstX;i<=lastX;i++){
    float dx=x0+SubStep*i-e.a.x;
    float distance=e.Margin(dx,dz,out float travel);
    ref var s=ref field[i+j*Pitch];
    if(distance<s.d){
     if(e.id!=s.owner)s.other=s.d;
     s.owner=e.id;s.d=distance;s.across=dx*e.dir.z-dz*e.dir.x;
     s.along=traveled+travel;s.width=e.width;
    }else if(e.id!=s.owner&&distance<s.other)s.other=distance;
   }
  }
 }
 void MarkSurfaceDetail(List<int>[] coverage){
  // Follow the spiral mine ramp and the private connector to San Carlo.
  for(int z=-3400;z< -2710;z+=10)for(int x=7160;x<7900;x+=10)
   groundDetail[(z-OriginZ)/10*sizeX+(x-OriginX)/10]=4;
  for(int z=1130;z<1400;z+=10)for(int x=4470;x<4510;x+=10)
   groundDetail[(z-OriginZ)/10*sizeX+(x-OriginX)/10]=4;
  for(int j=0;j<landform.beds.Length;j++){
   if(landform.beds[j]==null)continue;
   int x=j%Highlands.U*10,z=j/Highlands.U*10;
   for(int b=z;b<z+10;b++)for(int a=x;a<x+10;a++)groundDetail[b*sizeX+a]=4;
  }
  for(int j=0;j<edges.Count;j++){
   Edge e=edges[j];
   float reach=e.width+15+e.len*.5f;
   V mid=(e.a+e.b)*.5f;
   int lx=Max(0,FloorToInt((mid.x-reach-OriginX)*.1f)),ux=Min(sizeX-1,FloorToInt((mid.x+reach-OriginX)*.1f));
   int lz=Max(0,FloorToInt((mid.z-reach-OriginZ)*.1f)),uz=Min(sizeZ-1,FloorToInt((mid.z+reach-OriginZ)*.1f));
   for(int b=lz;b<=uz;b++)for(int a=lx;a<=ux;a++){
    float dx=a*10+5+OriginX-mid.x,dz=b*10+5+OriginZ-mid.z;
    if(dx*dx+dz*dz<=reach*reach)groundDetail[b*sizeX+a]=4;
   }
   if(coverage==null)continue;
   for(int b=lz/Cells;b<=uz/Cells;b++)for(int a=lx/Cells;a<=ux/Cells;a++){
    int k=b*AcrossTiles+a;
    if(coverage[k]==null)coverage[k]=new List<int>();
    coverage[k].Add(j);
   }
  }
  // A garage can sit on the opposite side of a tile seam from its access road.
  foreach(V g in garages){
   int x=FloorToInt((g.x-OriginX)*.1f),z=FloorToInt((g.z-OriginZ)*.1f);
   for(int b=Max(0,z-3);b<=Min(sizeZ-1,z+3);b++)for(int a=Max(0,x-3);a<=Min(sizeX-1,x+3);a++){
    int k=b/Cells*AcrossTiles+a/Cells;
    if(coverage!=null&&coverage[k]==null)coverage[k]=new List<int>();
    groundDetail[b*sizeX+a]=4;
   }
  }
 }
 void TerrainTiles(){
#if RR_BOT
  MarkSurfaceDetail(null);
#else
  var countryside=new Material(Resources.Load<Shader>("Regional")){name="Meadows and escarpments"};
  void Channel(Material target,string prop,string resource){
   var map=Resources.Load<Texture2D>(resource);
   if(!map)throw new System.InvalidOperationException(resource);
   map.anisoLevel=8;target.SetTexture("_"+prop,map);
  }
  Channel(countryside,"Meadow","WildSod");Channel(countryside,"Heather","RidgeMoss");
  Channel(countryside,"Rock","Strata");Channel(countryside,"RockRelief","StrataNormal");
  Channel(countryside,"Sand","CoastSand");Channel(countryside,"Snow","AlpineSnow");
  mats["OpenGround"]=countryside;
  var surface=new Material(countryside){name="Paved ground"};
  mats["PavedGround"]=surface;
  surface.EnableKeyword("RR_PAVEMENT");
  Channel(surface,"RoadTex","AsphaltWorn");Channel(surface,"RoadRelief","AsphaltNormal");
  Channel(surface,"RoadMicro","AsphaltORM");Channel(surface,"Second","OldTar");
  Channel(surface,"Walk","DeckConcrete");Channel(surface,"Gravel","TrailDirt");
  Material runway=new Material(surface){name="San Carlo runway"};
  runway.DisableKeyword("RR_PAVEMENT");runway.EnableKeyword("RR_AERODROME");
  mats["FlightDeck"]=runway;
  var coverage=new List<int>[AcrossTiles*DownTiles];
  MarkSurfaceDetail(coverage);
  var arc=new float[edges.Count];
  for(int j=1;j<edges.Count;j++)if(edges[j-1].id==edges[j].id)arc[j]=arc[j-1]+edges[j-1].len;
  var samples=new RoadSample[Pitch*Pitch];
  var indexAt=new int[Pitch*Pitch];
  var positions=new List<V>(Pitch*Pitch);
  var tri=new List<int>(Pitch*Pitch*6);
  var roadInfo=new List<UV>(Pitch*Pitch);
  var paintInfo=new List<UV>(Pitch*Pitch);
  int x0=0,z0=0;bool paved=false;
  int VertexAt(int x,int z){
   int k=x+z*Pitch;
   if(indexAt[k]>0)return indexAt[k]-1;
   int id=positions.Count;indexAt[k]=id+1;
   float east=x0+SubStep*x,north=z0+SubStep*z;
   float lift=-.118f;
   if(paved){
    var s=samples[k];
    float town=UrbanRoad(east,north),apron=DrivePad(east,north);
    lift=PavedGrade(s.d,town,apron);
    roadInfo.Add(new UV(s.d,town,apron,s.other));
    paintInfo.Add(new UV(s.across,s.along,s.width,s.width>0&&s.owner>=0&&routes[s.owner].gravel?1:0));
   }
   positions.Add(new V(east,RoadLevel(east,north)+lift,north));return id;
  }
  void Triangle(int a,int b,int c){tri.Add(a);tri.Add(b);tri.Add(c);}
  // On the low resolution side, reuse every high resolution border vertex.
  // This also stitches the outer edge of one tile to its neighbour.
  void Fan(int center,int x,int z,int dx,int dz,int parts){
   int prev=VertexAt(x,z);
   for(int i=1;i<=parts;i++){
    int next=VertexAt(x+dx*i/parts,z+dz*i/parts);Triangle(center,prev,next);prev=next;
#if RR_VERIFY
    if(checkedFans<512){
     AuditSample(positions,tri,tri.Count-3);
     checkedFans++;
    }
#endif
   }
  }
  for(int tz=0;tz<DownTiles;tz++)for(int tx=0;tx<AcrossTiles;tx++){
   x0=OriginX+tx*400;z0=OriginZ+tz*400;
   bool apronTile=x0<=5250&&x0+400>=4300&&z0<=1394&&z0+400>=953;
   var ids=coverage[tx+AcrossTiles*tz];paved=ids!=null||apronTile;
   positions.Clear();tri.Clear();roadInfo.Clear();paintInfo.Clear();
   System.Array.Clear(indexAt,0,indexAt.Length);
   if(paved){
    var empty=new RoadSample{d=9,other=9,owner=-1};
    for(int i=0;i<samples.Length;i++)samples[i]=empty;
    if(ids!=null)foreach(int k in ids)Stamp(samples,x0,z0,edges[k],arc[k]);
   }
   for(int j=0;j<Cells;j++)for(int i=0;i<Cells;i++){
    int a=tx*Cells+i,b=tz*Cells+j,n=Divisions(a,b),s=4/n;
    EdgeParts(a,b,n,out int left,out int right,out int top,out int bottom);
    for(int v=0;v<n;v++)for(int u=0;u<n;u++){
     int x=i*4+u*s,z=j*4+v*s;
     if(FanCell(u,v,n,left,right,top,bottom)){
      int c=VertexAt(x+s/2,z+s/2);
      Fan(c,x,z,0,s,u==0?left:1);Fan(c,x,z+s,s,0,v==n-1?top:1);
      Fan(c,x+s,z+s,0,-s,u==n-1?right:1);Fan(c,x+s,z,-s,0,v==0?bottom:1);
     }else{
      int lo=VertexAt(x,z),hi=VertexAt(x+s,z+s),nw=VertexAt(x,z+s),se=VertexAt(x+s,z);
      Triangle(lo,nw,se);Triangle(se,nw,hi);
     }
    }
   }
#if RR_VERIFY
   AuditGround(x0,z0,positions,tri,roadInfo,ids,indexAt);
#endif
   if(paved){
    SplitAbutments(tx,tz,positions,tri,roadInfo,paintInfo);
    foreach(var site in RRGrade.Links)if(Abs(site.x-x0-200)<228&&Abs(site.z-z0-200)<240){
     for(int i=0;i<positions.Count;i++){
      V p=positions[i];if(Abs(p.x-site.x)>RRGrade.Throat+4||Abs(p.z-site.z)>36)continue;
      RoadSample s=default;LowerPaint(p.x,p.z,ref s);
      roadInfo[i]=new UV(s.d,0,8,s.other);paintInfo[i]=new UV(s.across,s.along,s.width,0);
     }
    }
   }
   var mesh=new Mesh{name="Terrain "+tx+" "+tz};
   mesh.SetVertices(positions);
   MarkRiverbank(mesh,positions,tx,tz);
   if(paved){mesh.SetUVs(0,roadInfo);mesh.SetUVs(1,paintInfo);}
   mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.UploadMeshData(true);
   Surface(apronTile?"FlightDeck":paved?"PavedGround":"OpenGround",mesh);
  }
#endif
  Swell();Watercourses();Flyovers();CoverPasses();
 }

#if RR_VERIFY
 int inspectedTiles,verifiedLanes,joinedSamples,joinedEnds;
 int checkedSamples,checkedFans;
 float surfaceError;
 void AuditSample(List<V> verts,List<int> tris,int k){
  V a=verts[tris[k]],b=verts[tris[k+1]],c=verts[tris[k+2]];
  V p=a+(b-a)*.25f+(c-a)*.5f;
  float error=Abs(PlaneAt(p)-p.y);
  if(!(error<.001f))Ensure(false,"surface height "+p+" error "+error);
  surfaceError=Max(surfaceError,error);checkedSamples++;
 }
 void AuditGround(int east,int north,List<V> verts,List<int> tris,List<UV> info,List<int> roads,int[] lookup){
  // Exact projected area, all triangles face upward, and every sampled centreline
  // point is inside an asphalt triangle including intersections and tile seams.
  double area=0;
  for(int i=0;i<tris.Count;i+=3){
   V p=verts[tris[i]],u=verts[tris[i+1]]-p,v=verts[tris[i+2]]-p;
   float cross=u.z*v.x-u.x*v.z;
   Ensure(cross>0&&float.IsFinite(p.y),"terrain triangle");area+=cross;
  }
  Ensure(area==320000,"ground coverage "+east+" "+north);
  for(int i=0;i<8;i++)AuditSample(verts,tris,3*(i*(tris.Count/3)/8));
  inspectedTiles++;
  if(roads==null)return;
  foreach(int k in roads){
   var e=edges[k];
   bool first=e.node==0,last=e.node==routes[e.id].path.Length-2;
   if(first||last){
    V end=first?e.a:e.b;
    int cx=FloorToInt((end.x-east)/SubStep),cz=FloorToInt((end.z-north)/SubStep);
    if(cx>=0&&cz>=0&&cx<Pitch-1&&cz<Pitch-1){
     for(int corner=0;corner<4;corner++){
      int id=lookup[(cz+(corner>>1))*Pitch+cx+(corner&1)]-1;
      Ensure(id>=0&&info[id].x<0&&info[id].w<0,"asphalt at meeting "+e.id);
     }
     joinedEnds++;
    }
   }
   V p=(e.a+e.b)*.5f;
   int x=FloorToInt((p.x-east)/SubStep),z=FloorToInt((p.z-north)/SubStep);
   if(x<0||z<0||x>=Pitch-1||z>=Pitch-1)continue;
   bool junction=false;
   for(int i=0;i<4;i++){
    int n=lookup[(z+(i>>1))*Pitch+x+(i&1)]-1;
    Ensure(n>=0&&info[n].x<0,"asphalt coverage "+k);
    junction|=info[n].w<0;
   }
   if(junction)joinedSamples++;
   verifiedLanes++;
  }
 }
 void CheckJunctions(){
  Ensure(inspectedTiles==AcrossTiles*DownTiles&&verifiedLanes==edges.Count&&joinedSamples>0,"road union");
  for(int i=0;i<garages.Length;i++)for(int j=0;j<=16;j++)
   Ensure(PavementLift(V.Lerp(garages[i],exits[i],j/16f))>-.054f,"garage apron");
  Ensure(joinedEnds==routes.Count*2,"joined asphalt count "+joinedEnds);
  Debug.Log("ASPHALT_ENDS "+joinedEnds);
  Debug.Log($"GROUND_PASS tiles={inspectedTiles} pavedSpans={verifiedLanes} junctionSamples={joinedSamples}");
  Ensure(checkedFans>0&&checkedSamples==inspectedTiles*8+checkedFans,"surface samples");
  Debug.Log($"SURFACE_PASS samples={checkedSamples} fans={checkedFans} maxError={surfaceError:F6}");
 }
#endif
}

