using UnityEngine;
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
   U p=WorldMap(suburbs[i]);bool free=Accessible(Zone(suburbs[i]));
   float dx=i==0?12:0;
   Slab(p.x-53+dx,p.y-13,106,26,Ink,4);
   Icon(free?Tiles:LockIcon,p.x-40+dx,p.y,16,free?Ice:Gold);
   Label(p.x-31+dx,p.y-14,81,28,names[i],14,free?White:Gold,true,M);
  }
  string m=!Has(0)?T("Регіони  /  Заверши Porto Lume","Regions  /  Finish Porto Lume"):!Accessible(2)?T("Схід  /  Заверши Costa Verde і Valle","East  /  Finish Costa Verde and Valle"):T("Усі райони відкриті","All districts unlocked");
  Slab(64,781,454,43,Ink);Label(77,780,423,44,m,17,Mint,true);
 }
 void ConnectTowns(){
  oldRoads=routes.Count;
  for(int id=0;id<suburbs.Length;id++){
   V p=suburbs[id];
   float d=id%2==0?114:137;
   for(int j=-2;j<=2;j++){
    Street(j==0?7:5.2f,p+XZ(-2*d,j*d),p+XZ(2*d,j*d));
    Street(j==0?6.6f:5.2f,p+XZ(j*d,-2*d),p+XZ(j*d,2*d));
   }
   Street(6,p+XZ(-2*d,d),p+XZ(-2.5f*d,2.2f*d),p+XZ(-d,2.5f*d),p+XZ(0,2*d));
  }
 }
 void Mill(V p){
  if(InBore(p,26))return;
  if(Clearance(p)<8)return;
  p=Ground(p,-1);Block(p,"mill",1.16f);
  V top=p+V.up*35;Rod("DDE5E4",p,top,2.31f);
  Part("CACCD0",top,new V(3.9f,2.1f,2.2f));
  for(int i=0;i<3;i++){
   V blade=Q.Euler(i*120+21,0,0)*V.up;
   Rod("EBEADA",top-V.right*2,top-V.right*2+blade*16,.88f,cube);
   Rod("E96D55",top-V.right*2+blade*16,top-V.right*2+blade*17,.83f,cube);
  }
 }
 void Warehouse(V p,float yaw){
  if(Clearance(p)<19)return;p=Ground(p);
  Block(p,"warehouse",14,10,yaw);var q=Q.Euler(0,yaw,0);
  void B(string c,float x,float y,float z,float a,float b,float d){Part(c,p+q*new V(x,y,z),new V(a,b,d),yaw);}
  B("788691/Concrete",0,2,0,28,13,20);
  B("1A3847",0,8.6f,0,29,.72f,21);B("EF8C39",0,7.7f,-10,28,.44f,.31f);
  for(int j=-1;j<=1;j++){
   B("354659",8*j,2,-10,5.56f,7,.26f);
   for(int k=0;k<7;k++)B("8C959C",8*j,k*.71f,-10.18f,5.65f,.081f,.13f);
   B("FFF2B7/light",8*j,6.28f,-10.25f,3.41f,.17f,.32f);
   B("97A3AE",8*j,9.5f,0,4.4f,1.36f,3.84f);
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
     if(j%8==0)House(p+side*36,16,12,2,Q.LookRotation(-side).eulerAngles.y);
     if(j%5==0)Roadside("sign",p-side*(route.width+2.8f),side,.14f);
     if(j%7==0)for(int a=0;a<4;a++)Tree(p+side*R.Range(15,75)+XZ(R.Range(-20,20),R.Range(-20,20)),R.Range(9,18),false);
     if(j%23==0)Mill(p+side*113);
    }
   }
  }
  Flush();R.state=state;
 }
}
