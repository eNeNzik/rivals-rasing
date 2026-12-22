using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using R=UnityEngine.Random;
using static UnityEngine.Mathf;
public partial class Rivals {
 // RoadSurface and the pavement shader interpolate distance and urban width
 // on the same 2.5 m grid. Cache only the vertices near the current planting.
 struct SoilVertex {public int x,z;public float gap;public bool valid;}
 readonly SoilVertex[] soilCache=new SoilVertex[32*32];
 V overlook=XZ(3076,1113);
 float SoilGap(int x,int z){
  ref var cell=ref soilCache[(x&31)+((z&31)<<5)];
  if(!cell.valid||cell.x!=x||cell.z!=z){
   V p=XZ(x*SubStep,z*SubStep);
   float width=Lerp(1.30f,4.9f,UrbanRoad(p.x,p.z));
   // Include the widest antialiased edge and the concrete garage apron.
   float gap=Min(Min(9,Clearance(p))-width-.33f,DrivePad(p.x,p.z)-.06f);
   cell=new SoilVertex{x=x,z=z,gap=gap,valid=true};
  }
  return cell.gap;
 }
 // A triangle's interpolated gap is a plane. Its minimum over a bounding
 // rectangle occurs at a corner, chosen by the signs of the two slopes.
 static bool AboveSoil(float a,float b,float c,float x0,float x1,float z0,float z1)=>
  a+(b-a)*(b<a?x1:x0)+(c-a)*(c<a?z1:z0)>0;
 bool PlantFits(V p,float rx,float rz){
  if(WaterMargin(p)||Reserved(p)||Flat(p-overlook).sqrMagnitude<27*27)return false;
  float left=(p.x-rx)/SubStep,right=(p.x+rx)/SubStep;
  float bottom=(p.z-rz)/SubStep,top=(p.z+rz)/SubStep;
  for(int j=FloorToInt(bottom);j<=top;j++)for(int i=FloorToInt(left);i<=right;i++){
   float sw=SoilGap(i,j),se=SoilGap(i+1,j),nw=SoilGap(i,j+1),ne=SoilGap(i+1,j+1);
   if(sw>0&&se>0&&nw>0&&ne>0)continue;
   float x0=Max(0,left-i),x1=Min(1,right-i),z0=Max(0,bottom-j),z1=Min(1,top-j);
   if(x0+z0<=1&&!AboveSoil(sw,se,nw,x0,x1,z0,z1))return false;
   if(x1+z1>=1&&!AboveSoil(ne,nw,se,1-x1,1-x0,1-z1,1-z0))return false;
  }
  return true;
 }
#if RR_VERIFY
 void CheckPlanting(){
  int tested=0,sidewalks=0;
  foreach(var r in routes){
   for(int j=1;j<r.path.Length-1;j+=13){
    V p=r.path[j],side=r.Side(j);
    for(int s=-1;s<=1;s+=2){
     V shoulder=p+side*s*(r.width+.65f);
     Ensure(!PlantFits(shoulder,.55f,.55f),"tuft through shoulder");tested++;
     V walk=p+side*s*(r.width+3.6f);
     if(UrbanRoad(walk.x,walk.z)<.99f)continue;
     Ensure(!PlantFits(walk,.55f,.55f),"tuft through sidewalk");sidewalks++;
    }
   }
  }
  foreach(V g in garages)Ensure(!PlantFits(g,1.4f,1.4f),"garage foliage");
  Ensure(sidewalks>0&&PlantFits(XZ(5000,1500),2.4f,2.2f),"open ground");
  Debug.Log($"PLANTING_PASS shoulders={tested} sidewalks={sidewalks} routes={routes.Count}");
 }
#endif
 // Evergreen ridges, pale birch groves, deciduous valleys and open meadow.
 int Biome(V p){
  if(p.x>3340||Abs(p.z)>1920){
   float v=PerlinNoise(43+p.x*.00113f,24+p.z*.00116f);
   return v<.31f?3:v<.45f?1:v<.62f?0:v<.74f?2:3;
  }
  float edge=80*Sin(p.x*.008f)+45*Sin(p.z*.015f);
  if(p.x>1400+edge||p.z< -910+edge)return 0;
  if(p.z>410+edge||p.x> -520+edge&&p.x< -180&&p.z> -210)return 1;
  if(p.z< -320+edge||p.x< -800+edge&&p.z>120)return 3;
  return 2;
 }
 void Trees(V at,float h,bool oak){
  if(InWorks(at)||OccupiedPlot(at,1.481f)||WaterMargin(at,2.34f)||Flat(at-XZ(3076,1113)).sqrMagnitude<10000||Reserved(at)||at.x< -1157||Clearance(at)<Max(2,h*.235f))return;
  int zone=oak&&InTown(at)?(at.z>7000?1:2):Biome(at);
  if(zone==3)return;
  if(zone==2&&!oak&&R.value<.24f)zone=0;
  V p=Ground(at,-.06f);
  float a=R.Range(0,360);
  Canopy(p,h,a,zone);
  // Other early scenery still uses this legacy stream for wall positions.
  if(zone!=0)for(int i=0;i<8;i++)R.Range(.8f,1.19f);
 }
 void StreetFurniture(V pos,V forward,int serial){
  if(Clearance(pos)<2.1f||Reserved(pos)||OccupiedPlot(pos,1.98f))return;
  V p=Ground(pos,PavementLift(pos)+.014f);Q q=Q.LookRotation(forward);float yaw=q.eulerAngles.y;
  void B(string mat,float x,float y,float z,float w,float h,float depth){
   Part(mat,p+q*new V(x,y,z),new V(w,h,depth),yaw);
  }
  B("B3AF9F/Concrete",0,-.166f,0,3.65f,.33f,1.85f);
  if(serial%3==0){
   B("7B8282/Concrete",0,.32f,0,2.34f,.72f,1.13f);
   B("D6D5C3",0,.69f,0,2.48f,.135f,1.21f);
   for(int j=-2;j<=2;j++)Sow(new Plant(p+q*new V(j*.43f,.69f,0),12,.72f,.606f,j*37));
   Block(p,"planter",1.23f,.63f,yaw);return;
  }
  PlaceProp("bench",p,forward,1.081f,.38f);
  PlaceProp("bin",p+q*new V(1.47f,0,.1f),forward,.32f);
 }
 void Verge(Route route){
  var path=route.path;
  for(int i=0;i<path.Length-1;i++){
   V p=path[i],right=route.Side(i);
   bool city=UrbanRoad(p.x,p.z)>=.99f;
   for(int s=-1;s<=1;s+=2){
    V side=right*s;
    if(city){
     if(i%11==6)StreetFurniture(p+side*(route.width+3.46f),-side,i/11+route.id+s);
     continue;
    }
    if(i%4==1&&Biome(p)!=3){
     V shrub=Ground(p+side*(route.width+R.Range(4.6f,9f)),-.08f);
     if(!PlantFits(shrub,2.4f,2.16f)||OccupiedPlot(shrub,1.72f))continue;
     float h=R.Range(.82f,1.68f);
     Sow(new Plant(shrub,i%3==0?12:13,h,h*1.62f,i*37));
    }
   }
  }
 }
}
