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
  if(Reserved(p)||Flat(p-overlook).sqrMagnitude<27*27)return false;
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
  if(Flat(at-XZ(3076,1113)).sqrMagnitude<10000||Reserved(at)||at.x< -1157||Clearance(at)<Max(2,h*.235f))return;
  int zone=oak&&InTown(at)?(at.z>7000?1:2):Biome(at);
  if(zone==3)return;
  if(zone==2&&!oak&&R.value<.24f)zone=0;
  bool birch=zone==1;
  V p=Ground(at,-.46f);
  float d=h*(birch?.028f:zone==0?.047f:.064f);
  Block(p,"tree",d*.5f);
  float a=R.Range(0,360);
  string bark=birch?"E9E4CC/birch":"604334/Stone";
  Rod(bark,p,p+V.up*h*.87f,d);
  if(zone==0){
   for(int i=0;i<7;i++){
    float radius=h*(.197f-i*.022f);
    Part(i<2?"103D32/leaf":i<5?"22543B/leaf":"3E7450/leaf",p+V.up*h*(.185f+i*.106f),new V(radius,h*.345f,radius),a+i*57,fir);
   }
   for(int j=0;j<6;j++){
    V outDir=Q.Euler(0,a+j*137,0)*V.forward;
    Part("22543B/leaf",p+h*(V.up*(.192f+.04f*j)+outDir*(.135f-.006f*j)),new V(h*.067f,h*.148f,h*.072f),a+j*137,fir);
   }
   return;
  }
  for(int i=0;i<8;i++){
   float rise=.51f+i*.057f;
   V outDir=Q.Euler(0,a+i*137,0)*V.forward;
   V end=p+h*(outDir*(birch?.115f:.217f)*(1-i*.094f)+V.up*rise);
   if(i<7)Rod(bark,p+V.up*h*(rise-.235f),end,d*.37f);
   float size=h*(birch?.127f:.186f)*R.Range(.8f,1.19f);
   string leaf=birch?(i%2==0?"9DAE41/leaf":"699335/leaf"):i<3?"335929/leaf":i%2==0?"608538/leaf":"4A7633/leaf";
   Part(leaf,end,new V(size,size*1.28f,size),i*46,broad);
   Part(leaf,end+outDir*size*.72f-V.up*size*.4f,new V(size*.59f,size*.84f,size*.59f),a+i*67,broad);
  }
 }
 void StreetFurniture(V pos,V forward,int serial){
  if(Clearance(pos)<2.1f||Reserved(pos))return;
  V p=Ground(pos,PavementLift(pos)+.014f);Q q=Q.LookRotation(forward);float yaw=q.eulerAngles.y;
  void B(string mat,float x,float y,float z,float w,float h,float depth){
   Part(mat,p+q*new V(x,y,z),new V(w,h,depth),yaw);
  }
  B("B3AF9F/Concrete",0,-.166f,0,3.65f,.33f,1.85f);
  if(serial%3==0){
   B("7B8282/Concrete",0,.32f,0,2.34f,.72f,1.13f);
   B("D6D5C3",0,.69f,0,2.48f,.135f,1.21f);
   for(int j=-2;j<=2;j++)Part("598538/leaf",p+q*new V(j*.43f,.91f,0),new V(.6f,.52f,.58f),j*37,broad);
   Block(p,"planter",1.23f,.63f,yaw);return;
  }
  for(int j=-2;j<=2;j++)B("B6763D/Stone",0,.49f,j*.117f,2.13f,.063f,.102f);
  for(int j=0;j<4;j++)B("AD6632/Stone",0,.63f+.132f*j,-.28f-.026f*j,2.13f,.106f,.06f);
  for(int s=-1;s<=1;s+=2){
   B("283841",s*.81f,.269f,0,.1f,.56f,.52f);
   B("283841",s*.81f,.711f,-.362f,.065f,.84f,.074f);
   B("283841",s*.943f,.694f,0,.072f,.05f,.51f);
   B("283841",s*.943f,.581f,.226f,.072f,.22f,.069f);
  }
  Block(p,"bench",1.081f,.38f,yaw);
  V bin=p+q*new V(1.47f,0,.1f);
  Rod("273C45",bin,bin+V.up*.981f,.592f);
  Rod("B7C9B5",bin+V.up*.84f,bin+V.up*.891f,.64f);
  Block(bin,"bin",.32f);
 }
 void Verge(Route route){
  var path=route.path;
  var verts=new List<V>();var colors=new List<Color>();var tri=new List<int>();
  void Bake(){
   if(verts.Count==0)return;
   var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetColors(colors);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();
   var obj=new GameObject("Meadow",typeof(MeshFilter),typeof(MeshRenderer));obj.layer=9;obj.transform.SetParent(root,false);
   obj.GetComponent<MeshFilter>().sharedMesh=mesh;
   var mr=obj.GetComponent<MeshRenderer>();mr.sharedMaterial=Mat("FFFFFF/blade");mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   verts.Clear();colors.Clear();tri.Clear();
  }
  for(int i=0;i<path.Length-1;i++){
   if(i%31==0)Bake();
   V p=path[i],right=route.Side(i);int zone=Biome(p);
   bool city=UrbanRoad(p.x,p.z)>=.99f;
   for(int s=-1;s<=1;s+=2){
    V side=right*s;
    if(city){
     if(i%11==6)StreetFurniture(p+side*(route.width+3.46f),-side,i/11+route.id+s);
     continue;
    }
    if(i%4==1){
     V shrub=Ground(p+side*(route.width+R.Range(4.6f,9f)),-.14f);
     // Five offsets, up to 1.25 m scale and 25% mesh roughness.
     if(PlantFits(shrub,2.4f,2.16f))for(int k=0;k<5;k++){
      float d=R.Range(.48f,1.25f);
      Part(k%2==0?"668C36/leaf":"395E2F/leaf",shrub+new V(k*.41f-.82f,d*.38f,Sin(k)*.58f),new V(d,d*.84f,d),k*41,broad);
     }
    }
    int tufts=zone==3?8:4;
    for(int j=0;j<tufts;j++){
     V q=V.Lerp(p,path[i+1],R.value)+side*(route.width+R.Range(2.45f,zone==3?8:5));
     if(!PlantFits(q,.55f,.55f))continue;
     q=Ground(q,-.155f);
     float h=R.Range(.21f,zone==3?.83f:.54f);
     Color c=zone==3?C(0xC8B354):zone==0?C(0x658241):C(0x9BAE46);
     for(int k=0;k<6;k++){
      float a=k*2.41f+j;V d=new V(Sin(a),0,Cos(a)),u=q+d*(k*.082f);
      V w=V.Cross(d,V.up)*.044f;
      int z=verts.Count;verts.Add(u-w);verts.Add(u+w);verts.Add(u+V.up*h*R.Range(.71f,1.26f)+d*.133f);
      colors.Add(c*.34f);colors.Add(c*.43f);colors.Add(k==5&&j==3?Gold:c);
      tri.Add(z);tri.Add(z+1);tri.Add(z+2);
     }
    }
   }
  }
  Bake();
 }
}

