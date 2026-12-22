using System.Collections.Generic;
using UnityEngine;
using U=UnityEngine.Vector2;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

public partial class Rivals {
 // Retain bends, flyovers and short ends while culling long straight
 // stretches at sub-pixel error. Bins use the midpoint of spans <= 48 m.
 const float AtlasBin=320;
 readonly Dictionary<int,List<Edge>> mapSections=new Dictionary<int,List<Edge>>();
 readonly List<Edge> onMap=new List<Edge>(2048);
 static int MapBin(float x)=>FloorToInt(x/AtlasBin);
 static bool Trunk(Route r)=>r.id==0||r.width>=8.5f;
 void TraceLanes(){
  mapSections.Clear();
  foreach(var road in routes){
   var path=road.path;
   for(int a=0;a<path.Length-1;){
    int b=a+1;
    while(b<path.Length-1&&b-a<22){
     var next=new Edge(path[a],path[b+1],road.id,road.width);
     if(next.len>48||next.len<.01f)break;
     bool approximate=true;
     for(int j=a+1;j<=b;j++){
      V q=Flat(path[j]);
      if((next.Nearest(q)-q).sqrMagnitude>.42f*.42f){approximate=false;break;}
     }
     if(!approximate)break;
     b++;
    }
    var e=new Edge(path[a],path[b],road.id,road.width);
    V mid=(e.a+e.b)*.5f;
    int key=Cell(MapBin(mid.x),MapBin(mid.z));
    if(!mapSections.TryGetValue(key,out var shelf))mapSections[key]=shelf=new List<Edge>(24);
    if(e.len>.01f)shelf.Add(e);a=b;
   }
  }
 }
 void VisibleLanes(V center,float w,float h){
  onMap.Clear();
  for(int x=MapBin(center.x-w-26);x<=MapBin(center.x+w+26);x++){
   for(int z=MapBin(center.z-h-26);z<=MapBin(center.z+h+26);z++){
    if(mapSections.TryGetValue(Cell(x,z),out var shelf))onMap.AddRange(shelf);
   }
  }
 }
 static readonly Rect atlasFrame=new Rect(47,112,912,730);
 float RadarSpan=>Lerp(725,1225,SmoothStep(0,1,InverseLerp(6,59,actual)));
 // Both displays use a metre-space view. The compass, overlays and
 // road network share one transformation including the chase rotation.
 readonly struct ChartView {
  readonly U offset,position,axis;
  public readonly Rect rect;
  public readonly float zoom;
  public ChartView(Rect area,V center,float factor,float yaw=0){
   rect=area;position=new U(center.x,center.z);
   offset=area.center;
   axis=new U(Cos(yaw*Deg2Rad),Sin(yaw*Deg2Rad));zoom=factor;
  }
  public U Project(V point){
   float x=(point.x-position.x)*zoom,y=(point.z-position.y)*zoom;
   return offset+new U(x*axis.x-y*axis.y,-x*axis.y-y*axis.x);
  }
  public V At(float x,float y){
   x=(x-offset.x)/zoom;y=(y-offset.y)/zoom;
   return XZ(position.x+x*axis.x-y*axis.y,position.y-x*axis.y-y*axis.x);
  }
 }
 ChartView Reader(Rect area,bool radar)=>radar?new ChartView(area,loc,area.width/RadarSpan,angle):
  wide?new ChartView(atlasFrame,XZ(5000,0),3.04f*.011f):new ChartView(atlasFrame,atlasOrigin,.195f);
 void ClippedLine(Rect rect,U a,U b,float thickness,Color c){
  U d=b-a;float u=0,v=1,pad=thickness*.5f;
  if(!ClipGuideAxis(a.x,d.x,rect.x+pad,rect.xMax-pad,ref u,ref v)||
     !ClipGuideAxis(a.y,d.y,rect.y+pad,rect.yMax-pad,ref u,ref v)||d.sqrMagnitude<.0001f)return;
  U ext=d.normalized*.54f;
  Segment(a+d*u-ext,a+d*v+ext,thickness,c);
 }
 void RoadLayer(ChartView view,bool radar){
  if(!draw)return;
  var area=view.rect;
  void Corner(float x,float y){
   V q=view.At(x,y);
   Vertex(new U(.5f+(q.x-5000)*.011f/300,.5f+q.z*.011f/240),x,y);
  }
  Use(relief);GL.Begin(GL.QUADS);GL.Color(White);
  Corner(area.x,area.y);Corner(area.xMax,area.y);Corner(area.xMax,area.yMax);Corner(area.x,area.yMax);GL.End();
  float radius=area.size.magnitude*.51f/view.zoom;
  VisibleLanes(view.At(area.center.x,area.center.y),radar?radius:2340,radar?radius:1878);
  Use(null);GL.Begin(GL.QUADS);
  for(int pass=0;pass<3;pass++)foreach(var e in onMap){
   var r=routes[e.id];bool trunk=Trunk(r);
   if(pass==2&&!trunk||pass==1&&trunk)continue;
   float line=radar?Max(2.3f,2*e.width*view.zoom):trunk?3.55f:r.gravel?1.6f:2.25f;
   Color c=pass==0?C(0x071521):trunk?C(0xE3E8E4):r.gravel?C(0xC8A275):C(0x89A8BA);
   ClippedLine(area,view.Project(e.a),view.Project(e.b),line+(pass==0?(radar?2:1.55f):0),c);
  }
  GL.End();
 }
 void Preview(int i,ChartView view,bool radar=false){
  if(i<0||i>=meets.Length||!draw)return;
  var m=meets[i];
  bool live=racing&&i==active;
  int start=radar?Max(0,m.Gate(Clamp(checkpoint-1,0,m.gates))-55):0;
  int end=radar?Min(m.path.Length-1,start+970):m.Gate(m.gatesPerLap>0?m.gatesPerLap:m.gates);
  Color tint=live?Ice:Status(i);
  Use(null);GL.Begin(GL.QUADS);
  for(int pass=0;pass<2;pass++){
   int k=start;
   U p=view.Project(m.path[start]);
   while(k<end){
    int n=Min(end,k+(radar?2:wide?5:3));
    U q=view.Project(m.path[n]);
    ClippedLine(view.rect,p,q,pass==0?7.4f:4.1f,pass==0?Deep:tint);
    p=q;k=n;
   }
  }
  GL.End();
  if(!radar&&m.type!=Discipline.Lap){
   U endPoint=view.Project(m.path[end]);
   if(OnChart(endPoint)){
    Icon(Ball,endPoint.x,endPoint.y,24,Deep);
    Icon(Flag,endPoint.x,endPoint.y,18,White);
   }
  }
 }
}
