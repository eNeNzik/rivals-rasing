using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Rivals {
 class Station {
  public int road,sign;
  public V point,forward,right;
  public float along,offset;
 }
 readonly List<Station> stations=new List<Station>();
 static float MaxBody(Vehicle b)=>b.civil?.51f:1;
 void FuelStops(){
  // Search from landmarks instead of tying canopies to a particular
  // vertex index. Reject cross streets, guardrails, trees and sharp bends.
  V[] anchors={XZ(-735,0),XZ(1580,0),XZ(115,1320),XZ(150,-1290),XZ(2850,810),
   XZ(-690,4600),XZ(2360,8990),XZ(7470,8590),XZ(9800,5600),XZ(9650,700),
   XZ(9450,-4190),XZ(8200,-8890),XZ(2770,-8420),XZ(-700,-4830),
   XZ(5520,150),XZ(3540,4850),XZ(5440,-4300)};
  foreach(V anchor in anchors){
   float best=1350*1350;Station chosen=null;
   foreach(Route road in routes){
    if(road.sharedApproach||road.width<5.2f)continue;
    for(float s=76;s<Extent(road)-76;s+=12){
     V p=StreetAt(road,s,1,out V tangent,out _);
     float cost=(p-anchor).sqrMagnitude;
     if(cost>=best||Zone(p)!=Zone(anchor)||Reserved(p)||p.x< -1090||Clearance(p,road.id)<22)continue;
     NearestGate(road,s,1,0,out float front);NearestGate(road,s,-1,0,out float back);
     if(Min(front,back)<70)continue;
     bool occupied=false;
     foreach(var station in stations)if(Flat(station.point-p).sqrMagnitude<810*810){occupied=true;break;}
     if(occupied)continue;
     for(int side=1;side>=-1;side-=2){
      V f=tangent*side,r=V.Cross(V.up,f);
      float offset=road.width+.72f;
      V center=p+r*offset;
      if(Reserved(center)||Clearance(center,road.id)<15)continue;
      float slope=1-Up(center).y,score=cost+slope*23000000;
      if(slope>.014f||score>=best)continue;
      bool clear=true;
      for(int k=-8;k<=8;k++){
       V sample=StreetAt(road,s+side*k*4,side,out V dir,out _);
       if(V.Dot(dir,f)<.993f){clear=false;break;}
       V path=sample+r*Lerp(offset,road.width*.49f,InverseLerp(2,8,Abs(k)));
       if(BlockedLane(path,dir,2.8f,1.54f,true)||
          Abs(k)<=2&&BlockedLane(path+r*2.45f,dir,2.65f,2.45f,true)){clear=false;break;}
      }
      if(!clear)continue;
      best=score;chosen=new Station{road=road.id,sign=side,along=s,offset=offset,
       point=Ground(center,.03f),forward=f,right=r};
     }
    }
   }
   if(chosen!=null){stations.Add(chosen);BuildStation(chosen);}
  }
  Flush();Debug.Log("FUEL_STOPS "+stations.Count);
 }
 void BuildStation(Station a){
  V f=a.forward,r=a.right,p=a.point;
  float yaw=Q.LookRotation(f).eulerAngles.y;
  const string steel="18384A",aqua="13BBC7/light",lit="DBFFFF/light",snow="E9EEF0",amber="FFAB34/light";
  void B(string mat,float x,float y,float z,float w,float h,float l){
   Part(mat,p+r*x+V.up*y+f*z,new V(w,h,l),yaw);
  }
  // Follow the actual road mesh across the shoulder, including its camber.
  void Strip(string material,float left,float right,float start,float end,float lift){
   var mesh=new Mesh();var v=new List<V>();var tri=new List<int>();
   int count=CeilToInt((end-start)*1.5f),columns=CeilToInt((right-left)*2);
   for(int z=0;z<=count;z++)for(int x=0;x<=columns;x++){
    V q=p+f*Lerp(start,end,(float)z/count)+r*Lerp(left,right,(float)x/columns);
    q.y=SurfaceHeight(q)+lift;int i=v.Count;v.Add(q);
    if(z*x==0)continue;
    int j=i-columns-1;tri.AddRange(new[]{j-1,i-1,i,j-1,i,j});
   }
   mesh.SetVertices(v);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();Surface(material,mesh,true);
  }
  Strip("637682/Concrete",-.78f,4.9f,-12,12,.026f);
  Strip("158997",-.76f,2.06f,-5,5,.044f);
  foreach(int s in new[]{-1,1}){
   Strip(aqua,s*1.91f-.056f,s*1.91f+.056f,-6,6,.068f);
   Strip(lit,-1.94f,1.94f,4.8f*s-.1f,4.8f*s+.1f,.083f);
   float z=s*3.92f;
   B(steel,3.26f,1.85f,z,.48f,5.44f,.48f);B(aqua,3.26f,1.92f,z,.56f,.23f,.56f);
   B(steel,3.14f,-.22f,z,1.72f,.86f,3.46f);
   B(snow,3.14f,.24f,z,1.69f,.14f,3.43f);
   float k=s*2.92f;
   B(steel,2.89f,1.1f,k,.74f,1.7f,1.03f);
   B(aqua,2.88f,1.97f,k,.82f,.15f,1.11f);
   B(snow,2.49f,1.49f,k,.085f,.68f,.99f);
   B("061824",2.43f,1.53f,k,.06f,.38f,.76f);
   B(lit,2.39f,1.58f,k,.024f,.055f,.61f);
   B(amber,2.39f,1.42f,k,.024f,.06f,.28f);
   B(steel,2.74f,.84f,k-s*.66f,.085f,1.04f,.095f);
   B(amber,2.74f,1.38f,k-s*.66f,.16f,.38f,.18f);
   Block(p+r*3.14f+f*z,"pump",.86f,1.74f,yaw);
   B(lit,.21f,4.35f,z,4.34f,.095f,.22f);
   B(amber,1.04f,4.84f,s*6.58f,8.2f,.094f,.11f);
   B(steel,.2f,4.84f,s*6.68f,1.84f,1.84f,.22f);
   B(aqua,.2f,4.84f,s*6.82f,1.19f,.38f,.09f);
   B(aqua,.2f,4.84f,s*6.82f,.38f,1.19f,.09f);
  }
  B(snow,1.04f,4.51f,0,8.2f,.24f,13.13f);
  B(steel,1.04f,4.88f,0,8.2f,.53f,13.13f);
  B(aqua,1.04f,5.22f,0,8.25f,.15f,13.2f);
  B(steel,-3.1f,4.9f,0,.19f,1.78f,1.78f);
  B(aqua,-3.23f,4.9f,0,.08f,1.2f,.36f);B(aqua,-3.23f,4.9f,0,.08f,.36f,1.2f);
 }
 // A visit begins on entry. A parked vehicle cannot regenerate while being hit.
 int EnteredStation(V before,V after){
  V move=Flat(after-before);
  if(move.sqrMagnitude<.000001f||move.sqrMagnitude>400)return -1;
  for(int i=0;i<stations.Count;i++){
   var a=stations[i];V delta=Flat(before-a.point);
   if(delta.sqrMagnitude>26*26)continue;
   float x=V.Dot(delta,a.right),z=V.Dot(delta,a.forward);
   if(Abs(x)<=1.87f&&Abs(z)<=4.85f)continue;
   float u=0,v=1;
   if(ClipGuideAxis(x,V.Dot(move,a.right),-1.87f,1.87f,ref u,ref v)&&
      ClipGuideAxis(z,V.Dot(move,a.forward),-4.85f,4.85f,ref u,ref v))return i;
  }
  return -1;
 }
 void ServiceCars(V previous){
  int stop=EnteredStation(previous,loc);
  if(stop>=0&&!wrecked&&damage<1){
   if(marked==FuelStart+stop)marked=-1;
   if(damage>0){
    Repair();Notify(T("Авто відремонтовано","Vehicle repaired"));
    Record("station_repair","player "+stop);
   }
  }
  foreach(var b in commuters)ServiceBot(b);
  foreach(var b in rivals)ServiceBot(b);
 }
 void ServiceBot(Vehicle b){
  if(b.hp<=0||b.hp>=MaxBody(b))return;
  int stop=EnteredStation(b.beforeMove,b.position);if(stop<0)return;
  b.hp=MaxBody(b);b.stagger=b.cool=b.push=0;
  if(b.bent){
   b.bent.vertices=b.original;b.bent.RecalculateBounds();b.bent.RecalculateNormals();
   b.body.Find("Shell").GetComponent<Renderer>().SetPropertyBlock(null);ResetPlates(b);
  }
  Record("station_repair",(b.civil?"civil ":"racer ")+stop);
 }
 void PlanService(Vehicle b,ref float target,ref float speed){
  if(racing||b.roam<0||b.inEvent&&!b.done||b.hp<=0||b.hp>MaxBody(b)*.4f||
     b.passing||b.rejoining||b.cornering||b.escapeTime>0||b.mergeTime>0||b.offset<.6f)return;
  foreach(var a in stations){
   if(a.road!=b.roam||a.sign!=b.sign)continue;
   float d=RoadGap(routes[b.roam],b.roadS,a.along,b.sign);
   if(d< -4||d>43||b.turnDistance<d+12)continue;
   if(!ClearShoulder(Flat(b.position),b.trackDir,V.Cross(V.up,b.trackDir),a.offset-b.offset,true))return;
   for(int i=0;i<seenCount;i++){
    ref Seen o=ref seen[i];if(o.who==b)continue;
    V delta=o.p-Flat(b.position);
    float ahead=V.Dot(delta,a.forward);
    if(ahead< -5||ahead>d+8)continue;
    float across=V.Dot(delta,a.right)+b.offset;
    if(across>a.offset-2.5f&&across<a.offset+2.5f)return;
   }
   target=Lerp(target,a.offset,SmoothStep(0,1,InverseLerp(43,21,d)));
   speed=Min(speed,11);return;
  }
 }
}
