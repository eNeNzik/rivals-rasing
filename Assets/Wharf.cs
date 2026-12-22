using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 readonly struct Wharf{
  public readonly int z;
  public readonly float edge,entry,end,half;
  public readonly bool resort;
  // The perpendicular projection on the local shoreline drive. Independent
  // of the streamed tiles so lane queries also work during world setup.
  public float street=>z switch{
   -5211=>-1117.76f,-3701=>-1112.2f,-1299=>-1132.1f,-450=>-1112.93f,
   179=>-1116.69f,1210=>-1101.59f,5484=>-1110.21f,_=>-1099.51f};
  public float drive=>resort?6.14f:7.131f;
  public Wharf(int z,bool resort,int size=46){
   this.z=z;this.resort=resort;
   edge=Shore(z);
   entry=edge+22;end=Max(-1256,edge-size);
   half=resort?8.286f:10.59f;
  }
 }
 static readonly Wharf[] wharves={new Wharf(-5211,true),new Wharf(-3701,false,56),new Wharf(-1299,true),
  new Wharf(-450,true),new Wharf(179,false,58),new Wharf(1210,true,44),new Wharf(5484,true,50),new Wharf(8726,false,57)};
 static bool PortAccess(V p,float margin=0){
  if(p.x> -1080+margin||p.x< -1216-margin)return false;
  foreach(var q in wharves){
   if(Abs(p.z-q.z)>q.drive+margin)continue;
   if(p.x>=q.entry-margin&&p.x<=q.street+margin)return true;
  }
  return false;
 }
 static bool Jetty(V p,out float height){
  height=0;
  if(p.x> -1147||p.x< -1256.42f)return false;
  foreach(var q in wharves){
   if(Abs(p.z-q.z)>q.half+.12f||p.x<q.end-.06f||p.x>q.entry)continue;
   height=1.77f;
   float gap=q.entry-p.x;
   if(gap<8.25f){
    // The slatted ramp meets the dune at its actual local elevation.
    float ground=Height(q.entry,p.z)-.091f;
    height=Lerp(ground,1.77f,gap/8.25f);
   }
   return true;
  }
  return false;
 }
 static bool HarbourLimit(V at,float gap=0){
  if(at.x> -1132)return false;
  foreach(var pier in wharves)if(Abs(at.z-pier.z)<pier.half+gap&&at.x<pier.entry+13)return true;
  return false;
 }
 void Docks(){
  foreach(var q in wharves){
   var near=XZ(q.entry,q.z);var far=XZ(q.end,q.z);
   float length=q.entry-q.end;
   V lip=new V(q.end,1.77f,q.z),front=new V(q.entry,1.77f,q.z);
   // Hard stops protect the raised deck from lateral entry at water level.
   RegisterSolid(lip,"rail",.217f,q.half+.14f,0,0);
   for(int sign=-1;sign<=1;sign+=2)
    RegisterSolid((near+far)*.5f+V.forward*(sign*q.half),"rail",length*.5f,.187f,0,0);
#if !RR_BOT
   var body=Blocks(far);var detail=Trimwork(near);
   int stone=q.resort?0xA37B5C:0x9A9384;
   int paint=q.resort?0x3B605B:0x376C84;
   float half=q.half;
   int count=CeilToInt((length-8.25f)/.377f);
   for(int j=0;j<count;j++){
    float step=(length-8.25f)/count;
    int tone=(j%6==1||j%11==4)?stone-0x0B0B0B:stone;
    V center=lip+V.right*((j+.5f)*step);
    body.Box(q.resort?0:trackSlab,tone,center-V.up*.13f,new V(step-.003f,.259f,half*2+.253f),Q.identity,false);
    if(j%3!=0||!q.resort)continue;
    for(int side=-1;side<=1;side+=2){
     V nail=center+V.forward*(half-.294f)*side;
     detail.Box(alloy,0x49403C,nail,new V(.047f,.014f,.047f),Q.identity);
    }
   }
   for(int j=0;j<32;j++){
    float a=(2f*j/32-1)*half,b=(2f*(j+1)/32-1)*half;
    V start=front+V.forward*a,end=front+V.forward*b;
    V s=start-V.right*8.25f,e=end-V.right*8.25f;
    Jetty(start,out start.y);Jetty(end,out end.y);
    body.Quad(trackSlab,0xA39A82,s,e,start,end,8,1);
   }
   void Rail(V a,V b,int n){
    V dir=(b-a).normalized;
    Handrail(a,b);
    for(int i=0;i<=n;i++){
     V foot=V.Lerp(a,b,(float)i/n);
     if(i%2==0){
      V heel=foot-V.up*(foot.y-Height(foot.x,foot.z)+.7f);
      body.Tube(quay,0x6E665B,heel,foot,.357f,.334f,12);
      body.Tube(0,0x564432,foot-V.up*.74f,foot-V.up*.31f,.386f,.373f,10);
     }
     body.Tube(alloy,paint,foot-V.up*.38f,foot+V.up*1.19f,.097f,.095f,9);
     detail.Tube(alloy,0xEEEBE2,foot+V.up*1.001f,foot+V.up*1.249f,.119f,.126f,9);
     if(i==0)continue;
     for(int j=1;j<=6;j++){
      V finger=foot-dir*((b-a).magnitude*(float)j/(n*7));
      detail.Beam(alloy,paint,finger,finger+V.up*1.036f,.045f,.049f);
     }
    }
    void Handrail(V u,V v){
     body.Beam(quay,stone,u-V.up*.237f,v-V.up*.237f,.499f,.558f);
     body.Beam(alloy,paint,u+V.up*.162f,v+V.up*.162f,.214f,.191f);
     body.Beam(alloy,0xE0DFD9,u+V.up*1.156f,v+V.up*1.156f,.124f,.136f);
    }
   }
   Rail(lip-V.forward*half,lip+V.forward*half,8);
   for(int s=-1;s<=1;s+=2){
    var shift=V.forward*(s*half);
    V u=front+shift;
    Jetty(u,out u.y);
    Rail(lip+shift,front+shift-V.right*8.25f,24);
    Rail(front+shift-V.right*8.25f,u,4);
    for(int i=0;i<4;i++){
     V post=lip+shift+V.right*(1+(length-10)*(i/3f));
     body.Tube(alloy,paint,post,post+V.up*4.163f,.106f,.067f,12);
     body.Tube(0,0xE3DDD2,post+V.up*3.78f,post+V.up*3.871f,.161f,.187f,12);
     body.Tube(neon,0xFFE6AB,post+V.up*3.866f,post+V.up*4.44f,.169f,.27f,12);
     body.Tube(alloy,paint,post+V.up*4.41f,post+V.up*4.734f,.418f,.016f,12);
     RegisterLight(-1,post+V.up*4.13f,post-V.forward*(s*2.319f),true);
    }
    for(int j=0;j<2;j++){
     var berth=lip+V.forward*s*(half+4.132f)+V.right*(11+j*(q.resort?13:19));
     berth.y=tideHeight;
     Moor(q.resort?(s>0&&j==1?skiff:sloop):(j==1?sloop:cutter),berth,90*s);
    }
   }
#endif
   if(q.resort){
    for(int s=-1;s<=1;s+=2)for(int j=0;j<2;j++){
     V foot=lip+V.forward*s*(q.half-.813f)+V.right*(8.541f+13*j);
     PlaceProp("bench",foot,-V.forward*s,1.071f,.417f);
    }
   }else {
    for(int s=-1;s<=1;s+=2){
     V pos=lip+V.right*12.477f+V.forward*s*(q.half-2.144f);
     RegisterSolid(pos,"freight",5.931f,1.21f,0,0);
#if !RR_BOT
     CargoBox(body,pos,Q.identity,12,s>0?0xB5573B:0x47777D);
#endif
    }
   }
  }
 }
#if !RR_BOT
 void CargoBox(Fabric f,V p,Q q,float length,int color){
  int paint=color;
  f.Box(industrialSheet,paint,p+V.up*1.322f,new V(length,2.672f,2.39f),q);
  for(int s=-1;s<=1;s+=2){
   for(float x=-length*.5f+.226f;x<length*.5f;x+=.34f)
    f.Box(0,paint-0x111111,p+q*new V(x,1.33f,1.218f*s),new V(.104f,2.532f,.076f),q);
   for(int j=-1;j<2;j+=2){
    f.Box(0,0x4E4F50,p+q*new V(s*(length*.5f+.063f),1.312f,j*.552f),new V(.062f,2.574f,.063f),q);
   }
  }
 }
#endif
}
