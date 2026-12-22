using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 // All roads and suspension samples share this elevation field.
 static float Hill(float x,float z,float w,float d) => Exp(-x*x/(w*w)-z*z/(d*d));
 static V Flat(V p)=>new V(p.x,0,p.z);
 static V Ground(V p,float plus=0)=>new V(p.x,Height(p.x,p.z)+FloorRise(p)+plus,p.z);
 static V Up(V p){
  float slope=Height(p.x-1,p.z)-Height(p.x+1,p.z);
  if(FloorRise(p)>0)slope+=FloorRise(p-V.right)-FloorRise(p+V.right);
  return new V(slope,2,Height(p.x,p.z-1)-Height(p.x,p.z+1)).normalized;
 }
 static Q Incline(V p,V dir){
  V n=Up(p);return Q.LookRotation(V.ProjectOnPlane(Flat(dir),n),n);
 }
 struct Edge {
  public V a,b,dir;public float width,len; public int id,node;
  public Edge(V x,V y,int num,float w){
   a=Flat(x);b=Flat(y);dir=b-a;node=0;len=dir.magnitude;dir/=len;id=num;width=w;
  }
  public V Nearest(V p)=>a+dir*Clamp(V.Dot(p-a,dir),0,len);
  public float Margin(float dx,float dz,out float travel){
   travel=Clamp(dx*dir.x+dz*dir.z,0,len);
   float ax=dx-travel*dir.x,az=dz-travel*dir.z;
   return Sqrt(ax*ax+az*az)-width;
  }
 }
 class Route {
  public bool sharedApproach,gravel;
  public string title;
  public int id; public float width;public V[] path; public float[] metres; public List<TurnOption> choices=new List<TurnOption>();
  public V Side(int i){
   int n=path.Length-1;
   var a=i==0?(id==0?n-1:0):i-1;
   var b=i==n?(id==0?1:n):i+1;
   return V.Cross(V.up,path[b]-path[a]).normalized;
  }
 }
 readonly List<Edge> edges=new List<Edge>();
 readonly List<Route> routes=new List<Route>();
 readonly Dictionary<int,List<int>> ways=new Dictionary<int,List<int>>();
 static int Cell(int x,int z)=>x+z*1024;
 static int Tile(float a)=>FloorToInt(a/32);
 static void Insert(Dictionary<int,List<int>> map,int id,V p,float size){
  for(int x=Tile(p.x-size);x<=Tile(p.x+size);x++)for(int z=Tile(p.z-size);z<=Tile(p.z+size);z++){
   var k=Cell(x,z);if(!map.TryGetValue(k,out var ids)) map[k]=ids=new List<int>();ids.Add(id);
  }
 }
 float Clearance(V p,int ignore=-1){
  if(!ways.TryGetValue(Cell(Tile(p.x),Tile(p.z)),out var list))return 1000;
  float best=1000;
  foreach(int id in list){var e=edges[id];if(e.id!=ignore)best=Min(best,e.Margin(p.x-e.a.x,p.z-e.a.z,out _));}
  return best;
 }
 bool LooseRoad(V p){
  if(OnApron(p)||Jetty(p,out _)||PortAccess(p)||AtRestArea(p))return false;
  if(!ways.TryGetValue(Cell(Tile(p.x),Tile(p.z)),out var list))return true;
  float margin=.45f;
  foreach(int k in list){
   var e=edges[k];
   if(!routes[e.id].gravel&&e.Margin(p.x-e.a.x,p.z-e.a.z,out _)<=margin)return false;
  }
  return true;
 }
 Edge ClosestRoad(V p,out V point){
  V from=p;p.y=0;float best=float.MaxValue;point=p;Edge chosen=default;
  foreach(var e in edges){
   if(WrongRoad(from,e.id))continue;
   V t=e.Nearest(p);float dd=(p-t).sqrMagnitude;
   if(dd<best){best=dd;chosen=e;point=t;}
  }
  return chosen;
 }
 void AddWay(float width,List<V> path){
  var r=new Route{id=routes.Count,width=width,path=path.ToArray()};routes.Add(r);r.metres=new float[path.Count];
  for(int i=1;i<path.Count;i++){
   var e=new Edge(path[i-1],path[i],r.id,width);
   r.metres[i]=r.metres[i-1]+e.len;e.node=i-1;if(e.len<.001f)continue;
   Insert(ways,edges.Count,(e.a+e.b)/2,36+e.len*.5f);
   edges.Add(e);
  }
 }
 void Street(float w,params V[] controls){
  var path=new List<V>();
  for(int i=0;i<controls.Length-1;i++){
   V a=controls[Max(0,i-1)],b=controls[i],c=controls[i+1],d=controls[Min(i+2,controls.Length-1)];
   // Keep the original switchback and control-point stations. The old
   // sampler included altitude in its count, so terrain edits moved props
   // and changed checkpoint indices. New ways use horizontal metres.
   int n=(routes.Count,i==0,i==controls.Length-2) switch {
    (2,true,_)=>58,(3,true,_)=>133,(4,_,true)=>65,
    (5,true,_)=>89,(5,_,true)=>130,(6,true,_)=>122,(6,_,true)=>118,
    (7,true,_)=>103,(7,_,true)=>127,(10,true,_)=>110,
    (13,_,true)=>58,(14,_,true)=>61,(15,_,true)=>35,
    _=>CeilToInt(Flat(b-c).magnitude/3.9f)
   };
   for(int k=0;k<n;k++){
    float u=(float)k/n;
    path.Add(Ground(.5f*(2*b+(-a+c)*u+(2*a-5*b+4*c-d)*u*u+(-a+3*b-3*c+d)*u*u*u)));
   }
  }
  path.Add(Ground(controls[controls.Length-1]));
  if(routes.Count==47){
   // Enter Ferrovia at the first intersection. The previous diagonal
   // continued along the first two blocks, placing its inbound vehicles
   // in the outbound lane of the city street.
   path.RemoveAll(v=>v.x>=8920);
   for(int k=path.Count-1;k>0&&path[k].x>8450;k--){
    V v=path[k];v.z=SmoothStep(v.z,-5760,InverseLerp(8450,8910,v.x));
    path[k]=Ground(v);
   }
   path.Add(Ground(XZ(8922,-5760)));
  }
  CityApproach(routes.Count,path);
  AddWay(w,path);
 }
 static V XZ(float x,float z)=>new V(x,0,z);
 // A grid street must meet the actual curved cross street, not its
 // control polygon. Intersect the axis with the same sampled centreline
 // used by the asphalt, terrain, traffic and GPS.
 V CrossStreet(Route boundary,float axis,bool horizontal){
  var path=boundary.path;
  for(int i=1;i<path.Length;i++){
   V a=path[i-1],b=path[i];
   float lo=horizontal?a.z:a.x,hi=horizontal?b.z:b.x;
   if(axis<Min(lo,hi)||axis>Max(lo,hi)||Abs(hi-lo)<.0001f)continue;
   V p=V.Lerp(a,b,(axis-lo)/(hi-lo));
   return horizontal?XZ(p.x,axis):XZ(axis,p.z);
  }
  throw new System.InvalidOperationException("Missing cross street "+boundary.id+" at "+axis);
 }
 void GridStreet(float width,Route start,Route end,float axis,bool horizontal){
  V a=CrossStreet(start,axis,horizontal),b=CrossStreet(end,axis,horizontal);
  int steps=CeilToInt((b-a).magnitude/3.9f);
  var path=new List<V>(steps+1);
  for(int i=0;i<=steps;i++)path.Add(Ground(V.Lerp(a,b,(float)i/steps)));
  AddWay(width,path);
 }
 void Network(){
  ReadRelief();
  var loop=new List<V>();
  for(int i=0;i<N;i++){
   float t=i*2*PI/N; road[i]=Ground(XZ(-1040*Cos(t)+86*Sin(t*3)-45*Sin(t*6),815*Sin(t)+88*Sin(t*4)));
   loop.Add(road[i]);if(i>0)dist[i]=dist[i-1]+V.Distance(road[i],road[i-1]);
  }
  dist[N]=dist[N-1]+V.Distance(road[0],road[N-1]);loop.Add(road[0]);AddWay(8,loop);
  Street(7,road[0],XZ(1560,0),XZ(2250,0));
  Street(6,road[125],XZ(-510,460),XZ(-200,405),XZ(120,490),XZ(540,490),XZ(1350,490),XZ(1620,740));
  Route northSide=routes[routes.Count-1];
  Street(6,road[1080],XZ(-435,-520),XZ(190,-490),XZ(620,-490),XZ(1360,-490),XZ(1860,-820));
  Route southSide=routes[routes.Count-1];
  Street(5.6f,road[1130],XZ(-550,-195),XZ(-475,75),XZ(-540,390),road[200]);
  Street(5.2f,road[256],XZ(-155,450),XZ(-215,110),XZ(-80,-252),road[930]);
  Street(5.4f,road[350],XZ(180,400),XZ(180,-430),road[840]);
  Route westSide=routes[routes.Count-1];
  Street(6,road[106],XZ(-966,855),XZ(-645,1230),XZ(-100,1290),XZ(510,1360),XZ(850,1130),road[426]);
  Street(6,road[1100],XZ(-1100,-885),XZ(-780,-1380),XZ(-230,-1210),XZ(310,-1340),XZ(840,-1240),XZ(1280,-1390),XZ(1860,-820),XZ(2250,0));
  Street(5.5f,road[500],XZ(1290,850),XZ(1620,740),XZ(1780,940),XZ(1500,1190),XZ(1990,1430),XZ(2400,1050),XZ(2320,640),XZ(2010,430),XZ(2250,0));
  Street(5,road[751],XZ(1050,-840),XZ(1360,-490),XZ(1360,490),XZ(1290,850));
  Route eastSide=routes[routes.Count-1];
  Street(5,XZ(1360,245),XZ(1750,260),XZ(2010,430));
  // Turn toward the south road before entering the junction. A shallow
  // merge here put outbound turns head-on with the waiting through lane.
  Street(5.5f,XZ(1860,-820),XZ(1470,-880),XZ(1190,-1090),XZ(893,-1130),XZ(840,-1240));
  Street(5.2f,XZ(310,-1340),XZ(450,-1020),road[810]);
  Street(5,XZ(-645,1230),XZ(-470,900),road[234]);
  Street(5,XZ(510,1360),XZ(340,973),road[368]);
  for(int i=0;i<=6;i++)GridStreet(i==3?6:4.9f,southSide,northSide,300+i*110,false);
  for(int i=-4;i<=4;i++)if(i!=0)GridStreet(4.9f,westSide,eastSide,98*i,true);
  Street(5.8f,XZ(2400,1050),XZ(2730,1310),XZ(3120,1120),XZ(2990,700),XZ(3180,230),XZ(2880,-260),XZ(2570,-530),XZ(2250,0));
  Street(6.5f,XZ(-1100,-885),XZ(-1130,-1390),XZ(-1030,-1710),XZ(-610,-1860),XZ(-215,-1620),XZ(310,-1340));
  Street(5,XZ(3120,1120),XZ(3200,945),XZ(2990,700));
  Street(5.5f,XZ(2570,-530),XZ(2250,-1110),XZ(1860,-820));
  // Preserve the final tangent past the timing line, then merge onto another road.
  foreach(int id in new[]{7,5,3,9,8}){
   var r=routes[id];int a=id==3?0:r.path.Length-1;
   V p=Flat(r.path[a]),dir=(p-Flat(r.path[id==3?1:a-1])).normalized;
   // Marina's finish used to continue across the coast road, then follow
   // it for 300 m. The two nominal right lanes occupied the same asphalt in
   // opposite directions. End the run-out at its first real junction.
   if(id==3){
    V meeting=CrossStreet(routes[8],-555,true);
    Street(r.width,p,p+dir*26,V.Lerp(p,meeting,.68f)+V.forward*4,meeting);
    continue;
   }
   V join=id==7?XZ(1360,245):id==5?XZ(-230,-1210):id==9?XZ(2570,-530):XZ(3180,230);
   const float run=218;
   Street(r.width,p,p+dir*run*.5f,p+dir*run,p+dir*run*1.5f,join);
   // The run-out from the northern race overlaps the eastern road from
   // (2250,0) to (2570,-530). One lane pair serves both in ambient traffic.
   if(id==9)routes[routes.Count-1].sharedApproach=true;
  }
  Street(6.6f,XZ(510,1360),XZ(390,2220),XZ(-610,3180),XZ(-820,5250),XZ(-230,7400),XZ(1290,8840),XZ(3730,9040),XZ(5980,8120),XZ(8550,8990),XZ(10060,7020),XZ(9820,4390));
  Street(6.5f,XZ(9820,4390),XZ(10220,2070),XZ(9200,-840),XZ(10200,-2980),XZ(9150,-5760),XZ(9900,-8100),XZ(7620,-9180),XZ(4570,-8070),XZ(1800,-8670));
  Street(6.5f,XZ(1800,-8670),XZ(30,-7200),XZ(-661,-5340),XZ(-880,-3400),XZ(-610,-1860));
  Street(6.3f,XZ(3180,230),XZ(4520,780),XZ(6060,-370),XZ(7620,530),XZ(9200,-840));
  Street(6.4f,XZ(3120,1120),XZ(3460,2690),XZ(2920,4680),XZ(3750,6330),XZ(3730,9040));
  Street(6.4f,XZ(1280,-1390),XZ(1660,-3200),XZ(3240,-5360),XZ(4570,-8070));
  Street(6.4f,XZ(-820,5250),XZ(1190,4670),XZ(2920,4680),XZ(5310,5510),XZ(7430,4470),XZ(9820,4390));
  Street(6.4f,XZ(-661,-5340),XZ(1180,-4720),XZ(3240,-5360),XZ(5640,-4320),XZ(7690,-5380),XZ(9150,-5760));
  Street(6,XZ(5980,8120),XZ(5310,5510),XZ(6490,2900),XZ(6060,-370),XZ(5270,-2500),XZ(5640,-4320),XZ(7220,-6830),XZ(7620,-9180));
  ConnectTowns();
  ConnectProvinces();
#if RR_VERIFY
  if(!ReviewOption("-rrsurvey"))
#endif
  landform.Check(this);
  AlignRamps();
  IndexCrossings();
  float total=0,mn=999,mx=-999;
  foreach(var e in edges){total+=e.len;float h=Height(e.a.x,e.a.z);mn=Min(mn,h);mx=Max(mx,h);}
  Debug.Log($"NETWORK routes={routes.Count} metres={total:F0} minY={mn:F1} maxY={mx:F1}");
 }
}

