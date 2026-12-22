using UnityEngine;
using static UnityEngine.Mathf;
using Q=UnityEngine.Quaternion;
using V=UnityEngine.Vector3;
public partial class Rivals{
 int shelters,speedPosts,powerPoles;
 V stopCheck,speedCheck,stopFront;
#if !RR_BOT
 readonly Mesh[] limitPlate=new Mesh[4];
 void Placard(int i,V p,V front,float width,float height,bool lit=true){
  V left=V.Cross(front,V.up).normalized;
  Blocks(p).Plane(25+i,0xffffff,p,left*width,V.up*height,1,1,lit?1:0);
 }
#endif
 bool Limit(V point,V face,int index){
  if(CoversNotice(point)||!Vacant(point,.74f,.154f))return false;
  V p=AtPaving(point,-.07f);
  int id=barriers.Count;
  PlaceProp("speed",p,face,.099f);
  if(barriers.Count==id)return false;
  if(speedPosts++==0)speedCheck=p;
#if !RR_BOT
  if(!limitPlate[index]){
   var mesh=new Fabric();
   V center=new V(0,2.429f,.096f);
   mesh.Disc(37+index,0xffffff,center,V.left,V.up,.411f);
   mesh.Disc(alloy,0x96A1A3,center-V.forward*.052f,V.right,V.up,.411f);
   limitPlate[index]=mesh.Finish("Enamel "+(30+index*20));
  }
  var plate=new GameObject("Limit",typeof(MeshFilter),typeof(MeshRenderer));plate.layer=9;
  plate.transform.SetParent(loose[id].t,false);
  plate.GetComponent<MeshFilter>().sharedMesh=limitPlate[index];
  plate.GetComponent<MeshRenderer>().sharedMaterial=facadePaint;
#endif
  return true;
 }
 bool BusStop(V at,V front,int line){
  V side=V.Cross(V.up,front);
  for(int i=-3;i<=3;i++){
   V q=at+side*i;
   if(!Vacant(q,1.33f,.741f)||Abs(SurfaceHeight(q)-SurfaceHeight(at))>.38f)return false;
  }
  if(OccupiedPlot(at-front*1.231f,1.471f))return false;
  V p=AtPaving(at,.089f);
  Q q0=Q.LookRotation(front);
  RegisterSolid(p,"shelter",3.02f,.858f,q0.eulerAngles.y,0);
  if(shelters++==0){stopCheck=p;stopFront=front;}
#if !RR_BOT
  var frames=Blocks(p);var trim=Trimwork(p);
  int metal=0x233234,panel=0x41555B;
  int accent=line==0?0x045A86:line==1?0xB8472E:line==2?0x0D7252:0xE6A93C;
  V Pt(float x,float y,float z)=>p+side*x+V.up*y+front*z;
  void Bay(int mat,int c,float x,float y,float z,float w,float h,float d){
   frames.Box(mat,c,Pt(x,y,z),new V(w,h,d),q0);
  }
  // Recessed kerb, anodised frame, lit route boards and rain awning.
  Bay(trackSlab,0xB6B6AE,0,-.176f,0,6.42f,.363f,2.254f);
  Bay(alloy,metal,0,2.66f,.10f,6.51f,.17f,2.472f);
  Bay(0,accent,0,2.685f,.10f,6.54f,.073f,2.49f);
  Bay(0,0xE7DDC8,0,2.551f,0,6.327f,.086f,1.973f);
  Bay(neon,0xFFEACB,0,2.484f,.075f,4.61f,.073f,.132f);
  Bay(shopGlass,panel,0,1.383f,-.82f,5.912f,2.216f,.056f);
  Bay(0,accent,0,1.105f,-.82f,5.922f,.087f,.064f);
  for(int i=-2;i<=2;i++){
   Bay(alloy,metal,i*1.476f,1.251f,-.823f,.097f,2.729f,.139f);
   if(i!=2&&i!=-2)continue;
   Bay(alloy,metal,i*1.476f,1.28f,.79f,.106f,2.751f,.123f);
   Bay(alloy,metal,i*1.476f,1.363f,0,.126f,2.281f,1.579f);
   for(int s=-1;s<=1;s+=2){
    V sign=Pt(i*1.476f+.071f*s,1.386f,0);
    Placard((line+(i>0?1:0))%4,sign,side*s,1.412f,2.092f);
   }
  }
  Bay(alloy,metal,-2.192f,1.441f,-.703f,1.278f,1.929f,.161f);
  Placard(4+line,Pt(-2.192f,1.441f,-.617f),front,1.178f,1.836f);
  Bay(alloy,metal,2.51f,2.223f,1.352f,.763f,.797f,.119f);
  Placard(8+line,Pt(2.51f,2.223f,1.423f),front,.707f,.734f);
  for(int i=0;i<5;i++){
   Bay(0,0x946343,.647f,.498f,-.52f+.137f*i,3.67f,.071f,.115f);
   if(i<3)Bay(0,0x976141,.647f,.752f+.143f*i,-.509f,3.67f,.101f,.091f);
  }
  for(int i=-1;i<=1;i++){
   float x=.647f+i*1.519f;
   Bay(alloy,metal,x,.257f,-.242f,.11f,.495f,.375f);
   Bay(alloy,metal,x,.757f,-.578f,.051f,.702f,.091f);
   trim.Beam(alloy,panel,Pt(x,.69f,-.491f),Pt(x,.69f,.016f),.057f,.063f);
   trim.Beam(alloy,panel,Pt(x,.69f,.016f),Pt(x,.42f,.016f),.053f,.057f);
  }
  RegisterLight(-1,Pt(0,2.476f,.066f),p+front*1.13f,false,true);
#endif
  return true;
 }
 void Substation(Route route,float first,float last,int sign,float inset=2.94f){
  V prev=V.zero,priorSide=V.zero;
  float maxDist=Min(last,Extent(route)-8);
  for(float along=first;along<maxDist;along+=38.91f){
   V pos=StreetAt(route,along,1,out V f,out _);
   V side=V.Cross(V.up,f)*sign;
   V basePoint=pos+side*(route.width+inset);
   if(CoversNotice(basePoint)||!Vacant(basePoint,1.437f))continue;
   V p=AtPaving(basePoint,-.138f);
   V top=p+V.up*9.787f;
   RegisterSolid(p,"utility",.187f,0,0,0);
   powerPoles++;
#if !RR_BOT
   var mesh=Blocks(p);
   var detail=Trimwork(p);
   mesh.Beam(0,0x695446,p,top,.216f,.216f);
   mesh.Beam(alloy,0x65777E,p-V.up*.1f,p+V.up*1.958f,.292f,.291f);
   mesh.Beam(alloy,0x3C484C,top-side*1.39f,top+side*1.39f,.128f,.189f);
   for(int k=-1;k<=1;k+=2){
    V mount=top+side*(1.016f*k);
    detail.Beam(0,0x394347,top-V.up*.81f,mount,.079f,.076f);
    detail.Beam(shopGlass,0x719385,mount,mount+V.up*.26f,.173f,.159f);
   }
   if(prev!=V.zero&&Flat(prev-top).sqrMagnitude<82*82){
    bool ok=true;
    for(int n=1;n<=7;n++){
     V test=V.Lerp(prev,top,n/8f);
     if(test.y-SurfaceHeight(test)<7.05f||OccupiedPlot(test,.31f)){
      ok=false;break;
     }
    }
    if(ok)for(int n=-1;n<=1;n++){
     V start=prev+priorSide*n+V.up*(n==0?-.89f:.242f);
     V end=top+side*n+V.up*(n==0?-.89f:.242f);
     V point=start;
     for(int i=1;i<=8;i++){
      float t=i*.125f;
      V next=V.Lerp(start,end,t)-V.up*(4*t*(1-t)*(n==0?.576f:1.02f));
      detail.Beam(0,0x292E35,point,next,.031f,.031f);
      point=next;
     }
    }
   }
   prev=top;priorSide=side;
#endif
  }
 }
 void Transit(){
  // A bus bay or plaque must leave the crosswalk clear along its full length.
  bool PlaceStop(Route r,float dist,int side,int number){
   for(int i=0;i<9;i++){
    float m=dist+(i%2==0?1:-1)*((i+1)/2)*4.51f;
    if(m<15||m>Extent(r)-15)continue;
    V p=StreetAt(r,m,1,out V dir,out _);
    V inward=V.Cross(dir,V.up)*side;
    if(BusStop(p-inward*(r.width+3.487f),inward,number))return true;
   }
   return false;
  }
  foreach(int id in new[]{1,17,19,21,25,28}){
   Route r=routes[id];
   int line=id==1?0:id==19?1:id==25||id==28?2:3;
   float first=id==1?1281:61;
   float step=id>=23?216:id==1?222:196;
   for(float j=first;j<(id==1?2350:Extent(r)-24);j+=step){
    PlaceStop(r,j,-1,line);PlaceStop(r,j+33,1,line);
   }
  }
  for(int i=0;i<suburbs.Length;i++){
   int avenue=oldRoads+i*11+4;
   for(int j=0;j<2;j++){
    Route r=routes[avenue+j];
    for(int s=-1;s<=1;s+=2)PlaceStop(r,Extent(r)*(.5f+.22f*s)+j*21,s,i%4);
   }
   Substation(routes[avenue-2],21,700,1);
  }
  foreach(int id in new[]{16,22,23,30,25})Substation(routes[id],35,1046,id%2==0?1:-1);
  foreach(var r in routes){
   if(r.id==0||r.sharedApproach||r.gravel)continue;
   float size=Extent(r);
   for(int s=-1;s<=1;s+=2){
    for(float distance=57.7f;distance<size-15;distance+=673.2f){
     V p=StreetAt(r,s==1?distance:size-distance,s,out V dir,out _);
     if(InBore(p,18)||FloorRise(p)>.15f)continue;
     bool town=UrbanRoad(p.x,p.z)>.45f;
     Limit(p+V.Cross(V.up,dir)*(r.width+1.436f),-dir,town?r.width>5.9f?1:0:r.width>6.2f?3:2);
    }
   }
  }
  Debug.Log($"TRANSIT shelters={shelters} limits={speedPosts} grid={powerPoles}");
 }
}
