using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using U=UnityEngine.Vector2;
using Q=UnityEngine.Quaternion;
public partial class Rivals{
 // A reverse shortest-path tree is shared by every reroute to the same destination.
 // Longitudinal links are implicit in each path. Only junctions need extra storage.
 sealed class RoadGuide{
  readonly Rivals game;
  readonly V[] nodes;
  readonly int[] start,zone,prev,next,successor,heap,slot;
  readonly List<int>[] turns;
  readonly float[] costs;
  int size,level,target=-1;
  V origin;
  float refresh;
  public float length;
  public readonly List<V> path=new List<V>(1024);
  public RoadGuide(Rivals game){
   this.game=game;
   int count=0;start=new int[game.routes.Count];
   foreach(var route in game.routes){start[route.id]=count;count+=route.path.Length;}
   nodes=new V[count];zone=new int[count];prev=new int[count];next=new int[count];
   successor=new int[count];costs=new float[count];heap=new int[count];slot=new int[count];
   turns=new List<int>[count];
   foreach(var route in game.routes){
    int first=start[route.id];
    for(int i=0;i<route.path.Length;i++){
     int k=first+i;nodes[k]=route.path[i];zone[k]=game.Zone(nodes[k]);
     prev[k]=i>0?k-1:-1;next[k]=i+1<route.path.Length?k+1:-1;
    }
    if(route.id==0)Link(first,first+route.path.Length-1);
   }
   // The road samples are under 4m apart except on the main circuit. The tile
   // index lets us join crossing streets even when their control points differ.
   foreach(var r in game.routes){
    for(int j=0;j<r.path.Length;j++){
     V p=Flat(r.path[j]);
     if(!game.ways.TryGetValue(Cell(Tile(p.x),Tile(p.z)),out var bucket))continue;
     int k=start[r.id]+j;bool end=j==0||j==r.path.Length-1;
     foreach(int id in bucket){
      var e=game.edges[id];
      if(e.id==r.id||RRGrade.Split(e.id,r.id))continue;
      // A shared junction must be inside BOTH pieces of asphalt.
      float radius=end?Min(e.width,r.width)-.25f:Min(3.5f,Min(e.width,r.width)-.6f);
      if((e.Nearest(p)-p).sqrMagnitude>radius*radius)continue;
      int b=start[e.id]+e.node;
      if((e.b-p).sqrMagnitude<(e.a-p).sqrMagnitude)b++;
      if((nodes[k]-nodes[b]).sqrMagnitude<6.3f*6.3f)Link(k,b);
     }
    }
   }
  }
  void Link(int a,int b){
   if(turns[a]==null)turns[a]=new List<int>(3);
   if(turns[a].Contains(b))return;
   if(turns[b]==null)turns[b]=new List<int>(3);
   turns[a].Add(b);turns[b].Add(a);
  }
  void Enqueue(int id){
   int at=slot[id];
   if(at<0)at=size++;
   while(at>0){
    int parent=(at-1)/2,node=heap[parent];
    if(costs[node]<=costs[id])break;
    heap[at]=node;slot[node]=at;at=parent;
   }
   heap[at]=id;slot[id]=at;
  }
  int Pop(){
   int result=heap[0],id=heap[--size],at=0;slot[result]=-2;
   if(size==0)return result;
   while(2*at+1<size){
    int child=2*at+1;
    if(child+1<size&&costs[heap[child+1]]<costs[heap[child]])child++;
    if(costs[heap[child]]>=costs[id])break;
    heap[at]=heap[child];slot[heap[at]]=at;at=child;
   }
   heap[at]=id;slot[id]=at;
   return result;
  }
  void Relax(int a,int b){
   if(b<0||slot[b]==-2||zone[b]>level)return;
   float total=costs[a]+V.Distance(nodes[a],nodes[b]);
   if(total>=costs[b])return;
   costs[b]=total;successor[b]=a;Enqueue(b);
  }
  void RouteTo(int marker,int available){
   target=marker;level=available;size=0;
   for(int i=0;i<nodes.Length;i++){costs[i]=float.PositiveInfinity;slot[i]=-1;successor[i]=-1;}
   V finish=marker<game.meets.Length||marker>=game.FuelStart?game.Destination(marker):game.exits[marker-game.meets.Length];
   if(game.Zone(game.Destination(marker))>level||game.Zone(finish)>level)return;
   // Garages attach at the driveway, so the GPS never picks a street behind the building.
   int root=-1;float min=float.PositiveInfinity;
   for(int i=0;i<nodes.Length;i++){
    if(zone[i]>level)continue;
    float d=(nodes[i]-finish).sqrMagnitude;
    if(d<min){min=d;root=i;if(min<.0001f)break;}
   }
   if(root<0||min>28*28)return;
   costs[root]=V.Distance(nodes[root],game.Destination(marker));Enqueue(root);
   while(size>0){
    int a=Pop();Relax(a,prev[a]);Relax(a,next[a]);
    if(turns[a]!=null)foreach(int b in turns[a])Relax(a,b);
   }
  }
  void Consider(int index,V p,ref int best,ref V foot,ref float nearest,ref float tail){
   Edge e=game.edges[index];int a=start[e.id]+e.node,b=a+1;
   if(zone[a]>level||zone[b]>level||WrongRoad(origin,e.id))return;
   V hit=e.Nearest(p);
   float d=(p-hit).sqrMagnitude;
   if(d>nearest+.002f)return;
   float viaA=(e.a-hit).magnitude+costs[a],viaB=(e.b-hit).magnitude+costs[b];
   float total=Min(viaA,viaB);
   if(float.IsInfinity(total)||d>=nearest-.002f&&total>=tail)return;
   best=viaA<viaB?a:b;nearest=d;foot=hit;tail=total;
  }
  public void Refresh(int marker,V from,int available,bool force=false){
   if(marker!=target||level!=available){
    RouteTo(marker,available);force=true;
   }
   if(game.Zone(game.Destination(marker))>available){path.Clear();length=0;return;}
   if(!force&&(origin-from).sqrMagnitude<refresh*refresh)return;
   origin=from;
   V p=Flat(from),foot=p;int best=-1;
   float nearest=float.PositiveInfinity,tail=float.PositiveInfinity;
   if(game.ways.TryGetValue(Cell(Tile(p.x),Tile(p.z)),out var bucket))
    foreach(int i in bucket)Consider(i,p,ref best,ref foot,ref nearest,ref tail);
   // Beyond the populated tile margin a different tile can contain a nearer road.
   if(nearest>35*35)for(int i=0;i<game.edges.Count;i++)Consider(i,p,ref best,ref foot,ref nearest,ref tail);
   path.Clear();length=0;refresh=nearest>35*35?18:2.4f;
   if(best<0)return;
   foot.y=nodes[best].y;path.Add(Ground(foot));length=tail+V.Distance(from,path[0]);
   for(int k=best;k>=0;k=successor[k])if((nodes[k]-path[path.Count-1]).sqrMagnitude>.0001f)path.Add(nodes[k]);
   V end=game.Destination(marker);
   if((end-path[path.Count-1]).sqrMagnitude>.0001f)path.Add(end);
  }
  public V Aim(V car,float speed){
   float look=Clamp(9+speed*.45f,9,32);
   V before=car;
   foreach(V point in path){
    float d=V.Distance(before,point);
    if(d>look)return V.Lerp(before,point,look/d);
    look-=d;before=point;
   }
   return before;
  }
 }
 RoadGuide gps;
 static readonly Color RouteTint=C(0x48F7E0);
 void RefreshGuide(bool force=false){
  if(marked<0||racing)return;
  if(marked>=Sites||!Accessible(Zone(Destination(marked)))){marked=-1;return;}
  if(gps==null)gps=new RoadGuide(this);
  gps.Refresh(marked,loc,Accessible(2)?2:Accessible(1)?1:0,force);
 }
 bool HasGuide=>marked>=0&&!racing&&gps!=null&&gps.path.Count!=0;
 // Clip individual segments so a turn leaving the map never draws a false route along its edge.
 static bool ClipGuideAxis(float a,float d,float lo,float hi,ref float enter,ref float exit){
  if(Abs(d)<.0001f)return a>=lo&&a<=hi;
  float x=(lo-a)/d,y=(hi-a)/d;
  enter=Max(enter,Min(x,y));exit=Min(exit,Max(x,y));
  return exit>enter;
 }
 void DrawGuide(Rect rect,bool radar){
  if(!draw||!HasGuide)return;
  var path=gps.path;
  float half=radar?4.6f:wide?3.3f:4.1f;
  float xmin=rect.x+half,xmax=rect.xMax-half,ymin=rect.y+half,ymax=rect.yMax-half;
  float co=Cos(angle*Deg2Rad),si=Sin(angle*Deg2Rad),factor=rect.width/(wide?19:74);
  U center=rect.center,player=Map(loc);
  U Pixel(V point){
   if(!radar)return WorldMap(point);
   U d=(Map(point)-player)*factor;
   return center+new U(co*d.x-si*d.y,-si*d.x-co*d.y);
  }
  Use(null);GL.Begin(GL.QUADS);
  for(int pass=0;pass<2;pass++){
   U a=Pixel(loc);
   float thickness=pass==0?half*2:half*2-3;
   for(int i=0;i<path.Count;i++){
    U b=Pixel(path[i]);U d=b-a;
    float u=0,v=1;
    if(d.sqrMagnitude>.0001f&&ClipGuideAxis(a.x,d.x,xmin,xmax,ref u,ref v)&&ClipGuideAxis(a.y,d.y,ymin,ymax,ref u,ref v)){
     U left=a+d*u,right=a+d*v;
     if((left-right).sqrMagnitude>.0001f){
      if(i==0&&Flat(loc-path[i]).sqrMagnitude>12*12){
       // The dashed lead-in only covers the off-road approach.
       float length=(right-left).magnitude;
       for(float j=0;j<length;j+=13)Segment(left+d.normalized*j,left+d.normalized*Min(j+7,length),thickness,pass==0?Deep:White);
      }else{
       U extend=d.normalized*.58f;
       Segment(left-extend,right+extend,thickness,pass==0?Deep:RouteTint);
      }
     }
    }
    a=b;
   }
  }
  GL.End();
 }
}
#if RR_VERIFY || RR_BOT
public partial class Rivals{
 void CheckNavigation(){
  if(gps==null)gps=new RoadGuide(this);
  int tested=0;
  for(int i=0;i<Sites;i++){
   V finish=Destination(i);
   for(int level=0;level<2;level++){
    gps.Refresh(i,road[478],level,true);
    if(Zone(finish)>level){
     Ensure(gps.path.Count==0,"GPS no spur into locked district "+i);continue;
    }
    Ensure(gps.path.Count>0&&float.IsFinite(gps.length)&&V.Distance(gps.path[0],road[478])<.05f,"GPS centre "+i+" level "+level);
    Ensure(V.Distance(gps.path[gps.path.Count-1],finish)<.05f,"GPS target "+i);
    foreach(var node in gps.path)Ensure(Zone(node)<=level,"GPS locked district "+i+" level "+level);
   }
   gps.Refresh(i,suburbs[3],2,true);
   Ensure(gps.path.Count>2&&V.Distance(gps.path[0],Ground(suburbs[3]))<.1f,"GPS remote "+i);
   for(int j=1;j<gps.path.Count-1;j++)Ensure(Clearance((gps.path[j]+gps.path[j-1])*.5f)<0,"GPS road links "+i+" at "+gps.path[j]);
   foreach(var route in routes){
    V test=route.path[route.path.Length/2];
    gps.Refresh(i,test,2,true);
    Ensure(gps.path.Count!=0&&Flat(gps.path[0]-test).sqrMagnitude<.1f&&V.Distance(gps.path[gps.path.Count-1],finish)<.05f,"GPS network "+route.id+" to "+i);
    tested++;
   }
   gps.Refresh(i,XZ(-682,1740),2,true);
   Ensure(gps.path.Count>1&&Clearance(gps.path[0])<0,"GPS offroad");
   gps.Refresh(i,finish,2,true);
   Ensure(gps.length<29&&gps.path.Count>0,"GPS arrival "+i);
  }
  if(marked>=0)RefreshGuide(true);
  Debug.Log("CHECK_GPS roads_to_sites="+tested+" locks intersections reroute offroad PASS");
 }
}
#endif

