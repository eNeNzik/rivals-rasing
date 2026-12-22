using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Rivals {
 void ParkAircraft(V p,float heading,float ratio,int id){
  Q az=Q.Euler(0,heading,0);
  RegisterSolid(p+az*V.forward*(.84f*ratio),"fuselage",1.084f*ratio,5.938f*ratio,heading,0);
  for(int n=-1;n<=1;n+=2){
   RegisterSolid(p+az*new V(1.653f*n,0,-.61f)*ratio,"undercarriage",.228f*ratio,.438f*ratio,heading,0);
   RegisterSolid(p+az*new V(3.582f*n,0,3.725f)*ratio,"propeller",1.27f*ratio,.113f*ratio,heading,0);
  }
#if !RR_BOT
  registeredPlanes.Add(new Flight{at=p,q=az,size=ratio,livery=id%2});
#endif
 }
#if !RR_BOT
 struct Flight{
  public V at;
  public Q q;
  public float size;
  public int livery;
 }
 readonly List<Flight> registeredPlanes=new List<Flight>();
 PlantDraw[] twins;
 PlantDraw airscrew;
 PlantDraw Cast(Fabric book,string name,bool shadow=true){
  return new PlantDraw{mesh=book.Finish(name),material=facadePaint,
   shadow=shadow?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off};
 }
 // Paired wing panels. Separate upper and lower skins, trailing edge,
 // dihedral and swept tip. Inner and outer chords need not be parallel.
 static void Foil(Fabric f,int tint,V root,V tip,float width,float endWidth,float thickness,float endThickness){
  for(int k=0;k<8;k++){
   V Edge(bool outer,int j){
    V pivot=outer?tip:root;
    float w=outer?endWidth:width,d=outer?endThickness:thickness;
    float x=j switch{0=>.5f,1=>.436f,2=>.209f,3=>-.223f,4=>-.5f,5=>-.29f,6=>.231f,_=>.434f};
    float y=j switch{0=>0,1=>.286f,2=>.5f,3=>.271f,4=>-.027f,5=>-.18f,6=>-.288f,_=>-.196f};
    return pivot+new V(0,y*d,x*w);
   }
   bool swap=tip.x<root.x;
   V a=Edge(swap,k),b=Edge(!swap,k),c=Edge(swap,(k+1)%8),d=Edge(!swap,(k+1)%8);
   f.Quad(alloy,k==0?0x9C9F9D:tint,a,b,c,d,1,1);
   f.Quad(alloy,tint,tip,swap?c:d,swap?a:b,V.zero,1,1,0,true);
  }
 }
 static void AircraftShell(Fabric f,int fin,bool far){
  int white=0xE7E9E8,blue=0x175279,midnight=0x293238;
  float[] z={-7.88f,-6.91f,-4.28f,-2.11f,2.92f,4.713f,5.4f,6.61f,7.165f,7.75f,7.929f};
  float[] key={.075f,.371f,.86f,1.042f,1.036f,1.018f,.953f,.744f,.536f,.268f,.066f};
  float[] y={2.97f,2.873f,2.445f,2.26f,2.26f,2.255f,2.199f,1.939f,1.918f,1.908f,1.914f};
  int steps=far?12:32;
  V Ring(int k,int j){
   float a=j*2*PI/steps;
   return new V(key[k]*Cos(a),y[k]+Sin(a)*key[k]*1.06f,z[k]);
  }
  for(int k=0;k<z.Length-1;k++)for(int j=0;j<steps;j++){
   float v=Sin((j+.5f)*2*PI/steps);
   int pigment=v<-.47f?blue:v<-.243f?fin:white;
   bool glass=k==6&&v>.05f&&v<.91f;
   f.Quad(glass?43:alloy,glass?0x183243:pigment,Ring(k,j),Ring(k,j+1),Ring(k+1,j),Ring(k+1,j+1),1,1);
  }
  f.Tube(alloy,blue,Ring(10,0)-V.right*.066f,Ring(10,0)-V.right*.066f+V.forward*.036f,.071f,.043f);
  // A tall swept fin and rudder.
  for(int s=-1;s<=1;s+=2){
   V bottom=new V(s*.117f,2.97f,-6.391f),tip=new V(s*.079f,6.237f,-7.702f);
   V a=bottom-V.forward*1.435f,b=bottom+V.forward*1.742f,c=tip-V.forward*.611f,d=tip+V.forward*.719f;
   f.Quad(alloy,fin,s>0?b:a,s>0?a:b,s>0?d:c,s>0?c:d,1,1);
   f.Beam(alloy,fin,a,c,.204f,.299f);
   f.Beam(alloy,fin,b,d,.279f,.297f);
   f.Beam(0,white,c,d,.217f,.269f);
   V line=V.Lerp(bottom,tip,.68f)+V.right*(s*.037f);
   f.Beam(alloy,white,line+V.back*.858f,line+V.forward*.875f+V.up*.32f,.06f,.22f);
   Foil(f,white,new V(s*.081f,3.187f,-6.55f),new V(3.32f*s,3.49f,-7.362f),2.13f,1.134f,.33f,.135f);
   Foil(f,white,new V(s*.023f,3.108f,.21f),new V(5.1f*s,3.417f,.04f),3.115f,2.622f,.573f,.353f);
   Foil(f,white,new V(s*5.1f,3.417f,.04f),new V(9.802f*s,3.819f,-.628f),2.622f,1.197f,.353f,.154f);
   Foil(f,fin,new V(9.802f*s,3.819f,-.628f),new V(10.025f*s,4.604f,-.93f),1.197f,.462f,.151f,.084f);
   f.Box(neon,s>0?0x37A368:0xF83329,new V(s*9.79f,3.848f,-.126f),new V(.142f,.14f,.254f),Q.identity);
   V pod=new V(s*3.582f,2.925f,0);
   f.Tube(alloy,white,pod+V.back*2.13f,pod+V.forward*.243f,.239f,.705f,far?8:20);
   f.Tube(alloy,fin,pod+V.forward*.22f,pod+V.forward*2.95f,.697f,.567f,far?8:20);
   f.Tube(alloy,midnight,pod+V.forward*2.96f,pod+V.forward*3.19f,.55f,.439f,far?8:20);
   f.Tube(alloy,0xCED4D4,pod+V.forward*3.17f,pod+V.forward*3.734f,.378f,.197f);
   f.Tube(alloy,white,pod+V.forward*3.68f,pod+V.forward*4.088f,.267f,.071f);
   V axle=new V(s*1.651f,.411f,-.61f);
   f.Tube(alloy,0x53575B,axle,axle+new V(-.981f*s,1.571f,.183f),.099f,.132f,8);
   f.Tube(0,0x22262A,axle-V.right*.164f,axle+V.right*.164f,.411f,.411f,14);
   if(far)continue;
   f.Tube(alloy,0xAFB3B0,axle-V.right*.176f,axle+V.right*.176f,.214f,.214f,14);
   for(int j=0;j<9;j++){
    float zc=4.47f-.896f*j;
    V Port(float lat,float lon,float offset){
     float z0=zc+lat*s,y0=2.476f+lon;
     int k=1;
     while(z[k]<z0&&k<9)k++;
     float t=InverseLerp(z[k-1],z[k],z0);
     float center=Lerp(y[k-1],y[k],t),r=Lerp(key[k-1],key[k],t);
     float w=(y0-center)/1.06f;
     return new V(s*(Sqrt(Max(.01f,r*r-w*w))+offset),y0,z0);
    }
    for(int n=0;n<16;n++){
     float arcA=PI*n*.125f,arcB=PI*(n+1)*.125f;
     V At(float angle,float size)=>Port(Cos(angle)*size,Sin(angle)*size*1.31f,.019f);
     V u=At(arcA,.226f),v=At(arcB,.226f);
     f.Quad(alloy,0xB4C4CC,At(arcA,.257f),u,At(arcB,.257f),v,1,1);
     f.Quad(43,0x11202D,Port(0,0,.046f),v,u,V.zero,1,1,0,true);
    }
   }
   V post=new V(.951f*s,1.41f,4.886f);
   f.Beam(alloy,0xACAFB1,post,post+V.up*1.451f,.074f,.059f);
   f.Beam(0,0xCAD2CC,new V(.952f*s,2.397f,5.409f),new V(.676f*s,2.265f,6.66f),.086f,.086f);
   f.Beam(0,0x61676E,new V(0,3.147f,5.451f),new V(0,2.567f,6.614f),.077f,.125f);
   f.Beam(alloy,0x899494,pod+V.back*.62f+V.up*.417f,new V(s*5.032f,3.31f,-.95f),.118f,.152f);
  }
  V front=new V(0,.316f,5.562f);
  f.Tube(alloy,0x6C7276,front,front+V.up*1.212f,.071f,.084f);
  f.Tube(0,midnight,front-V.right*.127f,front+V.right*.127f,.316f,.316f,12);
  f.Tube(alloy,0xAEAEB4,front-V.right*.139f,front+V.right*.139f,.168f,.168f,12);
 }
 void PrepareAircraft(){
  twins=new PlantDraw[4];
  for(int i=0;i<4;i++){
   var f=new Fabric();AircraftShell(f,i%2==0?0x167D8A:0xD15F39,i>=2);
   twins[i]=Cast(f,"Aquila twin turboprop");
  }
  var blade=new Fabric();
  for(int i=0;i<4;i++){
   Q q=Q.Euler(0,0,i*90);
   blade.Box(0,0x262732,q*V.up*.82f,new V(.172f,1.47f,.052f),q*Q.Euler(0,16,0));
   blade.Box(0,0xFFC63A,q*V.up*1.583f,new V(.165f,.118f,.057f),q*Q.Euler(0,16,0));
  }
  airscrew=Cast(blade,"Aquila four blades",false);
 }
 static V FlightAt(float phase,int track){
  float a=phase*2*PI,forward=Sin(a),across=1-Cos(a);
  if(track==1)return new V(-1445+across*388,119+across*188,3251*forward);
  if(track==2)return new V(7105+Cos(a)*2615,568+37*Sin(3*a),2823+forward*5820);
  float ease=across*across;
  return new V(4775+2043*forward,173+419*across/(.84f+across),970-804*ease);
 }
 static Flight PlanePose(double t,int track){
  double period=track==0?176.0:track==1?297.0:452.0;
  float a=(float)(t%period/period);
  V p=FlightAt(a,track);
  V v1=FlightAt(a+.001f,track)-p,v0=p-FlightAt(a-.001f,track);
  V dir=(v1+v0).normalized;
  V acceleration=(v1-v0)*(float)(1e6/(period*period));
  float force=V.Dot(acceleration,V.Cross(V.up,dir).normalized);
  Q heading=Q.LookRotation(dir)*Q.Euler(-2.392f,0,-Clamp(Atan(force*.10194f)*Rad2Deg,-45,45));
  return new Flight{at=p,q=heading,size=track==2?1.429f:1,livery=track%2};
 }
 void DrawAirTraffic(Camera lens){
  if(twins==null)return;
  V eye=lens.transform.position;
  void Draw(Flight craft,bool moving,int id){
   V p=craft.at;
   float dist=(eye-p).sqrMagnitude;
   if(dist>sight[range]*sight[range])return;
   float qualityRadius=180+quality*151;
   bool close=dist<qualityRadius*qualityRadius;
   Q q=craft.q;
   twins[(close?0:2)+craft.livery].Add(lens,Matrix4x4.TRS(p,q,V.one*craft.size));
   if(dist<588*588){
    float rot=moving?(float)(SceneryTime%12)*1575:0;
    for(int s=-1;s<=1;s+=2){
     V pod=p+q*new V(s*3.582f,2.925f,3.725f)*craft.size;
     var motion=q*Q.Euler(0,0,s*rot+id*13.641f+s*18.331f);
     airscrew.Add(lens,Matrix4x4.TRS(pod,motion,V.one*craft.size));
    }
   }
  }
  for(int i=0;i<registeredPlanes.Count;i++)Draw(registeredPlanes[i],false,i);
  for(int i=0;i<3;i++)Draw(PlanePose(SceneryTime,i),true,i);
  foreach(var a in twins)a.Render(lens);
  airscrew.Render(lens);
 }
#endif
}
