using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals{
 readonly struct Belvedere{
  public readonly V p,inland,along;
  public readonly string name;
  public readonly Route road;
  public readonly int node;
  public Belvedere(Route street,int index,int side,string title){
   road=street;node=index;
   inland=street.Side(index)*side;
   along=V.Cross(inland,V.up);
   name=title;
   p=Flat(street.path[index])+inland*street.width;
  }
  public V Plan(float x,float z)=>p+along*x+inland*z;
  public bool Covers(V at){
   var v=at-p;
   float cross=V.Dot(v,inland);
   if(cross<-.21f||cross>18.288f)return false;
   float width=Half(cross);
   return Abs(V.Dot(v,along))<width;
  }
  public static float Half(float u)=>19.742f-3.39f*SmoothStep(0,1,u*.214f)-1.793f*SmoothStep(0,1,(u-15)*.331f);
 }
 readonly List<Belvedere> balconies=new List<Belvedere>();
 bool AtRestArea(V p){
  if(!pads.ContainsKey(Cell(Tile(p.x),Tile(p.z))))return false;
  foreach(var item in balconies)if(Abs(p.x-item.p.x)<31&&Abs(p.z-item.p.z)<31&&item.Covers(p))return true;
  return false;
 }
 void Panoramas(){
  // Candidate overlooks are chosen from terrain viewsheds. Survey a short
  // distance along the same ridge for a safe drive-in slope and an open exit.
  void Site(int route,int node,int side,string name){
   Route r=routes[route];
   for(int step=0;step<45;step++){
    int j=node+((step+1)/2)*2*(step%2==0?-1:1);
    if(j<7||j>=r.path.Length-7)continue;
    var item=new Belvedere(r,j,side,name);
    float low=999,high=-99;
    bool clear=RRGrade.Near(item.p.x,item.p.z)<0;
    for(int n=-6;n<=6&&clear;n++){
     for(int k=0;k<7&&clear;k++){
      V at=item.Plan(n*3.12f,k*3);
      if(Clearance(at,r.id)<4||InBore(at,32)||Reserved(at)||OccupiedPlot(at,2.541f)||WaterMargin(at,.594f)||Ploughed(at,1.62f)||Decked(at,1.97f))clear=false;
      if(k>=2&&Clearance(at)<3||k==0&&Abs(Clearance(at))>1.33f)clear=false;
      float y=SurfaceHeight(at);
      high=Max(y,high);low=Min(y,low);
      if(high-low>4.1f)clear=false;
     }
    }
    if(!clear)continue;
    balconies.Add(item);
    BuildOverlook(item,route+node);
    break;
   }
  }
  Site(40,1117,-1,"LE VELE");
  Site(40,3705,1,"CIMA EST");
  Site(41,4317,-1,"COBALTO");
  Site(45,1601,-1,"COSTA ALTA");
  Site(46,1705,1,"VELINO");
  Site(48,2709,-1,"CASTAGNO");
  Site(48,233,1,"NEVE");
  Site(126,401,1,"BOSCO");
  Site(134,657,-1,"FONTANA");
  Site(135,977,1,"LAGO BLU");
  Site(139,73,1,"ALPEGGIO");
  Site(140,1205,1,"STELLA");
  Site(141,921,-1,"ARGENTO");
  Site(144,313,1,"VALLE");
  Site(153,97,-1,"MULINO");
  Site(153,549,1,"ACQUA");
  Site(157,357,-1,"PIETRA");
  Site(161,53,-1,"LOMBARDA");
  Site(174,629,1,"ROCCA");
  Site(178,1701,-1,"CALDERA");
  Site(178,1337,1,"RAME");
  Site(185,1097,1,"LUNETTA");
  Site(196,209,1,"OLMO");
  Site(260,517,-1,"GOLFO");
  Site(265,977,1,"TIGLIO");
  Debug.Log("PANORAMAS "+balconies.Count);
 }
 void BuildOverlook(Belvedere b,int seed){
  V side=b.along,face=b.inland;
  V At(float x,float z,float rise=.065f)=>AtPaving(b.Plan(x,z),rise);
  Q q=Q.LookRotation(face);
  float yaw=q.eulerAngles.y;
  PavedPlot(b.Plan(0,9),40,19,yaw);
#if !RR_BOT
  var m=Blocks(b.p);var d=Trimwork(b.p);
  V Point(float u,float z)=>At(u*Belvedere.Half(z),z,.041f+Clamp01((z-13)*5)*.06f);
  for(int n=0;n<36;n++){
   float a=n*.508f,t=(n+1)*.508f;
   for(int i=0;i<46;i++){
    float s=i/23f-1,r=(i+1)/23f-1;
    int material=n<26?parkFloor:b.p.x>7200?quay:streetTile;
    int color=n<26?0xA09C93:0xD3BA9D;
    m.Quad(material,color,Point(s,a),Point(r,a),Point(s,t),Point(r,t),1,.508f);
   }
  }
  for(int i=-4;i<=4;i++){
   var a=At(i*3.45f,7,.064f);
   for(int k=1;k<=6;k++){
    V t=At(i*3.45f,7+k*.963f,.064f);
    d.Beam(0,0xE9DAB6,a,t,.092f,.016f);
    a=t;
   }
  }
#endif
  // Rear parapet and end markers are permanent, lighter furniture is movable.
  int wall=seed%2==0?0x897564:0x706F64;
  for(int i=-7;i<7;i++){
   V a=At(i*2,17.742f,.077f),c=At((i+1)*2,17.742f,.077f);
   RegisterSolid((a+c)*.5f,"rail",1.01f,.216f,yaw,0);
#if !RR_BOT
   m.Beam(quay,wall,a+V.up*.293f,c+V.up*.293f,.446f,.812f);
   m.Beam(0,0xC0AF94,a+V.up*.713f,c+V.up*.713f,.49f,.093f);
   m.Beam(alloy,0x605750,a+V.up*1.107f,c+V.up*1.107f,.076f,.082f);
   m.Beam(alloy,0x575553,a+V.up*.681f,a+V.up*1.136f,.084f,.08f);
#endif
  }
  for(int s=-1;s<=1;s+=2){
   PlaceProp("bench",At(s*5.753f,14.778f,.103f),face,1.067f,.445f);
   PlaceProp("bin",At(s*7.741f,14.765f,.103f),face,.312f);
   PlaceProp("marker",At(s*16.181f,4.534f,-.052f),side*s,.139f);
   PlaceProp("citylamp",At(s*12.958f,15.224f,.093f),-face,.19f);
   if((seed+s*4)%5<2)continue;
   int index=(seed+s*4)%20;
   V pos=At(s*12.07f,10.25f);
   RegisterSolid(pos,"parked",1.012f,2.319f,yaw,0);
#if !RR_BOT
   ParkVehicle(pos,index,yaw+(s<0?180:0),seed%fleetColors.Length);
#endif
  }
  V scope=At(0,16,.101f);
  Block(scope,"telescope",.32f);
  V notice=At(10.56f,14.768f,.096f);
  RegisterSolid(notice,"board",1.46f,.231f,yaw,0);
#if !RR_BOT
  d.Tube(0,0x444C4E,scope,scope+V.up*.11f,.312f,.261f,16);
  d.Tube(alloy,0x7F8C8B,scope+V.up*.051f,scope+V.up*1.382f,.128f,.106f,14);
  V view=scope+V.up*1.44f;
  V aim=(face-V.up*.132f).normalized;
  d.Box(alloy,0x717A75,view,new V(.5f,.25f,.413f),q);
  for(int s=-1;s<=1;s+=2){
   V lens=view+V.up*.147f+side*.112f*s;
   d.Tube(alloy,0xD1D4CB,lens-aim*.275f,lens+aim*.39f,.06f,.113f,13);
   d.Tube(alloy,0x323F3B,lens+aim*.334f,lens+aim*.401f,.112f,.117f,14);
   d.Tube(shopGlass,0x238189,lens+aim*.398f,lens+aim*.407f,.087f,.091f,12);
   d.Tube(0,0x192124,lens-aim*.318f,lens-aim*.255f,.038f,.051f,10);
   V foot=notice+side*1.19f*s;
   m.Beam(0,0x906842,foot,foot+V.up*2.59f,.139f,.142f);
  }
  m.Box(0,0x4D594B,notice+V.up*1.67f,new V(2.85f,1.597f,.114f),q);
  m.Box(0,0xAB8D68,notice+V.up*2.51f,new V(3,.134f,.426f),q);
  var panel=notice-face*.075f;
  Lettering(d,panel+V.up*2.121f,-face,b.name,.237f,0,0xF7E9CC,.154f);
  Lettering(d,panel+V.up*1.69f,-face,"BELVEDERE",.143f,0,0xEDDDC1);
  Lettering(d,panel+V.up*1.267f,-face,RoundToInt(scope.y)+" M",.244f,0,0xE9C174);
#endif
 }
}
