using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using R=UnityEngine.Random;
using static UnityEngine.Mathf;
using System.Collections.Generic;
public partial class Rivals{
 Mesh pipe,roof,stone,broad,fir;
 Mesh Rings(int n,float[] heights,float[] rad,float rough,float sag=0){
  var v=new List<V>();var tr=new List<int>();
  for(int k=0;k<rad.Length;k++){
   for(int i=0;i<n;i++){
    float a=i*PI*2/n+k*.12f;
    float r=rad[k]*(1+rough*R.Range(-1f,1f));
    v.Add(new V(Cos(a)*r,heights[k]+rough*.08f*R.Range(-1f,1f)-sag*r*(i%2),Sin(a)*r));
    if(k==0)continue;int p=k*n+i,q=k*n+(i+1)%n;
    tr.AddRange(new[]{p-n,p,q,q,q-n,p-n});
   }
  }
  Mesh m=new Mesh{vertices=v.ToArray(),triangles=tr.ToArray()};m.RecalculateNormals();return m;
 }
 void Geometry(){
  pipe=Rings(10,new[]{-.5f,-.5f,.5f,.5f},new[]{0,.5f,.405f,0},0);
  stone=Rings(9,new[]{-.15f,0,.39f,.73f,.8f},new[]{0,.95f,.78f,.45f,0},.25f);
  broad=Rings(8,new[]{-.68f,-.35f,.02f,.44f,.67f},new[]{0,.79f,1,.75f,0},.25f);
  fir=Rings(14,new[]{.065f,.11f,.35f,1f},new[]{0,1,.53f,0},.29f,.205f);
  roof=new Mesh{vertices=new[]{new V(-.5f,0,-.5f),new V(.5f,0,-.5f),new V(.5f,0,.5f),new V(-.5f,0,.5f),new V(-.36f,1,0),new V(.36f,1,0)},triangles=new[]{0,4,5,0,5,1,2,5,4,2,4,3,1,5,2,3,4,0}};roof.RecalculateNormals();
 }
 void Rod(string mat,V a,V b,float diameter,Mesh shape=null){
  var k=(mat,FloorToInt(a.x/360),FloorToInt(a.z/360));
  if(!batches.TryGetValue(k,out var group))batches[k]=group=new List<CombineInstance>();
  group.Add(new CombineInstance{mesh=shape??pipe,transform=Matrix4x4.TRS((a+b)*.5f,Q.FromToRotation(V.up,b-a),new V(diameter,(a-b).magnitude,diameter))});
 }
 void Tree(V at,float h,bool oak)=>Trees(at,h,oak);
 void Lamp(V at,V side,bool city){
  Roadside(city?"citylamp":"lamp",at,side,.24f);
 }
 void Furnish(Route route){
  var path=route.path;int id=route.id;float w=route.width;
  for(int i=0;i<path.Length-1;i++){
   V p=path[i],r=route.Side(i);
   bool city=p.x>192&&p.x<1360&&Abs(p.z)<500;
   for(int s=-1;s<=1;s+=2){
    V side=r*s;
    if(i%(id==0?11:15)==3)Lamp(p+side*(w+2.2f),-side,city);
    if(id==0&&i%4==0&&Clearance(p+side*9.3f,id)>3){
     Roadside("marker",p+side*9.3f,route.Side(i),.112f);
    }
    if(id==0&&s<0&&(i<165||i>1070||i>700&&i<907)){
     V a=Ground(p+side*9.85f,.67f),b=Ground(path[i+1]-route.Side(i+1)*9.85f,.67f);
     if(Clearance(a,id)>4&&Clearance(b,id)>4&&Clearance((a+b)/2,id)>4){
      Rod("A2ADB2",a,b,.31f,cube);Rod("63717D",a-V.up*.34f,b-V.up*.34f,.14f,cube);
      Rod("404A51",a-V.up*.91f,a,.19f,cube);
      Block((a+b)/2,"rail",.177f,Flat(b-a).magnitude/2+.01f,Q.LookRotation(Flat(b-a)).eulerAngles.y);
     }
    }
    if(i%36==13&&s==1)Roadside("sign",p+side*(w+1.63f),-V.Cross(side,V.up),.18f);
    if(!city&&i%5==0){
     V q=p+side*R.Range(w+5,w+31);
     Tree(q,R.Range(7f,17f),R.value<.27f);
    }
    if(!city&&i%11==0){
     V q=Ground(p+side*R.Range(13,45),-.32f);float size=R.Range(1.5f,5.2f);
     if(Flat(q-XZ(3076,1113)).sqrMagnitude>10000&&!Reserved(q)&&Clearance(q)>size+1&&q.x>-1157){
      int yaw=R.Range(0,360);
      if(!PlantFits(q,size*1.19f,size*1.19f))continue;
      Part("766F62/Stone",q,new V(size,size*.94f,size),yaw,stone);
      Block(q,"rock",size*.87f);
     }
    }
   }
  }
 }
 void Viewpoint(){
  V p=Ground(XZ(3076,1113));float slope=Up(p).x;
  // Open viewing deck on the West side of the summit turn.
  var path=routes[31].path;int j=0;
  for(int i=1;i<path.Length;i++)if((p-path[i]).sqrMagnitude<(p-path[j]).sqrMagnitude)j=i;
  p=path[j];var right=routes[31].Side(j);
  if(right.x>0)right=-right;
  overlook=p+right*14.5f;
  V tangent=V.Cross(V.up,right);
  for(int i=-17;i<=17;i++){
   V a=Ground(p+tangent*i+right*6,.01f),b=Ground(p+tangent*i+right*23,.01f);
   if(i<17){V c=Ground(a+tangent,.01f),d=Ground(b+tangent,.01f);var deck=new Mesh{vertices=new[]{a,b,c,d},triangles=new[]{0,2,1,2,3,1}};deck.RecalculateNormals();Surface("9D9584/Concrete",deck);}
   if(i%3==0)Roadside("marker",b,tangent,.14f);
  }
 }
 void Landscape(){
  R.InitState(928);root=world=new GameObject("Valdoria").transform;
  Geometry();Network();Locations();TerrainTiles();
#if !RR_BOT
  OpenShops();MountShutters();
#endif
  BuildMarkers();checkpointArch.SetActive(false);
  foreach(var rt in routes){if(rt.id<35)Furnish(rt);}
  TrafficLights();
  Capital();
  for(int j=0;j<170;j++){
   V q=road[R.Range(0,N)]+XZ(R.Range(-320,320),R.Range(-240,240));
   if(q.x>220&&Abs(q.z)<560||q.x< -1130)continue;
   for(int k=0;k<8;k++)Tree(q+XZ(R.Range(-40,40),R.Range(-40,40)),R.Range(8,19),false);
  }
  Viewpoint();Flush();foreach(var rt in routes)if(rt.id<35)Verge(rt);Flush();Districts();Coast();FuelStops();
  Aerodrome();Quarry();Transit();Villages();Agriculture();Courtyards();Panoramas();HighwayEdges();
#if !RR_BOT
  FlushStreets();Flyways();
#endif
  Debug.Log($"CIVIC lots={estates.Count} squares={squares} parking={parkCount} parked={bays}");
  TreeLine();Debug.Log("STATIC_SHAPES "+barriers.Count);
#if RR_VERIFY
  CheckPlanting();
#endif
 }
}

