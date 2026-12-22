using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 void BuildDepot(int i,V site,Q yaw){
#if !RR_BOT
  var shell=Blocks(site);
  var fine=Trimwork(site);
  V x=yaw*V.right,front=yaw*V.back;
  V P(float a,float h,float z)=>site+x*a+V.up*h+front*z;
  void Box(Fabric book,int mat,int c,float a,float h,float z,float w,float tall,float deep){
   book.Box(mat,c,P(a,h,z),new V(w,tall,deep),yaw);
  }
  void Wall(int mat,int c,float a,float h,float z,float w,float tall,float deep)=>Box(shell,mat,c,a,h,z,w,tall,deep);
  void Trim(int mat,int c,float a,float h,float z,float w,float tall,float deep)=>Box(fine,mat,c,a,h,z,w,tall,deep);
  const int black=0x18232B,iron=0x465462,seal=0x0C141B,cream=0xE5E2CE,strip=0x4EFACB,raw=0xB6BAB8;
  bool alpine=site.y>285,coastal=site.x<180;
  int cladding=alpine?weatherboard:i%3==1?clay:i%3==2?lime:industrialSheet;
  int stone=alpine?0x90634A:cladding==clay?0xB39588:cladding==lime?0xA6A396:coastal?0x506678:0x52616A;
  float roof=6.66f;
  // Recess the central workshop. The opaque foundations extend below
  // the slope, but the continuous drivable ground also runs indoors.
  Wall(industrialSheet,iron,0,1.66f,-5.17f,18.96f,9.54f,.79f);
  Wall(alloy,seal,0,5.87f,0,18.91f,1.46f,11.26f);
  Wall(alloy,black,0,4.97f,5.3f,19.2f,1.09f,.87f);
  for(int s=-1;s<=1;s+=2){
   Wall(cladding,stone,s*6.16f,1.29f,-.36f,6.61f,8.61f,10.58f);
   Wall(trackSlab,0x787B7B,s*6.16f,-.64f,0,6.66f,2.78f,10.99f);
   Wall(alloy,black,s*9.34f,2.86f,5.01f,.39f,5.49f,1.24f);
   Wall(alloy,black,s*3.11f,2.17f,5.23f,.59f,4.62f,1.01f);
   Wall(industrialSheet,iron,s*3.11f,1.74f,5.72f,.42f,5.6f,.11f);
   Wall(neon,strip,s*2.943f,2.23f,5.81f,.062f,4.37f,.084f);
   Trim(alloy,raw,s*2.78f,1.72f,5.37f,.068f,5.26f,.147f);
   for(int j=0;j<7;j++){
    float z=-4.47f+j*1.48f;
    Trim(alloy,0x2C3942,s*9.452f,2.664f,z,.22f,5.52f,.168f);
    if(j==6)continue;
    float pos=z+.71f;
    Wall(shopGlass,0x7391A2,s*9.49f,3.265f,pos,.046f,1.694f,1.36f);
    Trim(alloy,black,s*9.535f,3.26f,pos,.056f,.058f,1.375f);
    Trim(alloy,raw,s*9.565f,2.392f,pos,.21f,.09f,1.42f);
    Trim(alloy,raw,s*9.56f,4.128f,pos,.16f,.08f,1.42f);
    Trim(alloy,black,s*9.544f,3.26f,pos,.05f,1.71f,.055f);
   }
   // Perforated intake panels, truss uprights and folded canopy supports.
   for(int j=0;j<9;j++)Trim(alloy,iron,3.91f*s,1.29f+.098f*j,5.144f,.72f,.053f,.215f);
   for(int j=0;j<4;j++){
    float z=-4.44f+j*3;
    Trim(alloy,black,s*2.79f,2.21f,z,.17f,5.87f,.18f);
    fine.Beam(alloy,iron,P(s*2.78f,4.09f,z),P(s*1.74f,5.115f,z),.131f,.148f);
   }
   for(int a=0;a<2;a++){
    float end=s*(a==0?3.22f:9.08f);
    fine.Beam(alloy,iron,P(end,3.86f,5.533f),P(end,4.6f,6.886f),.114f,.133f);
    Trim(neon,0xFFE8BD,s*(a==0?4.51f:8.1f),4.496f,6.09f,1.31f,.064f,.178f);
   }
   // Hazard sleeves around the guide rails and security cameras.
   Trim(alloy,black,s*3.126f,.903f,5.826f,.35f,1.82f,.127f);
   for(int j=0;j<6;j++)fine.Beam(alloy,0xEBB837,P(s*2.985f,.06f+.268f*j,5.904f),P(s*3.265f,.217f+.268f*j,5.904f),.104f,.106f);
   Trim(alloy,raw,s*3.32f,4.24f,5.93f,.14f,.124f,.461f);
   fine.Box(alloy,0xB6BAC0,P(s*3.32f,4.132f,6.131f),new V(.19f,.21f,.38f),yaw*Q.Euler(-29,s*32,0));
   // Marker light, emergency panel, protective curb.
   Trim(alloy,black,s*3.145f,2.516f,5.94f,.214f,.82f,.138f);
   for(int j=0;j<3;j++)fine.Disc(j==2?neon:shopGlass,j==2?strip:j==1?0xC07027:0xA13426,
    P(s*3.145f,2.79f-j*.267f,6.025f),x,V.up,.08f,12);
   Trim(trackSlab,raw,s*2.737f,-.065f,.5f,.145f,.386f,9.88f);
  }
  Wall(alloy,seal,0,roof,0,19.55f,.277f,11.58f);
  Wall(alloy,raw,0,roof+.161f,0,19.72f,.073f,11.7f);
  Wall(alloy,iron,0,5.62f,5.717f,19.36f,1.837f,.2f);
  Wall(alloy,alpine?0x3D312C:coastal?0x1C3D4B:black,0,5.624f,5.859f,19.128f,1.643f,.123f);
  Wall(alloy,black,0,4.675f,5.838f,19.686f,.243f,2.39f);
  Wall(neon,strip,0,4.756f,7.055f,19.61f,.071f,.086f);
  Wall(alloy,raw,0,4.57f,7.053f,19.62f,.079f,.08f);
  for(int j=0;j<3;j++)
   shell.Beam(neon,strip,P(-8.793f+.465f*j,5.105f,5.995f),P(-8.326f+.465f*j,6.168f,5.995f),.23f,.188f);
  Lettering(shell,P(-3.066f,5.61f,6.022f),front,"VALDORIA",.791f,neon,0xDBFFF6,.125f);
  Wall(neon,strip,1.12f,5.614f,6.004f,.063f,.973f,.059f);
  string number=(i+1).ToString("00");
  Lettering(shell,P(5.26f,5.63f,6.006f),front,depots[i].ToUpperInvariant(),Min(.626f,6.4f/depots[i].Length),neon,0x9FFEE4,.098f);
  // Glass-fronted reception opposite the two fixed workshop shutters.
  Wall(alloy,seal,-6.337f,2.404f,5.168f,5.316f,4.29f,.506f);
  shell.Plane(portalGlass,0xAFBAC4,P(-6.333f,2.433f,5.434f),x*5.093f,V.up*3.919f,1,1,i%2==0?8:4);
  for(int j=0;j<5;j++)Trim(alloy,iron,-8.88f+j*1.274f,2.41f,5.482f,.067f,4.02f,.098f);
  for(int j=0;j<3;j++)Trim(alloy,iron,-6.333f,.5f+1.9f*j,5.478f,5.162f,.063f,.088f);
  Trim(neon,strip,-6.333f,1.256f,5.512f,5.126f,.033f,.039f);
  Trim(alloy,raw,-6.151f,1.304f,5.56f,.061f,1.12f,.069f);
  for(int j=0;j<12;j++)Trim(alloy,stone,-6.336f,3.048f+j*.104f,5.592f,5.174f,.063f,.376f);
  Wall(industrialSheet,alpine?0x614442:i%3==1?0x825248:i%3==2?0x396269:0x384952,6.32f,1.814f,5.284f,5.66f,5.216f,.525f);
  for(int j=0;j<13;j++)Trim(alloy,iron,6.282f,.03f+.336f*j,5.573f,5.65f,.045f,.069f);
  for(int j=0;j<4;j++){
   float a=4.32f+j*1.308f;
   Wall(alloy,seal,a,2.624f,5.562f,1.17f,.554f,.102f);
   Wall(shopGlass,0x8397A3,a,2.624f,5.627f,1.071f,.458f,.046f);
  }
  Lettering(fine,P(6.344f,1.45f,5.624f),front,"SERVICE",.449f,alloy,cream,.089f);
  // Door number and roof plant viewed from the approach.
  // The franchise keeps its sign and door colours. Roof, shopfront,
  // detailing and construction reflect the regional building stock.
  bool ridge=alpine||i==2||i==4||i==10;
  bool monitor=!ridge&&(i==5||i==8||i==9);
  bool sunDeck=!ridge&&!monitor&&(i==0||i==11||i==12);
  float tagX=ridge?0:-7.41f,tagY=7.76f,tagZ=ridge||monitor?6.553f:4.566f;
  float tagHeight=ridge||monitor?1.759f:2.334f;
  Wall(alloy,black,tagX,tagY,tagZ,3.67f,tagHeight,.565f);
  for(int s=-1;s<=1;s+=2){
   if((ridge||monitor)&&s==-1)continue;
   Lettering(shell,P(tagX,tagY,tagZ+s*.353f),front*s,"G"+number,.939f,neon,strip,.119f);
  }
  if(ridge||monitor)for(int s=-1;s<=1;s+=2)
   Wall(alloy,iron,tagX+s*1.23f,7.113f,6.075f,.111f,.91f,1.16f);
  if(ridge){
   float h=alpine?3.4f:2.13f;
   for(int s=-1;s<=1;s+=2){
    var eave=P(10.12f*s,6.82f,0);var crown=P(0,6.82f+h,0);
    V run=crown-eave;
    shell.Box(alpine?industrialSheet:tileRoof,alpine?0xD9DEE3:0x9A573B,(eave+crown)*.5f,
      new V(run.magnitude+.14f,.224f,12.312f),yaw*Q.Euler(0,0,-s*Atan(h/10.12f)*Rad2Deg));
    V outer=P(10.12f*s,6.76f,6.18f),finial=P(0,6.76f+h,6.18f);
    shell.Beam(alloy,stone,outer,finial,.163f,.192f);
    fine.Tube(alloy,iron,P(10.09f*s,6.669f,-6.05f),P(10.09f*s,6.669f,6.15f),.119f,.119f);
    float z=s*5.68f;
    shell.Quad(cladding,stone,P(-s*9.92f,6.73f,z),P(0,6.8f+h,z),P(s*9.92f,6.73f,z),V.zero,19.84f,h,0,true);
    for(int k=0;k<5;k++){
     float a=k*1.697f+.485f;
     float ht=h*(1-a/10.1f);
     Wall(alloy,seal,a*s,6.73f+ht*.5f,5.79f,.145f,ht,.197f);
     if(k>2)continue;
     fine.Beam(alloy,seal,P(a*s,6.78f,5.812f),P((a+1.685f)*s,6.74f+h*(1-(a+1.685f)/10),5.812f),.134f,.145f);
    }
   }
   Wall(alloy,black,0,6.852f+h,0,.394f,.252f,12.58f);
  }else if(monitor){
   for(int j=-1;j<=1;j++){
    float a=j*6.44f;
    Wall(clay,stone,a,7.2f,0,6.346f,.844f,11.14f);
    shell.Box(industrialSheet,iron,P(a,8.529f,0),new V(6.51f,.252f,11.76f),yaw*Q.Euler(0,0,16));
    Wall(alloy,black,a+2.951f,8.071f,0,.342f,2.672f,11.15f);
    for(int s=-1;s<=1;s+=2){
     float z=5.59f*s;
     shell.Quad(shopGlass,0x739CAB,P(a-s*3.08f,7.411f,z),P(a+3.08f,9.43f,z),P(a+s*3.08f,7.411f,z),V.zero,6.16f,2.01f,0,true);
     for(int k=1;k<=5;k++)Trim(alloy,black,a-3.02f+k,7.464f+k*.159f,z+s*.05f,.092f,.324f*k,.117f);
    }
   }
  }else if(sunDeck){
   for(int j=-3;j<=3;j++){
    float a=j*2.704f;
    shell.Box(shopGlass,0x253542,P(a,7.58f,1.73f),new V(2.6f,.191f,5.74f),yaw*Q.Euler(-13,0,0));
    for(int s=-1;s<=1;s+=2){
     Wall(alloy,iron,a+s*1.214f,7.49f,-.931f,.095f,1.531f,.114f);
     fine.Beam(alloy,raw,P(a+1.302f*s,8.26f,-1.071f),P(a+1.302f*s,6.981f,4.555f),.098f,.139f);
    }
    for(int k=0;k<5;k++)Trim(alloy,0x5D737C,a,8.015f-k*.244f,.067f+k*1.052f,2.51f,.041f,.039f);
   }
  }
  if(!ridge&&!monitor)for(int k=-1;k<=1;k+=2){
   float z=sunDeck?-3.476f:-1.75f;
   Wall(alloy,iron,k*3.196f,7.264f,z,3.24f,1.057f,2.337f);
   for(int l=0;l<2;l++){
    V centre=P(k*3.196f+l*1.408f-.704f,7.8f,z);
    fine.Disc(alloy,seal,centre,x,-front,.6f,18);
    for(int j=-4;j<5;j++){
     float len=Sqrt(.36f-j*j*.0144f);
     fine.Beam(alloy,raw,centre+V.up*.031f+x*.12f*j-front*len,centre+V.up*.031f+x*.12f*j+front*len,.027f,.032f);
    }
   }
  }
  // Alloy and tyre display fixed to the front glazing.
  for(int j=0;j<4;j++){
   V hub=P(-8.236f+1.269f*j,2.035f,5.683f);
   fine.Tube(alloy,0x14191B,hub-front*.116f,hub+front*.106f,.439f,.439f,24);
   fine.Tube(alloy,j==2?0xDDB27B:raw,hub+front*.101f,hub+front*.144f,.329f,.317f,20);
   hub+=front*.15f;
   fine.Disc(alloy,black,hub,x,V.up,.281f,20);
   int count=j==1?8:j==3?6:5;
   for(int k=0;k<count;k++){
    float ang=k*2*PI/count+i*.63f;
    fine.Beam(alloy,j==2?0xC99A5B:cream,hub,hub+.3f*(x*Cos(ang)+V.up*Sin(ang)),.055f,.052f);
   }
   fine.Disc(alloy,iron,hub+front*.045f,x,V.up,.075f,12);
  }
  // Actual workshop depth and ceiling lights remain visible as the
  // sectional door rises. Nothing in the centre intrudes on the lane.
  for(int j=0;j<4;j++){
   float z=-3.83f+2.124f*j;
   Wall(neon,0xEBFDFF,0,4.634f,z,3.917f,.083f,.159f);
   Wall(alloy,iron,0,4.766f,z,5.67f,.18f,.278f);
  }
  for(int s=-1;s<=1;s+=2){
   Wall(alloy,raw,s*2.667f,4.349f,1.38f,.114f,.133f,8.15f);
   Trim(neon,0x8CEED6,s*2.724f,1.752f,.13f,.071f,.071f,8.917f);
   for(int j=0;j<5;j++){
    float z=-3.68f+1.513f*j;
    Trim(alloy,i%2==0?0x9B3732:0x176F76,s*2.475f,.595f,z,.62f,1.223f,1.348f);
    Trim(alloy,raw,s*2.45f,1.235f,z,.717f,.085f,1.39f);
    for(int m=0;m<5;m++)Trim(alloy,black,s*2.155f,.22f+.21f*m,z,.044f,.04f,1.176f);
    Trim(alloy,iron,s*2.72f,2.621f,z,.16f,1.092f,1.301f);
    Trim(neon,cream,s*2.592f,2.33f,z,.129f,.045f,1.073f);
   }
  }
  RegisterLight(-1,P(0,4.36f,6.623f),P(0,.05f,9.632f),false,true);
  RegisterLight(-1,P(0,4.5f,-1.6f),P(0,.1f,-.284f),false,true);
#endif
 }
 void LiftDoor(int id,float lift){
#if !RR_BOT
  ownLift[id]=lift;
  AdjustDoor(id,Max(lift,otherLift[id]));
#endif
 }
