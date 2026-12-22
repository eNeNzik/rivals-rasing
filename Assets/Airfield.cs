using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Rivals {
 // Private manoeuvring area. The through traffic graph stops at Albatros.
 static bool OnApron(V p){
  float x=Abs(p.x-4775),z=p.z-970;
  if(x>476||z< -17||z>424)return false;
  if(Abs(z)<=16.25f||x<=427.2f&&Abs(z-70)<=7.2f)return true;
  if(Min(x,Abs(x-420))<=7.2f&&z<=76)return true;
  return Abs(p.x-4758)<=360&&Abs(p.z-1094)<=55||Abs(p.x-4490)<=6.35f&&Abs(p.z-1269)<=125||
   Abs(p.x-4730)<=324&&Abs(p.z-1156)<=26;
 }
 static bool InWorks(V p)=>Abs(p.x-4775)<519&&Abs(p.z-1044)<183||Abs(p.x-4490)<17&&Abs(p.z-1281)<127||
   Abs(p.x-7550)<335&&Abs(p.z+3060)<321;
 static bool IndustrialGround(V p)=>InWorks(p)&&(OnApron(p)||Abs(p.x-4775)<488&&Abs(p.z-976)<27||
   Abs(p.x-4490)<9&&Abs(p.z-1260)<157||Abs(p.x-4810)<467&&Abs(p.z-1113)<85||p.x>6600);
 static V AirPt(float x,float z,float y=0)=>new V(x,158.882f+y,z);
 void Aerodrome(){
  int first=barriers.Count;
  V hub=AirPt(4628,1144);
  FlightHall(hub);
  GroundCrew();
  FlightTower(AirPt(4748,1147));
  for(int i=0;i<4;i++)AircraftHangar(AirPt(4862+i*62,1149),i);
  for(int k=-1;k<=1;k+=2){
   var site=AirPt(4436,1137+k*21);
   RegisterSolid(site,"depot",13.81f,9.3f,0,0);
#if !RR_BOT
   var sheds=Blocks(site);
   sheds.Box(quay,0xC8B9A7,site+V.up*2.51f,new V(27.71f,6.147f,18.5f),Q.identity);
   sheds.Box(industrialSheet,0x566175,site+V.up*5.61f,new V(28.243f,.816f,19.041f),Q.identity);
   for(int i=-1;i<=1;i++){
    V shutter=site+new V(13.889f,2.41f,5.39f*i);
    sheds.Box(industrialSheet,0x889FA7,shutter,new V(.19f,4.545f,4.923f),Q.identity);
    sheds.Box(shopGlass,0x415660,shutter+V.up*.757f+V.right*.12f,new V(.1f,.689f,3.951f),Q.identity);
   }
#endif
  }
  for(int i=0;i<4;i++){
   V p=AirPt(4865+i*49,1087+(i%2)*8);
   ParkAircraft(p,158+i*7,.89f+i*.045f,i);
  }
  for(int i=0;i<9;i++){
   if(i==4||i==5)continue;
   V p=AirPt(4522+i*18.177f,1176.4f);
   RegisterSolid(p,"parked",.959f,2.317f,0,0);
#if !RR_BOT
   ParkVehicle(p,i+2,0,i%6);
#endif
  }
  for(int i=0;i<6;i++){
   V p=AirPt(4522+i*103,1113);
   RegisterSolid(p,"utility",.27f,0,0,0);
#if !RR_BOT
   var g=Blocks(p);
   g.Tube(alloy,0x788087,p,p+V.up*17,.216f,.122f,10);
   g.Box(0,0x3F4347,p+V.up*16.45f,new V(3.2f,1.84f,.155f),Q.identity);
   for(int x=-1;x<2;x++)for(int y=0;y<2;y++){
    V spot=p+new V(x,16.08f+y*.818f,-.21f);
    g.Box(neon,0xEEE7D2,spot,new V(.81f,.68f,.197f),Q.Euler(26,0,0));
   }
   RegisterLight(-1,p+V.up*16.4f,p-V.forward*6,false);
#endif
  }
#if !RR_BOT
  foreach(int sign in new[]{1,-1}){
   for(int n=-19;n<=19;n++){
    V light=AirPt(4775+n*24,970+17.413f*sign);
    var fixture=Blocks(light);
    fixture.Box(alloy,0x555040,light+V.up*.038f,new V(.48f,.11f,.41f),Q.identity);
    fixture.Box(neon,Abs(n)>15?0xFAC352:0xF7F4E6,light+V.up*.143f,new V(.274f,.112f,.262f),Q.identity);
   }
   for(int n=-4;n<=4;n++){
    V light=AirPt(4775+472*sign,970+n*3.34f);
    Blocks(light).Box(neon,0x32DAA3,light+V.up*.062f,new V(.287f,.126f,.236f),Q.identity);
   }
  }
  for(int n=0;n<2;n++){
   V p=AirPt(4355+n*840+(n*2-1)*9.8f,1027);
   Lettering(Blocks(p),p+V.up*.827f,V.back,n==1?"B":"A",.91f,0,0x292522);
   Blocks(p).Box(0,0xFFC847,p+V.up*.81f+V.forward*.152f,new V(1.799f,1.413f,.13f),Q.identity);
  }
  PrepareAircraft();
#endif
  for(int j=0;j<2;j++){
   V p=AirPt(4355+j*840,1027.15f);
   // Move the low taxiway boards to the outside of each link.
   RegisterSolid(p+V.right*(j*2-1)*9.8f,"guide",.895f,.123f,0,0);
  }
  Debug.Log($"AERODROME structures={barriers.Count-first} length=950");
 }
 void FlightHall(V p){
  RegisterSolid(p,"terminal",68.38f,13.23f,0,0);
  for(int j=-4;j<=4;j++)RegisterSolid(p+new V(j*16,0,19.5f),"terminal",.33f,0,0,0);
#if !RR_BOT
  var f=Blocks(p);var close=Trimwork(p);
  void B(int k,int c,float x,float y,float z,float w,float h,float d)=>f.Box(k,c,p+new V(x,y,z),new V(w,h,d),Q.identity);
  B(trackSlab,0xC6C0B3,0,.143f,0,136.58f,1.23f,26.372f);
  B(shopGlass,0x496578,0,4.744f,0,136.19f,8.112f,26.138f);
  B(0,0xE6ECF0,0,9.4f,0,136.62f,1.145f,26.40f);
  for(int k=-21;k<=21;k++){
   B(alloy,0xABBDC2,k*3.16f,4.36f,0,.168f,9.163f,26.491f);
   float w=3.19f;
   for(int s=-1;s<=1;s+=2){
    if(k<21){
     V glassWall=p+new V(k*3.16f+1.58f,6.839f,s*13.221f);
     f.Plane(12,0xB4D5D5,glassWall,V.left*(s*3.134f),V.up*3.951f,1,1,0);
     if((k+22)%5!=0)f.Plane(13,0x5D8287,glassWall-V.up*4.06f,V.left*(s*3.134f),V.up*3.911f,1,1,0);
    }
    V post=p+new V(k*3.16f,4.82f,s*13.423f);
    close.Beam(0,0x718189,post-V.up*3.942f,post+V.up*3.976f,.165f,.162f);
    close.Box(neon,0xEDDFBD,post+V.up*1.115f,new V(w-.429f,.064f,.112f),Q.identity);
   }
  }
  B(alloy,0xD4D6D5,0,4.719f,0,136.67f,.317f,26.722f);
  B(alloy,0x474F56,0,2.497f,0,136.65f,.131f,26.711f);
  B(industrialSheet,0xB3BEC1,0,10.37f,0,141.48f,.827f,30.812f);
  for(int j=-4;j<=4;j++){
   float x=j*16;
   V foot=p+new V(x,0,19.5f);
   f.Tube(trackSlab,0xC4BEC0,foot-V.up*.184f,foot+V.up*3.812f,.281f,.198f,12);
   f.Beam(alloy,0xD1DDDE,foot+V.up*2.63f,foot+new V(0,5.51f,2.63f),.213f,.188f);
   f.Beam(alloy,0xD1DDDE,foot+V.up*2.63f,foot+new V(0,5.51f,-2.87f),.213f,.188f);
   RegisterLight(-1,foot+V.up*4.867f,foot,true,true);
   B(alloy,0xE3E4DD,x,1.962f,13.366f,5.124f,3.914f,.364f);
   for(int s=-1;s<=1;s+=2)B(shopGlass,0x223240,x+s*1.184f,1.921f,13.542f,2.21f,3.737f,.367f);
  }
  B(alloy,0xB7C6CC,0,5.471f,18.177f,139,.477f,10.474f);
  B(0,0x175779,0,5.51f,23.423f,138.85f,.51f,.212f);
  B(neon,0xEBF1ED,0,5.39f,23.553f,138.549f,.047f,.093f);
  for(int s=-1;s<=1;s+=2){
   V q=p+new V(0,8.23f,13.918f*s);
   B(0,0x154669,0,8.23f,13.81f*s,79.2f,3.75f,.32f);
   Lettering(f,q+V.forward*s*.283f,V.forward*s,"VALDORIA  SAN CARLO",2.54f);
  }
  for(int j=0;j<9;j++){
   var q=p+new V((j-4)*15,10.91f,0);
   for(int k=-6;k<6;k++){
    V Arch(int x)=>q+new V(x*1.25f,2.34f*Cos(x*.2617994f),0);
    V a=Arch(k),b=Arch(k+1);
    for(int s=-1;s<=1;s+=2){
     V over=V.forward*(15.528f*s);
     V l=(s<0?a:b)+over,r=(s<0?b:a)+over;
     f.Quad(shopGlass,0x345264,new V(l.x,p.y+10.661f,l.z),l,new V(r.x,p.y+10.661f,r.z),r,1,1);
     f.Beam(0,0x586879,l,new V(l.x,p.y+10.625f,l.z),.094f,.105f);
    }
    var tilt=Q.Euler(0,0,Atan2(b.y-a.y,1.25f)*Rad2Deg);
    f.Box(k%5==1?shopGlass:industrialSheet,k%5==1?0x375066:0xDBE0DF,(a+b)/2+V.up*.194f,new V((b-a).magnitude+.078f,.187f,31.69f),tilt);
   }
  }
#endif
 }
 void FlightTower(V p){
  RegisterSolid(p,"tower",4.264f,0,0,0);
#if !RR_BOT
  var f=Blocks(p);var close=Trimwork(p);
  void Deck(int k,int c,float y,float r,float a,float b,int n=20)=>f.Tube(k,c,p+V.up*y,p+V.up*a,r,b,n);
  Deck(quay,0x9B9186,-2,4.26f,3.813f,4.214f);
  Deck(lime,0xE2E2D9,3.77f,3.677f,25.47f,2.68f);
  Deck(alloy,0x324E5E,23.569f,3.129f,25.42f,5.662f);
  Deck(alloy,0xC7CCCA,25.36f,6.33f,25.857f,6.33f);
  Deck(shopGlass,0x285071,25.84f,4.698f,29.46f,6.334f,16);
  Deck(alloy,0xB9C5CD,29.41f,6.764f,30.18f,6.793f,16);
  Deck(0,0x2D3C45,30.197f,6.837f,30.511f,6.837f,16);
  Deck(industrialSheet,0x7B8283,30.44f,6.43f,31.62f,3.132f,16);
  Deck(lime,0xDFD9CE,31.52f,2.437f,33.19f,2.32f);
  Deck(alloy,0x697379,33.17f,.215f,39.493f,.069f,9);
  Deck(neon,0xFE3824,39.482f,.153f,39.746f,.148f,9);
  for(int k=0;k<32;k++){
   V Pole(int phase)=>Q.Euler(0,phase*11.25f,0)*V.forward;
   V d=Pole(k);
   if(k%2==0)f.Beam(alloy,0x6B8491,p+V.up*25.743f+d*4.719f,p+V.up*29.575f+d*6.377f,.17f,.176f);
   var step=p+d*6.137f+V.up*25.783f;
   close.Beam(alloy,0x535459,step,step+V.up*1.197f,.067f,.069f);
   close.Beam(alloy,0x535459,step+V.up*1.197f,p+Pole(k+1)*6.137f+V.up*26.98f,.064f,.082f);
   if(k%4==0)for(int j=0;j<8;j++){
    V cen=p+V.up*(j*2.29f+5.32f)+d*(3.663f-.108f*j);
    f.Box(shopGlass,0x3B5865,cen,new V(1.128f,1.618f,.245f),Q.LookRotation(d));
   }
  }
  RegisterLight(-1,p+V.up*25.7f,p-V.forward*3,true);
#endif
 }
 void AircraftHangar(V p,int id){
  RegisterSolid(p,"warehouse",24.812f,16.41f,0,0);
#if !RR_BOT
  var f=Blocks(p);
  var g=Trimwork(p);
  f.Box(industrialSheet,0xAFB9B7,p+V.up*4.42f,new V(49.67f,10.55f,32.621f),Q.identity);
  f.Box(alloy,0x165274,p+V.up*8.94f,new V(50.26f,1.813f,32.915f),Q.identity);
  f.Box(industrialSheet,0xA3A8AA,p+V.up*10.173f,new V(49.448f,.73f,32.661f),Q.identity);
  for(int n=-5;n<6;n++){
   V shutter=p+new V(n*3.643f,3.96f,-16.349f);
   f.Box(industrialSheet,n%2==0?0x727A7A:0x879297,shutter,new V(3.594f,7.942f,.203f),Q.identity);
   g.Box(shopGlass,0x273D45,shutter+new V(0,2.474f,-.126f),new V(3.19f,.927f,.182f),Q.identity);
  }
  for(int n=0;n<2;n++){
   float z=n==0?-1:1;
   f.Box(lime,0xC4C4BE,p+V.up*5.346f+V.forward*(16.4f*z)+V.right*23.152f,new V(2.512f,8.947f,.517f),Q.identity);
   Lettering(f,p+V.up*8.968f+V.forward*(16.718f*z),V.forward*z,"H 0"+(id+1),1.26f);
  }
  for(int n=-8;n<8;n++){
   V Roof(int k)=>p+new V(k*3.145f,9.932f+4.265f*Cos(k*PI/16),0);
   V a=Roof(n),b=Roof(n+1);float angle=Atan2(b.y-a.y,b.x-a.x);
   f.Box(alloy,0xCCD2CB,(a+b)/2,new V((b-a).magnitude+.174f,.497f,33.68f),Q.Euler(0,0,angle*Rad2Deg));
   for(int j=0;j<2;j++){
    var o=V.forward*(16.22f*(j==0?1:-1));
    V u=(j==0?b:a)+o,v=(j==0?a:b)+o;
    f.Quad(shopGlass,0x31434F,new V(u.x,p.y+9.743f,u.z),u,new V(v.x,p.y+9.743f,v.z),v,1,1);
    f.Beam(0,0x728486,new V(u.x,p.y+9.735f,u.z),u,.251f,.248f);
   }
  }
  RegisterLight(-1,p+new V(0,8,-17),p+V.back*18,false);
#endif
 }
}
