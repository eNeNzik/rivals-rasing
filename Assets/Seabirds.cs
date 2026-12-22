#if !RR_BOT
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
using System.Collections.Generic;
public partial class Rivals{
 // Continuous, world-anchored paths. A bird's heading comes from the
 // tangent to the path and its bank from the local centripetal force.
 readonly struct Roost{
  public readonly V center;
  public readonly float radius,offset,speed;
  public readonly int species,count;
  public Roost(V p,float span,int kind,int n){
   center=p;radius=span;species=kind;count=n;
   offset=p.z*.0712f+p.x*.035f;speed=(kind==1?13.15f:kind==2?16.37f:10.21f)/span;
  }
  public V Trace(int id,double time){
   float phase=offset+.235f*id+.072f*Sin(id*13.185f);
   float sweep=(float)(time%(2*System.Math.PI/speed))*speed;
   float a=phase+sweep;
   float arm=radius*(1+.113f*Sin(3.17f*id+phase)+.057f*Sin(3*a));
   float altitude=2.371f*Cos(a*3+id*.71f)+1.37f*Cos(a*4+id*.245f)+id*.338f;
   return center+new V(Cos(a)*arm,altitude,Sin(a)*arm*1.183f);
  }
  public void Pose(int id,double time,out V p,out Q q,out float upper,out float wrist){
   p=Trace(id,time);
   V next=Trace(id,time+.14),prev=Trace(id,time-.14);
   V forward=(next-prev).normalized;
   float pull=V.Dot((next-p)+(prev-p),V.Cross(V.up,forward))/.0196f;
   if(!float.IsFinite(pull))pull=0;
   float lean=Clamp(Atan2(pull,9.81f)*Rad2Deg,-49,49);
   float rate=species==0?3.071f:species==1?4.112f:2.151f;
   float beat=(float)(time%(1/rate))*rate*(PI*2)+id*2.59f+offset;
   float energy=(1+Sin((float)(time%31)*(2*PI/31)*(6+species)+id*1.051f+offset))*.5f;
   float flight=SmoothStep(0,1,(energy+forward.y*.51f-(species==2?.756f:.298f))*2.25f);
   upper=8.15f+flight*37*Sin(beat)-4*Cos(beat*2)*flight;
   wrist=-8.88f+flight*(25*Sin(beat-1.23f)-16);
   q=Q.LookRotation(forward,V.up)*Q.Euler(-2.24f-1.613f*flight*Cos(beat),0,-lean);
  }
 }
 readonly List<Roost> rookeries=new List<Roost>();
 readonly PlantDraw[,] wings=new PlantDraw[3,5];
 void Flyways(){
  for(int species=0;species<3;species++)ShapeBird(species);
  foreach(var p in wharves){
   rookeries.Add(new Roost(new V(p.end-83,10.34f,p.z+53),51,0,p.resort?9:11));
  }
  foreach(int z in new[]{-9136,-8341,-7480,-6870,-6023,-4269,-2316,-14,2224,3241,3924,4496,4854,6536,7278,7821,9223}){
   rookeries.Add(new Roost(new V(Shore(z)-41,12.32f,z),26,0,7));
  }
  foreach(var basin in new[]{new V(4520,217,6900),new V(7300,331,7900),new V(7660,128,3650)}){
   rookeries.Add(new Roost(basin+V.up*11.85f,71,0,8));
  }
  void Inland(V p,float r,int type,int n){
   if(PowerPlant(p))return;
   float roof=p.y;
   for(int j=0;j<36;j++){
    float a=2*PI*j/36;
    for(int i=0;i<=3;i++){
     float dist=r*(.71f+i*.228f);
     V point=p+XZ(Cos(a)*dist,Sin(a)*dist);
     roof=Max(roof,Height(point.x,point.z));
    }
   }
   foreach(var lot in estates)if(Flat(lot.p-p).sqrMagnitude<Pow(r*1.5f+19,2))roof=Max(roof,lot.p.y+lot.top);
   foreach(var mill in mills)if(Flat(mill-p).sqrMagnitude<Pow(r*1.5f+46,2))roof=Max(roof,mill.y+31);
   p.y=roof+(type==1?27.55f:58.6f);
   rookeries.Add(new Roost(p,r,type,n));
  }
  foreach(var point in dairy)Inland(point,42,1,8);
  foreach(var site in villages)Inland(site.at,75,1,9);
  foreach(var portal in bores)Inland(portal.Middle,114,2,3);
  for(int i=127;i<=198;i+=4){
   var road=routes[i].path;
   V apex=road[road.Length/2];
   for(int j=57;j<road.Length-57;j+=6)if(road[j].y>apex.y)apex=road[j];
   if(apex.y>188)Inland(apex,89,2,2);
  }
 }
 void ShapeBird(int kind){
  var body=new Fabric();
  int back=kind==0?0xC3C9CA:kind==1?0x282B30:0x654837;
  int breast=kind==0?0xF1F1E4:kind==1?0x333539:0xA9926D;
  int dark=kind==0?0x373A42:kind==1?0x1D2025:0x47392F;
  int feet=kind==1?0x26272A:0xD99824;
  // An asymmetric loft gives a curved keel, round head and short beak.
  float[] z={-.291f,-.246f,-.184f,-.097f,-.053f,.042f,.105f,.148f,.178f,.213f,.256f,.276f,.294f,.301f};
  float[] girth={.002f,.029f,.052f,.081f,.091f,.097f,.091f,.074f,.062f,.067f,.063f,.049f,.033f,.017f};
  float[] h={.028f,.017f,.008f,0,0,.002f,.014f,.039f,.062f,.075f,.079f,.079f,.075f,.072f};
  V Hull(int i,int k)=>new V(girth[i]*Cos(k*PI/9)*.946f,h[i]+girth[i]*Sin(k*PI/9),z[i]);
  V Normal(int i,int k)=>V.Cross(Hull(i,k+1)-Hull(i,k-1),Hull(Min(z.Length-1,i+1),k)-Hull(Max(0,i-1),k)).normalized;
  for(int i=0;i<z.Length-1;i++)for(int k=0;k<18;k++){
   bool crown=kind==2&&i>=8&&k<9;
   int color=crown?0x8E663F:k<8&&i<7?back:breast;
   if(i>7&&k>=1&&k<4&&kind==1)color=dark;
   body.Quad(0,color,Hull(i,k),Hull(i,k+1),Hull(i+1,k),Hull(i+1,k+1),1,1);
   body.Shade(Normal(i,k),Normal(i,k+1),Normal(i+1,k),Normal(i+1,k+1));
  }
  V beak=new V(0,.074f,kind==2?.345f:.363f);
  body.Tube(0,feet,new V(0,.072f,.276f),beak,.025f,.011f,10);
  body.Tube(0,kind==1?0x0E1719:kind==2?0x28241E:0xE9B641,beak,beak+new V(0,kind==2?-.029f:-.008f,.018f),.012f,.003f,9);
  if(kind==0)body.Tube(0,0xBD543E,new V(0,.056f,.341f),new V(0,.06f,.355f),.006f,.004f,8);
  for(int s=-1;s<=1;s+=2){
   var eye=new V(.0539f*s,.094f,.252f);
   body.Tube(0,kind==0?0x9C9756:feet,eye-V.right*s*.003f,eye+V.right*s*.006f,.012f,.009f,12);
   body.Tube(5,0x0E1415,eye,eye+V.right*s*.008f,.009f,.0068f,12);
   body.Tube(0,feet,new V(.037f*s,-.053f,-.071f),new V(.041f*s,-.049f,-.227f),.009f,.004f,6);
  }
  void Plume(Fabric mesh,V basePoint,V tip,float half,int top,int bottom,int endColor){
   V axis=tip-basePoint;
   V across=V.Cross(V.up,axis).normalized;
   for(int j=0;j<4;j++){
    float t=j*.25f,u=t+.25f;
    V P(float f,float span)=>basePoint+axis*f-V.up*(.011f*f*f+.0017f*Abs(span))+across*
     (half*span*(f<.25f?.83f:f<.74f?1:f<.95f?.85f:.173f));
    V a=P(t,-1),b=P(t,1),c=P(u,-1),d=P(u,1);
    mesh.Quad(0,j==3?endColor:top,a,c,b,d,1,1);
    mesh.Quad(0,j==3?endColor:bottom,b,d,a,c,1,1);
   }
  }
  for(int i=-6;i<=6;i++){
   V stem=new V(.008f*i,.006f,-.139f);
   V tip=new V(.0186f*i,.047f-.0013f*i*i,-.376f+.0013f*i*i);
   Plume(body,stem,tip,.017f,back,breast,kind==0?breast:dark);
  }
  wings[kind,0]=Cast(body,"Flight • keel "+kind);
  for(int sign=-1;sign<=1;sign+=2){
   var arm=new Fabric();var hand=new Fabric();
   // Loft the leading edge, including the shoulder inside the breast
   // and a broad overlap below the wrist for the steepest upstroke.
   V Wing(float u,float v){
    float t=u*1.143f-.105f;
    float root=Cos(t*PI*.512f);
    float f=Sin(PI*v);
    return new V(.339f*t*sign+v*.017f*sign,.018f*Sin(t*3.442f)+
     f*.028f*(1-t*.718f)-v*v*.036f,.073f+.031f*t-v*(.259f+.043f*root-.074f*t));
   }
   for(int i=0;i<12;i++){
    float u=i/12f,w=(i+1f)/12;
    for(int j=0;j<4;j++){
     float a=j*.25f,b=a+.25f;
     V s=Wing(u,a),t=Wing(w,a),v=Wing(u,b),r=Wing(w,b);
     int paint=kind>0&&i%3==2?back-0x050503:back;
     arm.Quad(0,sign>0?paint:breast,s,t,v,r,1,1);
     arm.Quad(0,sign>0?breast:paint,s,v,t,r,1,1);
    }
    arm.Tube(0,back,Wing(u,0),Wing(w,0),.013f,.013f,6,false);
    Plume(arm,Wing(u,.43f),Wing(u,1)+new V(.016f*sign,-.003f,-.038f),.026f,back,breast,kind>0?dark:back);
   }
   // Separate the longer feathers only beyond the hand coverts.
   for(int j=0;j<13;j++){
    float u=j/12f;
    V start=new V(-.047f*sign,-.034f*u*u,.103f-.214f*u);
    float length=kind==2?.447f:.415f;
    float behind=(kind==0?.17f:kind==2?.061f:.125f)+.17f*u;
    var tip=new V(sign*length*(1-.686f*u*u),-.019f+.018f*Sin(u*PI)-.029f*u,.101f-behind+.052f*u*u);
    if(kind==2){
     tip.z+=.071f*(1-2*u);
     tip.x-=sign*(.071f*Cos(u*PI*2)+.023f*Cos(u*PI*4));
    }
    V axis=tip-start;
    int c=j<5?dark:kind>0&&j%2==1?back-0x070704:back;
    Plume(hand,start,tip,.029f,c,kind==0&&j<6?back:breast,j>6?back:dark);
    Plume(hand,start+V.up*(.0052f+j*.00037f),start+axis*.692f+V.up*.015f,.042f,back,breast,back);
   }
   int n=sign<0?1:3;
   wings[kind,n]=Cast(arm,"Wing • humerus "+kind);
   wings[kind,n+1]=Cast(hand,"Wing • primaries "+kind);
  }
 }
 void Birds(Camera lens){
  if(lens!=cam&&lens!=saltMirror||nightLight>.95f)return;
  float distance=quality==0?115:quality==1?204:317;
  V eye=lens.transform.position;
  foreach(var entry in rookeries){
   V delta=entry.center-eye;
   float radius=entry.radius*1.49f;
   if(delta.sqrMagnitude>(distance+radius)*(distance+radius)||V.Dot(delta,lens.transform.forward)< -radius)continue;
   int kind=entry.species;
   for(int id=0;id<entry.count;id++){
    entry.Pose(id,SceneryTime,out var p,out var q,out float flap,out float bend);
    if(RRWeather.Wet(weather)){
     // Gusts lift the leading edge, curving primary feathers into the wind.
     float gust=Sin((float)(SceneryTime%97)*(2*PI/97)*18+p.x*.07f);
     flap+=gust*9.76f;bend-=4.79f*gust;
     p.y-=2.1f+.53f*gust;
    }
    float d=V.Distance(eye,p);
    if(d>distance)continue;
    float scale=(kind==2?1.446f:kind==1?.811f:1.058f)*(1+.132f*Cos(8.513f*id));
    scale*=(1-SmoothStep(0,1,(d/distance-.791f)*4.785f))*(1-SmoothStep(0,1,(nightLight-.486f)*2.15f));
    if(scale<.061f)continue;
    wings[kind,0].Add(lens,Matrix4x4.TRS(p,q,V.one*scale));
    for(int s=-1;s<=1;s+=2){
     V shoulder=p+q*new V(.062f*s,.048f,.026f)*scale;
     var arm=q*Q.Euler(0,0,flap*s);
     V wrist=shoulder+arm*(V.right*(s*.339f*scale));
     int k=s<0?1:3;
     wings[kind,k].Add(lens,Matrix4x4.TRS(shoulder,arm,V.one*scale));
     wings[kind,k+1].Add(lens,Matrix4x4.TRS(wrist,arm*Q.Euler(0,3.81f,bend*s),V.one*scale));
    }
   }
  }
  for(int i=0;i<3;i++)for(int k=0;k<5;k++)wings[i,k].Render(lens);
 }
}
#endif