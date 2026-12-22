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
 void House(V at,float w,float depth,int floors,float yaw){
  float radius=Sqrt(w*w+depth*depth)*.5f+1.4f;
  if(Reserved(at)||Clearance(at)<radius)return;
  V p=Ground(at);
  Q rot=Q.Euler(0,yaw,0);
  float h=floors*3.5f;
  Block(p,"house",w*.5f+.25f,depth*.5f+.25f,yaw);
  string wall=new[]{"D6C9AF/Concrete","E8C58E/Concrete","ABB8BC/Concrete","E3AA8E/Concrete","F3E6D1/Concrete"}[R.Range(0,5)];
  string tile=R.value>.5f?"924533/Stone":"504F52/Stone";
  void B(string mat,float x,float y,float z,float a,float b,float c){
   Part(mat,p+rot*new V(x,y,z),new V(a,b,c),yaw);
  }
  B("696865/Concrete",0,-.94f,0,w+.36f,3.4f,depth+.36f);
  B(wall,0,h*.5f+.27f,0,w,h-.5f,depth);
  B("EFE6CA",0,h,0,w+.72f,.29f,depth+.72f);
  if(floors<5){
   Part(tile,p+V.up*(h+.13f),new V(w+1.26f,2.88f,depth+1.27f),yaw,roof);
   B("9C6754",w*.23f,h+2.1f,1.84f,.95f,3.16f,.85f);
   B("453940",w*.23f,h+3.72f,1.84f,1.13f,.23f,1);
  }else{
   B("53616B",0,h+.22f,0,w,.28f,depth);
   B("90958E",w*.2f,h+1.1f,0,4.6f,1.75f,4.5f);
  }
  for(int s=-1;s<=1;s+=2){
   for(int d=-1;d<=1;d+=2){
    B("F2DEC2",s*(w*.5f-.21f),h*.5f,d*depth*.5f,.49f,h,.35f);
    B("485360",s*(w*.5f-.58f),h*.5f,d*(depth*.5f+.15f),.12f,h,.135f);
   }
   for(int i=0;i<floors;i++){
    B("DDD4BC",0,3.5f*i+.36f,s*depth*.5f,w+.21f,.187f,.31f);
    float cy=1.98f+i*3.5f;
    int cols=FloorToInt(w/3.1f);
    for(int j=0;j<cols;j++){
     float x=(j+.5f)*w/cols-w*.5f,z=s*depth*.5f;
     if(i==0&&j==cols/2){
      B("45362C",x,1.49f,z,2.14f,2.98f,.21f);
      B("275066/car",x,1.84f,z+s*.13f,1.62f,1.67f,.06f);
      B("963B31",x,3.06f,z+s*.6f,3.22f,.24f,1.49f);
      for(int l=-3;l<=3;l++)B(l%2==0?"EFC980":"963B31",x+l*.45f,2.925f,z+s*1.291f,.45f,.297f,.088f);
      B("EBBC78/light",x+1.23f,2.45f,z+s*.21f,.24f,.38f,.22f);
      B("BCC3C6",x,.13f,z+s*.5f,2.55f,.29f,.91f);continue;
     }
     B("E6E5D7",x,cy,z,1.92f,2.02f,.19f);
     B((i+j+floors)%6==0?"63574A/window":"14252D/window",x,cy,z+s*.115f,1.69f,1.82f,.09f);
     B("ACB9B9",x,cy,z+s*.174f,.075f,1.82f,.038f);
     B("D2C8AC",x,cy-1,z+s*.17f,2.1f,.14f,.44f);
     if(i>0&&(j+i)%4==0){
      B("91533A",x,cy-.89f,z+s*.353f,1.49f,.28f,.29f);
      B("538444",x,cy-.67f,z+s*.34f,1.41f,.24f,.31f);
     }
     if(i>0&&j%3==0){
      B("D2C8AC",x,cy-1.41f,z+s*.62f,2.7f,.21f,1.43f);
      B("404747",x,cy-.45f,z+s*1.24f,2.63f,.09f,.1f);
      for(int u=-1;u<=1;u++)B("404747",x+u*1.25f,cy-.94f,z+s*1.24f,.068f,.98f,.08f);
     }
    }
    for(int k=-1;k<=1;k++){
     B("172934/window",s*w*.5f,cy,k*depth*.305f,.19f,1.86f,1.89f);
     B("EAE3CB",s*w*.5f,cy-.97f,k*depth*.305f,.51f,.14f,2.05f);
    }
   }
  }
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
  foreach(var rt in routes){if(rt.id<35)Furnish(rt);}
  for(int row=-5;row<5;row++)for(int col=0;col<8;col++){
   float x=300+col*110,z=row*98;
   for(int k=0;k<3;k++)for(int t=0;t<2;t++){
    float a=x+22+32*k,b=z+(t==0?21:77);
    if(col>=6)a+=52;
    if(R.value<.2f){Tree(XZ(a,b),12,true);continue;}
    House(XZ(a,b),R.Range(14,20),R.Range(11,15),R.Range(2,col<4?6:4),t*180);
   }
   for(int i=0;i<4;i++)Tree(XZ(x+11,z+15+i*22),R.Range(6,10),true);
  }
  for(int j=0;j<170;j++){
   V q=road[R.Range(0,N)]+XZ(R.Range(-320,320),R.Range(-240,240));
   if(q.x>220&&Abs(q.z)<560||q.x< -1130)continue;
   for(int k=0;k<8;k++)Tree(q+XZ(R.Range(-40,40),R.Range(-40,40)),R.Range(8,19),false);
  }
  Viewpoint();Flush();foreach(var rt in routes)if(rt.id<35)Verge(rt);Flush();Districts();Coast();FuelStops();TreeLine();Debug.Log("STATIC_SHAPES "+barriers.Count);
#if RR_VERIFY
  CheckPlanting();
#endif
 }
}

