using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using U=UnityEngine.Vector2;
using Q=UnityEngine.Quaternion;
using R=UnityEngine.Random;
using static UnityEngine.Mathf;
public partial class Rivals{
 readonly V[] suburbs={XZ(2920,4680),XZ(3240,-5360),XZ(6060,-370),XZ(9820,4390),XZ(9150,-5760),XZ(3730,9040),XZ(1800,-8670)};
 readonly string[] names={"Bellaria","Montelago","Vetra","Aurelia","Ferrovia","Fontana","San Teo"};
 int oldRoads;
 int Zone(V p)=>p.x>6800?2:p.x>3510||Abs(p.z)>2100?1:0;
 bool Accessible(int zone)=>zone==0||(Has(0)&&(zone==1||Has(1)&&Has(2)));
 bool InTown(V p){foreach(V c in suburbs)if(Abs(p.x-c.x)<304&&Abs(p.z-c.z)<338)return true;return false;}
 void RegionFence(V before){
  int z=Zone(loc);
  if(Accessible(z)||Accessible(Zone(before))==false)return;
  loc=before;vel=V.zero;actual=0;spin=spinOut=breakaway=0;
  Notify(z==1?T("Заверши Porto Lume","Finish Porto Lume"):T("Заверши Costa Verde і Valle","Finish Costa Verde and Valle"));
 }
 void TownLabels(){
  for(int i=0;i<suburbs.Length;i++){
   U p=TownSpot(i);bool free=Accessible(Zone(suburbs[i]));
   Slab(p.x-53,p.y-13,106,26,Ink,4);
   Icon(free?Tiles:LockIcon,p.x-40,p.y,16,free?Ice:Gold);
   Label(p.x-31,p.y-14,81,28,names[i],14,free?White:Gold,true,M);
  }
  string m=!Has(0)?T("Регіони  /  Заверши Porto Lume","Regions  /  Finish Porto Lume"):!Accessible(2)?T("Схід  /  Заверши Costa Verde і Valle","East  /  Finish Costa Verde and Valle"):T("Усі райони відкриті","All districts unlocked");
  Slab(64,781,454,43,Ink);Label(77,780,423,44,m,17,Mint,true);
 }
 // A through highway becomes the avenue inside a town. Do not lay a
 // second traffic lane graph over the same pavement. Keep the numbered
 // roads and their centre stations so races and navigation share the turn.
 void Avenue(List<V> line,int town,bool east){
  V origin=suburbs[town];float d=town%2==0?114:137;
  float straight=3.08f*d,merge=straight+390;
  V axis=east?V.right:V.forward;
  for(int i=0;i<line.Count;i++){
   V delta=Flat(line[i])-origin;
   if(delta.sqrMagnitude>merge*merge*2.5f)continue;
   float u=V.Dot(delta,axis);
   if(Abs(u)>=merge)continue;
   V pinned=origin+axis*u;
   line[i]=Ground(V.Lerp(pinned,line[i],SmoothStep(0,1,InverseLerp(straight,merge,Abs(u)))));
  }
 }
 void CityApproach(int road,List<V> line){
  switch(road){
   case 40:Avenue(line,5,true);Avenue(line,3,false);break;
   case 41:Avenue(line,3,false);Avenue(line,4,false);Avenue(line,6,true);break;
   case 42:Avenue(line,6,true);break;
   case 43:Avenue(line,2,true);break;
   case 44:Avenue(line,0,false);Avenue(line,5,false);break;
   case 45:Avenue(line,1,false);break;
   case 46:Avenue(line,0,true);Avenue(line,3,true);break;
   case 47:Avenue(line,1,true);break;
   case 48:Avenue(line,2,false);break;
  }
 }
 // Former duplicate centre streets now connect outer neighbourhoods.
 // Their ids remain stable, including the two garage access roads.
 void BypassDistrict(V p,float d,bool east){
  V outwards=east?V.right:V.back,along=east?V.forward:V.right;
  var line=new List<V>();
  void Point(float u,float v)=>line.Add(Ground(p+outwards*(u*d)+along*(v*d)));
  // Quarter arcs feed a straight tangent in both directions. A tight
  // Catmull corner here could demand an abrupt nine-metre radius.
  int split=CeilToInt(.45f*d/3.8f),bend=CeilToInt(.45f*d*PI/7.6f),run=CeilToInt(1.1f*d/3.8f);
  for(int i=0;i<split;i++)Point(2+.45f*i/split,-1);
  for(int i=0;i<bend;i++){
   float a=i*.5f*PI/bend;
   Point(2.45f+.45f*Sin(a),-.55f-.45f*Cos(a));
  }
  for(int i=0;i<run;i++)Point(2.9f,-.55f+1.1f*i/run);
  for(int i=0;i<bend;i++){
   float a=i*.5f*PI/bend;
   Point(2.45f+.45f*Cos(a),.55f+.45f*Sin(a));
  }
  for(int i=0;i<=split;i++)Point(2.45f-.45f*i/split,1);
  AddWay(5.8f,line);
 }
 void ConnectTowns(){
  oldRoads=routes.Count;
  for(int id=0;id<suburbs.Length;id++){
   V p=suburbs[id];
   float d=id%2==0?114:137;
   for(int j=-2;j<=2;j++){
    if(j!=0||id==4)Street(j==0?7:5.2f,p+XZ(-2*d,j*d),p+XZ(2*d,j*d));
    else if(id==3)Street(6.4f,p,p+XZ(2*d,0)); // Avenue 46 ends here.
    else BypassDistrict(p,d,false);
    if(j!=0||id==6)Street(j==0?6.6f:5.2f,p+XZ(j*d,-2*d),p+XZ(j*d,2*d));
    else if(id==5)Street(6.4f,p,p+XZ(0,2*d)); // Avenue 44 ends here.
    else BypassDistrict(p,d,id!=4);
   }
   Street(6,p+XZ(-2*d,d),p+XZ(-2.5f*d,2.2f*d),p+XZ(-d,2.5f*d),p+XZ(0,2*d));
  }
 }
 void Districts(){
  var state=R.state;R.InitState(7694);
  for(int id=0;id<suburbs.Length;id++){
   V center=suburbs[id];float d=id%2==0?114:137;
   for(int x=-2;x<2;x++)for(int z=-2;z<2;z++){
    V c=center+XZ((x+.5f)*d,(z+.5f)*d);
    bool port=id==2||id==4;
    if(port&&(x+z)%2==0){
     Warehouse(c-XZ(18,0),90);Warehouse(c+XZ(17,0),-90);
     for(int n=0;n<5;n++){
      V container=Ground(c+XZ(12*n-24,34),1.1f);
      if(Clearance(container)<6)continue;
      Part(n%2==0?"A7432D":"34638D",container,new V(9,2.67f,3));Block(container,"freight",4.5f,1.5f);
     }
    }else if((x*4+z+id)%5==0){
     for(int j=0;j<14;j++)Tree(c+XZ(R.Range(-36,36),R.Range(-36,36)),R.Range(7,16),true);
    }else{
     int towers=id==3||id==0?7:id==6||id==1?3:5;
     for(int j=0;j<4;j++){
      V b=c+XZ((j<2?-1:1)*(d*.5f-23),(j%2==0?-1:1)*(d*.5f-20));
      House(b,R.Range(14,21),R.Range(12,17),R.Range(2,towers+1),j%2==0?180:0);
     }
     for(int k=-1;k<=1;k+=2){
      House(c+XZ(0,k*(d*.5f-21)),18,14,R.Range(2,towers+1),k>0?0:180);
      for(int n=-2;n<=2;n++){
       V tree=c+XZ(k*(d*.5f-11),n*18);
       Tree(tree,R.Range(7,11),true);
       // Keep the street trees in place and set the hedge back on the lawn.
       V hedge=tree-XZ(k*1.1f,0);
       if(!PlantFits(hedge,1.16f,3.8f))hedge-=XZ(k*1.1f,0);
       if(PlantFits(hedge,1.16f,3.8f))
        for(int m=-2;m<=2;m++)Sow(new Plant(Ground(hedge+XZ(0,m*.72f)),13,1.32f,1.27f,m*75));
      }
     }
     for(int j=0;j<5;j++)Tree(c+XZ(j*12-24,Sin(j)*9),R.Range(7,13),true);
    }
   }
   if(id==1||id==5||id==6)for(int j=0;j<9;j++)Mill(center+XZ(-680+j*80,460+40*Sin(j)));
   Flush();
  }
  for(int k=40;k<originalWays;k++){
   Route route=routes[k];bool town=k>=oldRoads&&k<originalWays;int n=route.path.Length;
   int gap=town?10:29;
   for(int j=6;j<n-1;j+=gap){
    V p=route.path[j],side=route.Side(j)*(j%3==0?1:-1);
    V post=p+side*(route.width+2.2f);
    if(Clearance(post)>1.6f){
     if(town||j%4==0)Lamp(post,-side,town);else Roadside("marker",post,side,.11f);
    }
    if(town){
     V q=p-side*(route.width+3.82f);
     if(Clearance(q)>3.2f)StreetFurniture(q,side,k+j);
     if(j%3==0)Tree(p+side*(route.width+5.6f),8,true);
    }else if(!InTown(p)){
     if(!InWorks(p+side*36)&&j%8==0)House(p+side*36,16,12,2,Q.LookRotation(-side).eulerAngles.y);
     if(j%5==0)Roadside("sign",p-side*(route.width+2.8f),side,.14f);
     if(j%7==0)for(int a=0;a<4;a++)Tree(p+side*R.Range(15,75)+XZ(R.Range(-20,20),R.Range(-20,20)),R.Range(9,18),false);
     if(j%23==0)Mill(p+side*113);
    }
   }
  }
  Flush();R.state=state;
 }
}
