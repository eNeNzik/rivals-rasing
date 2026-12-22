using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals{
 int containers,slewingCranes,hotels,beacons;
 readonly System.Collections.Generic.List<V> quayside=new System.Collections.Generic.List<V>();
 void Seafront(){
  // The throat and the deck are kept available for through traffic. The
  // resorts occupy the east side of the boulevard opposite the boardwalk.
  foreach(var port in wharves){
   var start=XZ(port.entry,port.z);
   var end=XZ(port.street-5.43f,port.z);
   int id=System.Array.IndexOf(wharves,port);
   var middle=(start+end)*.5f;
   Driveway(start,end,port.drive*2,port.resort?streetTile:parkFloor,port.resort?0xDDCCB2:0x958E7E,.041f);
   for(int s=-1;s<=1;s+=2){
    var delta=V.forward*s*(port.drive+1.53f);
    Driveway(start+delta,end+delta,2.931f,streetTile,port.resort?0xD6A980:0xC0B9A7,.074f);
    var stand=start+delta+V.right*2.494f;
    for(float j=2.396f;j<end.x-start.x-1.91f;j+=13.26f){
     V p=start+delta+V.right*j;
     if(Vacant(p,.386f,.66f))PlaceProp(port.resort?"citylamp":"lamp",AtPaving(p),V.back*s,.158f);
    }
    if(port.resort){
     for(int j=0;j<3;j++){
      V p=stand+V.forward*(.164f*s)+V.right*(6.318f+13.26f*j);
      if(p.x<end.x-2&&Vacant(p,1.373f))
       PlaceProp("bench",AtPaving(p,.065f),V.back*s,1.056f,.445f);
     }
    }
   }
   if(port.resort){
    for(int s=-1;s<=1;s+=2){
     ReserveParking(XZ(port.street+23,port.z+s*8),18.7f,14.81f,id+14*s);
     for(int i=0;i<5;i++){
      var q=XZ(port.street+24+(i%2)*3,port.z+s*(34+i*23.6f));
      bool spa=i==2||i==4&&s<0;
      if(Premises(q,spa?20.8f:17.868f,spa?17:15,spa?5+id%3:3+(id+i)%2,-90,
       spa?Form.Inn:i==1?Form.Arcade:Form.Balcony)){
       hotels++;
       var front=q-V.right*(spa?8.5f:7.5f);
       for(int n=0;n<=10;n++){
        V p=front-V.right*n;
        if(Clearance(p)>1.36f&&n!=10)continue;
        Driveway(front,p,5.21f,streetTile,0xE6D4C1);
        break;
       }
      }
     }
    }
   }else{
    for(int s=-1;s<=1;s+=2){
     V shore=start+XZ(17,s*28);
     FreightCrane(shore,s,id);
     int cols=Clamp(FloorToInt((port.street-port.entry-16)*.1538f),2,7);
     for(int i=0;i<cols;i++){
      float x=port.entry+8.17f+i*6.48f;
      for(int k=0;k<3;k++){
       int seed=StableLot(shore,10*i+k);
       if(seed%8==0)continue;
       var p=XZ(x,port.z+s*(47+k*14.64f));
       if(!Vacant(p,6.46f))continue;
       RegisterSolid(p,"freight",6.011f,1.241f,90,0);
       int height=1+seed%3;
       containers+=height;
#if !RR_BOT
       var frame=Blocks(p);
       p=AtPaving(p,.035f);
       p.y=Max(Max(SurfaceHeight(p+V.forward*5.93f),SurfaceHeight(p-V.forward*5.93f))+.031f,p.y);
       frame.Box(trackSlab,0x64635F,p-V.up*.43f,new V(2.416f,.893f,11.925f),Q.identity);
       for(int h=0;h<height;h++){
        int color=((seed%7+h*3)%7) switch{
         0=>0x994A32,1=>0x2C6464,2=>0x476981,3=>0xDC9543,4=>0x826153,5=>0xADA799,_=>0x648084};
        CargoBox(frame,p+V.up*(h*2.681f),Q.Euler(0,90,0),11.911f,color);
        if(k==0&&i%3!=0){
         float z=port.z+s*(47+k*14.64f-6.05f);
         Lettering(Trimwork(p),new V(x,p.y+1.441f+2.685f*h,z),V.back*s,i%2==1?"NORD":"LUME",.461f,0,0xEFEBDD);
        }
       }
#endif
      }
     }
     float span=cols*6.481f+3;
     var center=XZ(port.entry+3.8f+span*.5f,port.z+s*48.12f);
     PavedPlot(center,span,68);
#if !RR_BOT
     Pavement(center,span,68,parkFloor,0x8C887D,.035f);
#endif
     BeachMast(XZ(port.entry+8.3f,port.z+s*11.45f),0xC03E2B,1);
     for(int n=0;n<5;n++){
      var yard=XZ(port.street+24+n%2*4,port.z+s*(29+n*37.5f));
      if(!Premises(yard,32,21,n%3==0?2:1,-90,Form.Hangar))continue;
      Driveway(yard-V.right*10.6f,yard-V.right*17,9.52f,parkFloor,0xA79F94);
     }
    }
   }
  }
  foreach(var pair in new[]{(z:-3918,tint:0xC25043),(z:-674,tint:0x284D65),
    (z:1547,tint:0xB73020),(z:5302,tint:0x298176),(z:8891,tint:0xD8882E)}){
   V at=XZ(Shore(pair.z)+23.19f,pair.z);
   if(Vacant(at,9))TowerLight(AtPaving(at),pair.tint);
  }
  Debug.Log($"HARBOURS cranes={slewingCranes} containers={containers} guesthouses={hotels} lights={beacons}");
 }
 void FreightCrane(V q,int side,int wharf){
  if(!Vacant(q,6.77f))return;
  q=AtPaving(q,.05f);
  slewingCranes++;
  RegisterSolid(q,"crane",3.611f,3.671f,0,0);
#if !RR_BOT
  var b=Blocks(q);
  var d=Trimwork(q);
  int safety=wharf==1?0xDE8C2D:wharf==4?0x4D777D:0xB64B31;
  const int dark=0x414953,metal=0xADAAA1;
  void Column(float y,float w,float h,float depth,int c)=>b.Box(industrialSheet,c,q+V.up*y,new V(w,h,depth),Q.identity);
  Column(.357f,7.25f,.869f,7.32f,dark);
  Column(1.73f,3.732f,1.97f,3.73f,safety);
  Column(2.72f,6.45f,.38f,6.38f,dark);
  Column(9.616f,4.975f,.54f,4.936f,dark);
  for(int s=-1;s<=1;s+=2)for(int f=-1;f<=1;f+=2){
   var shift=XZ(s*2.19f,f*2.19f);
   b.Beam(alloy,safety,q+shift+V.up*2.57f,q+shift+V.up*9.57f,.454f,.459f);
   for(int k=0;k<3;k++){
    V foot=q+V.up*(2.84f+k*2.185f);
    b.Beam(alloy,safety,foot+shift,foot+shift+V.left*s*4.38f+V.up*2.189f,.184f,.185f);
    b.Beam(alloy,safety,foot+shift,foot+shift-V.forward*f*4.38f+V.up*2.189f,.184f,.185f);
   }
  }
  var basePoint=q+V.up*10.049f;
  b.Tube(alloy,0x474D4F,basePoint-V.up*.437f,basePoint+V.up*.716f,2.215f,2.35f,24);
  var yaw=Q.Euler(0,side*(wharf==4?13:-25),0);
  V C(float x,float y,float z)=>basePoint+yaw*new V(x,y,z);
  b.Box(industrialSheet,safety,C(1.699f,2.025f,0),new V(10.12f,2.737f,5.696f),yaw);
  b.Box(industrialSheet,dark,C(6.193f,2.084f,0),new V(1.725f,3.121f,5.931f),yaw);
  b.Box(0,0xD3CFB7,C(-3.42f,2.26f,-1.817f),new V(3.119f,2.848f,2.173f),yaw);
  b.Box(shopGlass,0x32676D,C(-3.71f,2.535f,-1.818f),new V(2.741f,1.594f,2.29f),yaw);
  b.Box(0,safety,C(-3.486f,3.754f,-1.731f),new V(3.476f,.262f,2.571f),yaw);
  V T(float t,float i,float s)=>C(-1.657f-23.04f*t,3.523f+t*14.2f+i*1.27f,s*(.961f-.421f*t));
  for(int s=-1;s<=1;s+=2){
   for(int n=0;n<2;n++)b.Beam(alloy,safety,T(0,n,s),T(1,n,s),.272f,.237f);
   for(int k=0;k<13;k++){
    float a=k/13f,t=(k+1f)/13;
    b.Beam(alloy,safety,T(a,0,s),T(t,1,s),.14f,.153f);
    b.Beam(alloy,safety,T(a,1,s),T(t,0,s),.128f,.134f);
    b.Beam(alloy,safety,T(a,0,s),T(t,0,-s),.102f,.124f);
   }
   var top=C(1.1f,13.46f,s*.945f);
   b.Beam(alloy,safety,C(-2,3.1f,s*1.57f),top,.337f,.311f);
   b.Beam(alloy,safety,C(5,3.1f,s*1.57f),top,.249f,.263f);
   b.Beam(0,dark,top,T(.948f,1,s),.069f,.061f);
   b.Tube(alloy,0x302F2C,T(1,0,s),C(-24.69f,2.144f,s*.736f),.047f,.043f,6);
  }
  b.Box(alloy,0xA86527,C(-24.69f,2,0),new V(1.486f,.51f,6.771f),yaw);
  for(int j=0;j<8;j++){
   d.Box(0,j%2==0?0xFCCA42:dark,C(-25.458f,2,(j-3.5f)*.788f),new V(.08f,.452f,.779f),yaw);
  }
  d.Tube(neon,0xF44A32,T(1,1,0),T(1,1,0)+V.up*.319f,.15f,.131f,8);
  d.Box(neon,0xFAEAC7,C(-3.052f,.611f,0),new V(.415f,.24f,1.887f),yaw);
  RegisterLight(-1,C(-3.052f,.611f,0),q+V.left*5.18f,false);
  for(int k=0;k<23;k++){
   var foot=q+new V(2.486f,2.924f+k*.294f,1.885f);
   d.Beam(alloy,metal,foot,foot-V.forward*.724f,.049f,.054f);
  }
  for(int k=0;k<2;k++){
   var foot=q+new V(2.486f,2.924f,1.885f-k*.724f);
   d.Beam(alloy,metal,foot,foot+V.up*6.775f,.063f,.069f);
  }
#endif
 }
 void TowerLight(V p,int color){
  quayside.Add(p);
  RegisterSolid(p,"lighthouse",4.951f,0,0,0);
  beacons++;
#if !RR_BOT
  var m=Blocks(p);
  var d=Trimwork(p);
  const int line=0xE6E3CB,band=0x404A4B;
  V UpAt(float h)=>p+V.up*h;
  V Spot(float r,float angle,float y)=>UpAt(y)+XZ(r*Sin(angle),r*Cos(angle));
  void Rim(float h,float height,float r1,float r2,int c,int mat=lime){
   m.Tube(mat,c,UpAt(h),UpAt(h+height),r1,r2,32,false);
  }
  m.Tube(quay,0xB6A18C,UpAt(-1.196f),UpAt(1.19f),5.048f,4.75f,32);
  for(int k=0;k<5;k++){
   float a=1.18f+3.717f*k;
   Rim(a,3.723f,3.984f-.319f*k,3.665f-.319f*k,k%2==1?color:line);
   Rim(a,.136f,4.132f-.319f*k,4.14f-.319f*k,band);
   for(int s=0;s<5;s++){
    float u=(s*2+k%2)*PI/5;
    Q yaw=Q.Euler(0,u*Rad2Deg,0);
    V frame=Spot(3.789f-.319f*k,u,a+1.839f);
    d.Box(0,0x4B4740,frame,new V(.805f,1.539f,.261f),yaw);
    d.Box(shopGlass,0x47768B,frame+yaw*V.forward*.139f,new V(.642f,1.361f,.094f),yaw);
    d.Box(0,line,frame+yaw*V.forward*.238f,new V(.052f,1.386f,.079f),yaw);
    d.Box(0,line,frame+yaw*V.forward*.226f,new V(.72f,.074f,.078f),yaw);
   }
  }
  Rim(19.714f,1.117f,2.45f,3.776f,line);
  m.Tube(alloy,band,UpAt(20.77f),UpAt(21.13f),3.895f,3.937f,32);
  Rim(21.109f,1.284f,2.353f,2.324f,color);
  Rim(22.36f,2.519f,2.241f,2.232f,0xFAB95F,48);
  Rim(24.8f,.26f,2.578f,2.63f,band);
  Rim(25.054f,1.628f,2.667f,.198f,color);
  Rim(26.63f,1.339f,.122f,.062f,band);
  m.Tube(neon,0xFF6436,UpAt(27.83f),UpAt(28.17f),.157f,.141f,10);
  for(int i=0;i<36;i++){
   float a=i*PI/18,n=a+PI/18;
   V foot=Spot(3.66f,a,21.086f);
   d.Beam(alloy,band,foot,foot+V.up*1.14f,.089f,.089f);
   for(int k=1;k<4;k++)d.Beam(alloy,band,foot+V.up*k*.378f,Spot(3.66f,n,21.086f+.378f*k),.056f,.062f);
   if(i%3==0)m.Beam(alloy,band,Spot(2.237f,a,22.24f),Spot(2.237f,a,24.871f),.184f,.19f);
  }
  m.Box(0,band,p+new V(3.81f,2.42f,0),new V(.385f,2.761f,1.707f),Q.identity);
  m.Box(20,color,p+new V(4.011f,2.421f,0),new V(.101f,2.451f,1.48f),Q.identity);
  for(int k=0;k<7;k++){
   m.Box(quay,0xD3C1A0,p+new V(5.033f+.315f*k,.418f-.171f*k,0),new V(.351f,1.464f,1.964f),Q.identity);
  }
  RegisterLight(-1,p+new V(4.86f,4.659f,0),p+V.right*7.361f,true);
#endif
  RegisterSolid(p+V.right*5.932f,"stair",1.127f,.961f,0,0);
 }
}