#if !RR_BOT
 const int Leaves=12;
 const float BayPanel=.426f,BayBottom=-.736f,BayTurn=4.23f,BayRadius=.66f;
 readonly Transform[,] doorPanel=new Transform[GarageCount,Leaves];
 readonly float[] ownLift=new float[GarageCount],otherLift=new float[GarageCount],doorHeight=new float[GarageCount];
 readonly bool[] occupiedDoor=new bool[GarageCount];
 Mesh ShutterPanel(int type){
  var sheet=new Fabric();
  int color=type==2?0x414E56:0x58666C;
  if(type!=1)sheet.Slab(industrialSheet,color,0,0,0,5.47f,BayPanel,.101f);
  else{
   sheet.Slab(shopGlass,0x748696,0,0,0,5.466f,BayPanel,.076f);
   for(int j=-2;j<=2;j++)sheet.Slab(alloy,0x202631,j*1.343f,0,0,.119f,BayPanel,.12f);
  }
  sheet.Slab(alloy,0x22343E,0,-BayPanel*.5f,0,5.485f,.035f,.123f);
  sheet.Slab(alloy,0x8F9DA4,0,BayPanel*.47f,0,5.471f,.024f,.124f);
  for(int j=-2;j<=2;j++){
   if(type!=1)sheet.Slab(alloy,0x454E57,0,j*.0575f,-.055f,5.435f,.018f,.014f);
   if(j==0)continue;
   sheet.Slab(alloy,0x859093,1.271f*j,-.16f,.064f,.136f,.12f,.027f);
   if(type==2)sheet.Slab(alloy,0xE6AF31,j*1.283f,-.147f,-.073f,.31f,.069f,.045f);
  }
  return sheet.Finish("Insulated shutter "+type);
 }
 void MountShutters(){
  Mesh[] panel={ShutterPanel(0),ShutterPanel(1),ShutterPanel(2)};
  for(int i=0;i<GarageCount;i++){
   var casing=new GameObject("Depot / "+depots[i]).transform;
   casing.SetParent(world,false);
   casing.rotation=Q.LookRotation(Flat(garages[i]-exits[i]));
   casing.position=garages[i]-casing.forward*5.623f;
   for(int j=0;j<Leaves;j++){
    var g=new GameObject("Track "+j,typeof(MeshFilter),typeof(MeshRenderer));
    doorPanel[i,j]=g.transform;g.transform.SetParent(casing,false);
    g.GetComponent<MeshFilter>().sharedMesh=panel[j==6||j==7?1:j<3?2:0];
    g.GetComponent<MeshRenderer>().sharedMaterial=facadePaint;
   }
   doorHeight[i]=-1;LiftDoor(i,0);
  }
 }
 // Endpoints of each blade follow the same fixed track in the jamb,
 // quarter-circle and overhead rail. No board pokes through the sign.
 static V TrackPoint(float s){
  float d=s-BayTurn;
  if(d<0)return V.up*s;
  float t=Min(d/BayRadius,PI*.5f);
  return new V(0,BayTurn+BayRadius*Sin(t),BayRadius*(1-Cos(t))+Max(0,d-PI*.5f*BayRadius));
 }
 void AdjustDoor(int id,float lift){
  if(doorHeight[id]==lift||!doorPanel[id,0])return;
  doorHeight[id]=lift;
  float travel=lift*5.1f;
  V a=TrackPoint(BayBottom+travel);
  for(int j=0;j<Leaves;j++){
   V b=TrackPoint(BayBottom+travel+(j+1)*BayPanel);
   var panel=doorPanel[id,j];panel.localPosition=(a+b)*.5f;
   panel.localRotation=Q.Euler(Atan2(b.z-a.z,b.y-a.y)*Rad2Deg,0,0);
   panel.localScale=new V(1,(b-a).magnitude/BayPanel,1);a=b;
  }
 }
 void OtherShutters(float dt){
  System.Array.Clear(occupiedDoor,0,GarageCount);
  if(online&&driving)foreach(var c in netCars){
   if(c.id==userId||c.parked||c.kind!=0||c.door<1||c.door>GarageCount)continue;
   int id=c.door-1;
   if(Flat(XZ(c.x,c.z)-garages[id]).sqrMagnitude<17*17)occupiedDoor[id]=true;
  }
  for(int i=0;i<GarageCount;i++){
   float h=otherLift[i];
   if(h==0&&!occupiedDoor[i])continue;
   otherLift[i]=MoveTowards(h,occupiedDoor[i]?1:0,dt*1.33f);
   AdjustDoor(i,Max(ownLift[i],SmoothStep(0,1,otherLift[i])));
  }
 }
#endif
}
