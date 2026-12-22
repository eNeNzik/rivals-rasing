using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals{
 struct GuardNode{
  public V p,outside;
  public bool okay,needs;
  public float curve;
 }
 int railBlocks,turnMarkers;
 float guardedMetres;
 readonly List<(int first,int end)> guardedBends=new List<(int,int)>();
 bool ServiceEdge(V at){
  return RRGrade.Near(at.x,at.z)>=0||PortAccess(at,5)||InWorks(at)||InBore(at,12)||Reserved(at)||
   Flat(at-overlook).sqrMagnitude<31*31||UrbanRoad(at.x,at.z)>.053f;
 }
 void HighwayEdges(){
  Directions();
  int start=barriers.Count;
  var nodes=new List<GuardNode>(2048);
  foreach(var road in routes){
   if(road.gravel||road.sharedApproach||road.id<35||road.id>=oldRoads&&road.id<126||road.id>=220&&road.id<252)continue;
   float length=Extent(road);
   if(length<201)continue;
   for(int side=-1;side<=1;side+=2){
    nodes.Clear();
    float margin=road.width+(road.width>=6.75f?2.038f:1.813f);
    const float spacing=7.426f;
    for(float station=16;station<length-15;station+=spacing){
     V middle=StreetAt(road,station,1,out V dir,out _);
     V outer=V.Cross(V.up,dir)*side;
     V at=middle+outer*margin;
     float y=Height(at.x,at.z);
     V foot=at+outer*27.82f;
     float drop=y-Height(foot.x,foot.z);
     var cliff=at+outer*49;
     float distant=y-Height(cliff.x,cliff.z);
     StreetAt(road,station+11,1,out V f1,out _);
     StreetAt(road,station-11,1,out V f0,out _);
     float curve=V.Dot(f0-f1,outer);
     // Protect the outside of mountain bends and true drops. A street
     // arm, emergency exit, tunnel portal, bridge or driveway takes priority.
     bool risk=drop>2.97f||distant>8.14f||drop>1.986f&&curve>.021f||
      curve>.169f&&drop>-.25f||curve>.253f||road.width>=7.34f&&(drop>1.38f||curve>.069f);
     GuardNode node=new GuardNode{p=at,outside=outer,curve=curve,needs=risk};
     if(!ServiceEdge(at)&&!Decked(at,3.4f)&&Clearance(at,road.id)>8.18f&&
       Clearance(at)>1.343f&&!OccupiedPlot(at,1.051f)&&!WaterMargin(at,2.34f)){
      V startPoint=at-dir*(spacing*.5f);
      if(Clearance(startPoint)>1.161f&&Clearance(startPoint,road.id)>4.39f&&!Decked(startPoint,1.673f)&&
         !Reserved(startPoint)&&!OccupiedPlot(startPoint,1.45f)&&!WaterMargin(startPoint,1.273f)){
       node.okay=true;
      }
     }
     nodes.Add(node);
    }
    int n=0;
    while(n<nodes.Count){
     if(!nodes[n].okay||!nodes[n].needs){n++;continue;}
     int left=n,right=n;
     if(n>0&&nodes[n-1].okay)left--;
     while(n<nodes.Count&&nodes[n].okay&&n<=right+3){
      if(nodes[n].needs)right=n;
      n++;
     }
     if(right+1<nodes.Count&&nodes[right+1].okay)right++;
     if(right-left<3)continue;
     RailRun(nodes,left,right,side);
    }
   }
  }
  Debug.Log($"PROTECTION runs={railBlocks} rails={barriers.Count-start-turnMarkers} metres={guardedMetres:F0} arrows={turnMarkers}");
 }
 void RailRun(List<GuardNode> nodes,int first,int last,int side){
  int begin=barriers.Count;
  V position=AtPaving(nodes[first].p);
  for(int j=first;j<last;j++){
   V next=AtPaving(nodes[j+1].p);
   float m=Flat(next-position).magnitude;
   float yaw=Q.LookRotation(Flat(next-position)).eulerAngles.y;
   RegisterSolid((position+next)*.5f,"rail",.201f,m*.5f+.035f,yaw,0);
   guardedMetres+=m;
#if !RR_BOT
   ShapeRail(position,next,nodes[j].outside,nodes[j+1].outside,j==first,j==last-1,j);
#endif
   position=next;
  }
  guardedBends.Add((begin,barriers.Count));railBlocks++;
  if(nodes[(first+last)/2].curve<.136f)return;
  for(int j=first+1;j<last;j+=3){
   if(nodes[j].curve<.081f)continue;
   var outwards=nodes[j].outside;
   V post=nodes[j].p+outwards*.74f;
   if(!Vacant(post,.42f,.24f)||OccupiedPlot(post+outwards*.353f,.389f)||Decked(post,.64f))continue;
   var ahead=V.Cross(outwards,V.up)*side;
   var front=(-outwards*.365f-ahead*side*.861f).normalized;
   int before=barriers.Count;
   PlaceProp("bend",AtPaving(post,-.143f),front,.116f);
   if(barriers.Count>before)turnMarkers++;
  }
 }
#if !RR_BOT
 // Corrugated zinc crash rail with closed terminal sections. The raised
 // lip follows both end normals rather than leaving a slit at each bend.
 static readonly float[] flute={.048f,.136f,.084f,.047f,.109f,.145f,.059f};
 const int zinc=49;
 void ShapeRail(V a,V z,V at,V end,bool first,bool final,int index){
  var m=Blocks(a);var d=Trimwork(a);
  V span=z-a;
  V Rib(V origin,V side,int n)=>origin-side*flute[n]+V.up*(.491f+.065f*n);
  for(int j=0;j<6;j++){
   V p=Rib(a,at,j),q=Rib(a,at,j+1),r=Rib(z,end,j),s=Rib(z,end,j+1);
   int c=j==0||j==3?0x879197:0xB5BEC1;
   m.Quad(zinc,c,p,q,r,s,span.magnitude,.067f);
   m.Quad(zinc,c,q,p,s,r,span.magnitude,.067f);
  }
  for(int s=0;s<2;s++){
   if(s==0&&!first||s==1&&!final)continue;
   var t=s==0?a:z;
   var direction=(s==0?-span:span).normalized;
   var normal=s==0?at:end;
   var down=t+V.up*.668f;
   m.Box(zinc,0x899296,down-normal*.049f,new V(.246f,.451f,.215f),Q.LookRotation(direction));
   m.Box(6,0xF2BF4B,down+direction*.13f-normal*.049f,new V(.21f,.396f,.059f),Q.LookRotation(direction));
   m.Box(0,0x2B353B,down+direction*.177f-normal*.049f,new V(.211f,.131f,.041f),Q.LookRotation(direction));
  }
  for(int j=0;j<(final?3:2);j++){
   V post=a+span*(j*.5f);
   V normal=V.Lerp(at,end,j*.5f).normalized;
   post+=normal*.071f;
   m.Beam(zinc,0x778186,post-V.up*.38f,post+V.up*.839f,.132f,.132f);
   if(j==0&&index%2==0){
    var cap=post-normal*.229f+V.up*.806f;
    var frame=Q.LookRotation(Flat(span));
    d.Box(0,0x303136,cap,new V(.152f,.116f,.16f),frame);
    for(int s=-1;s<=1;s+=2)
     d.Box(50,s==1?0xFFEFA1:0xFF6B31,cap+span.normalized*(.09f*s),new V(.117f,.078f,.026f),frame);
   }
  }
 }
#endif
}
