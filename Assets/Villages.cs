using UnityEngine;
using static UnityEngine.Mathf;
using Q=UnityEngine.Quaternion;
using V=UnityEngine.Vector3;
using System.Collections.Generic;
public partial class Rivals{
 readonly List<V> villageFocus=new List<V>();
 readonly List<V> villageBoard=new List<V>();
 int chapels,homes,guideposts,trailLights;
 readonly List<(V p,V f)> noticeZone=new List<(V,V)>();
 bool CoversNotice(V at){
  foreach(var sign in noticeZone){
   V delta=Flat(at-sign.p);
   if(delta.sqrMagnitude>18*18)continue;
   float z=V.Dot(delta,sign.f);
   if(z>-.51f&&Abs(delta.x*sign.f.z-delta.z*sign.f.x-z*.278f)<3.06f)return true;
  }
  return false;
 }
 bool RoadName(V spot,V front,int id){
  V side=V.Cross(V.up,front);
  if(!Vacant(spot,.81f)||!Vacant(spot-side*1.65f,.694f)||!Vacant(spot+side*1.65f,.694f))return false;
  V base0=AtPaving(spot);
  for(int s=-1;s<=1;s+=2){
   V post=AtPaving(spot+side*s*1.433f);
   RegisterSolid(post,"notice",.075f,0,0,0);
#if !RR_BOT
   Blocks(spot).Beam(alloy,0x647177,post-V.up*.192f,base0+side*s*1.433f+V.up*2.477f,.119f,.118f);
#endif
  }
#if !RR_BOT
  Q q=Q.LookRotation(front);
  V text=base0+V.up*2.355f;
  var mesh=Blocks(text);
  mesh.Box(alloy,0x757E7F,text,new V(4.149f,1.096f,.139f),q);
  for(int i=0;i<2;i++)mesh.Beam(alloy,0x576062,text+side*1.86f-front*.09f+V.up*(i-.5f)*.475f,
    text-side*1.86f-front*.09f+V.up*(i-.5f)*.475f,.092f,.087f);
  StreetSign(text+front*.078f,q,id,4.065f,1.044f,false);
#endif
  noticeZone.Add((spot,front));guideposts++;
  return true;
 }
 // Open belfry. The four piers carry a slate spire above a clock face.
 // The stone shaft follows the local hill, never a copied global Y.
 bool Campanile(V spot,V front,int salt){
  Q q=Q.LookRotation(front);
  if(!SurveyPlot(spot,q,5.84f,6.11f,3.77f,out float floor))return false;
  spot.y=floor;
  RegisterSolid(spot,"belfry",3.073f,3.073f,q.eulerAngles.y,0);
  chapels++;
#if !RR_BOT
  int stone=salt%2==0?0xD1CBBA:0xDBB599,cap=0xEADFC8,iron=0x444D4E;
  int roof=salt%4==1?0xA44A2C:salt%4==2?0x658D85:0x4B555F;
  var body=Blocks(spot);var trim=Trimwork(spot);
  float rise=12.58f+(salt%4)*1.235f;
  void Part(int mat,int c,float x,float y,float z,float w,float h,float d){
   body.Box(mat,c,spot+q*new V(x,y,z),new V(w,h,d),q);
  }
  Part(quay,cap,0,-1.61f,0,6.154f,4.44f,6.154f);
  Part(salt%3==1?clay:lime,stone,0,rise*.5f,0,5.712f,rise,5.712f);
  for(int j=0;j<3;j++)Part(quay,cap,0,(rise-4.625f)*.5f*j+1.17f,0,5.935f,.349f,5.935f);
  Part(alloy,iron,0,rise+.16f,0,6.37f,.157f,6.37f);
  Part(lime,cap,0,rise+.49f,0,6.288f,.458f,6.288f);
  Part(quay,cap,0,rise+4.76f,0,6.443f,.68f,6.443f);
  V center=spot+V.up*(rise+5.101f);
  for(int j=0;j<4;j++){
   Q a=q*Q.Euler(0,j*90,0);
   V axis=a*V.forward,u=a*V.right;
   V feet=spot+axis*2.872f;
   body.Box(lime,cap,feet+u*2.644f+V.up*rise*.5f,new V(.466f,rise,.391f),a);
   V clock=feet+V.up*(rise-1.754f);
   body.Disc(alloy,iron,clock,-u,V.up,1.443f,32);
   body.Disc(lime,0xFFF4CF,clock+axis*.028f,-u,V.up,1.248f,32);
   for(int k=0;k<12;k++){
    V h=V.up*Cos(k*PI/6)+u*Sin(k*PI/6);
    trim.Beam(0,0x43362C,clock+h*(k%3==0?.858f:1.02f)+axis*.069f,clock+h*1.166f+axis*.069f,.09f,.071f);
   }
   body.Beam(0,iron,clock+axis*.056f,clock+axis*.056f+.53f*V.up+u*.382f,.082f,.078f);
   body.Beam(0,iron,clock+axis*.063f,clock+axis*.063f-.564f*V.up-u*.861f,.096f,.084f);
   for(int k=0;k<2;k++){
    V c=feet+V.up*(rise-5.317f-k*3.519f);
    body.Plane(0,0x2A302D,c,-u*.452f,V.up*1.787f);
    trim.Beam(quay,cap,c-u*.339f-V.up*.949f,c+u*.339f-V.up*.949f,.157f,.194f);
   }
   Part(quay,cap,j<2?2.389f:-2.389f,rise+2.56f,j%2==1?2.389f:-2.389f,.918f,4.084f,.918f);
   V e=center+axis*3.447f;
   V tip=center+V.up*(salt%3==2?9.42f:5.19f);
   body.Quad(tileRoof,roof,e+u*3.447f,tip,e-u*3.447f,tip,6.9f,7,0,true);
   body.Beam(alloy,iron,e-u*3.447f,tip,.123f,.112f);
   for(int s=-1;s<=1;s+=2){
    V from=feet+u*(s*2.377f);
    body.Beam(quay,cap,from+V.up*(rise+3.116f),feet+u*(s*1.136f)+V.up*(rise+4.567f),.711f,.793f);
   }
  }
  Part(alloy,0x815637,0,rise+2.043f,0,1.516f,1.682f,1.516f);
  Part(alloy,0xAF804D,0,rise+1.387f,0,1.941f,.368f,1.941f);
  Part(alloy,iron,0,rise+3.179f,0,.345f,2.806f,.345f);
  Part(0,0x724936,0,1.713f,2.925f,1.652f,3.141f,.138f);
  V sill=spot+front*3.32f;
  RegisterLight(-1,sill+V.up*5.3f,sill+front*.922f,true,true);
#endif
  return true;
 }
 void Villages(){
  homes=estates.Count;
  int[] counters=new int[villages.Count];
  for(int i=0;i<villages.Count;i++){
   var v=villages[i];Route main=routes[v.street];
   float total=Extent(main);int before=estates.Count;
   bool alpine=i<=3||i==15;
   bool port=i==6||i==13;
   bool dry=i==9||i==10;
   var across=routes[v.street+1];
   V arrival=StreetAt(across,Extent(across)*.32f,1,out V dir,out _);
   V lateral=V.Cross(V.up,dir);
   V focus=AtPaving(v.at);
   // The main street faces a short central approach and a public square.
   // The approach, rail and foundations all use measured road tangents.
   if(!dry||i==10)for(int j=0;j<8;j++){
    float pct=.5f+(j%2==0?-1:1)*(.059f+j/2*.058f);
    V site=StreetAt(main,pct*total,1,out V along,out _);
    V side=V.Cross(V.up,along);
    if(V.Dot(side,v.right)<0)side=-side;
    V p=site+side*13.21f;
    if(!Campanile(p,-side,i))continue;
    focus=AtPaving(p,6.15f);break;
   }
   villageFocus.Add(focus);
   V address=arrival;
   for(int s=-1;s<=1;s+=2){
    for(int j=0;j<8;j++){
     V p=StreetAt(main,s<0?17.75f+j*3.03f:total-17.75f-j*3.03f,-s,out V f,out _);
     p+=V.Cross(V.up,f)*(main.width+3.724f);
     if(!RoadName(p,-f,48+i))continue;
     if(s<0)address=AtPaving(p,2.38f);break;
    }
   }
   villageBoard.Add(address);
   for(int j=0;j<8;j++){
    float s=Extent(across)*(.361f+.071f*j);
    V place=StreetAt(across,s,1,out V a,out _),front=V.Cross(a,V.up);
    if(j%2==1)front=-front;
    if(BusStop(place-front*8.449f,front,i%4))break;
   }
   // The host exports the exact same houses, shops, tree trunks and
   // courtyards as the client. No frame or quality-dependent randomness.
   for(int lane=0;lane<2;lane++){
    Route r=lane==0?main:across;
    float length=Extent(r);
    for(int side=-1;side<=1;side+=2){
     float begin=lane==0?32.17f:24.61f;
     float end=length-(lane==0?28:20);
     float gap=alpine?27.47f:port?21.396f:dry?28.41f:24.73f;
     int n=Max(1,FloorToInt((end-begin)/gap));
     for(int j=0;j<n;j++){
      float s=begin+(j+.257f+(side==1?.4f:0))*(end-begin)/n;
      V site=StreetAt(r,s,1,out V along,out _);
      V inward=V.Cross(along,V.up)*side;
      int id=StableLot(site,i*13+side);
      bool market=lane==1&&s>length*.5f||Abs(s-length*.46f)<length*.11f&&side==1;
      if(!market&&id%9==0)continue;
      Form form=market?(id%3==0?Form.Inn:Form.Arcade):
       alpine?(id%4==0?Form.Cottage:Form.Chalet):
       port?(id%3==0?Form.Balcony:Form.Cottage):
       dry?(id%4==1?Form.Hangar:Form.Balcony):
       (id%4==3?Form.LoftGarden:id%2==0?Form.Cottage:Form.Chalet);
      float w=(market?15.45f:form==Form.Hangar?22.64f:12.82f)+id%4;
      float d=market?13.178f:form==Form.Hangar?17.71f:10.63f;
      int floors=market?2+id%3:form==Form.Hangar?2:1+id%2;
      float setback=market?11.93f:13.8f+id%6;
      int trade=market?(form==Form.Inn?16+id%2:port?27:i==9?3:id%4==0?1:id%5==0?11:10):-1;
      float turn=Q.LookRotation(inward).eulerAngles.y;
      V origin=site-inward*(setback+d*.5f);
      bool ok=Premises(origin,w,d,floors,turn,form,trade);
      if(!ok&&form!=Form.Hangar)ok=Premises(site-inward*19.4f,10.9f,9.17f,2,turn,alpine?Form.Chalet:Form.Cottage);
      if(ok&&id%2==1){
       V tree=site-inward*9.17f+along*(w*.521f);
       if(!CoversNotice(tree)&&Vacant(tree,2.06f))Canopy(AtPaving(tree,-.112f),6.8f+id%5,id%359,alpine?0:dry?3:1);
      }
     }
    }
    for(float s=24.19f;s<length-16;s+=44.65f){
     V p=StreetAt(r,s,1,out V f,out _);V toward=V.Cross(f,V.up)*(s%88>44?-1:1);
     V pole=p-toward*(r.width+2.13f);
     if(CoversNotice(pole)||!Vacant(pole,.854f))continue;
     Lamp(pole,toward,true);trailLights++;
    }
   }
   Substation(main,16,total-12,i%2==0?1:-1,4.38f);
   V p0=arrival-lateral*6.872f;
   if(Vacant(p0,1.16f))Limit(p0,-dir,0);
   counters[i]=estates.Count-before;
  }
  homes=estates.Count-homes;
  Debug.Log($"VILLAGES homes={homes} campaniles={chapels} lights={trailLights} boards={guideposts} per="+string.Join("/",counters));
 }
}
