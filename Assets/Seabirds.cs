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
  float[] z={-.267f,-.164f,-.053f,.083f,.153f,.226f,.275f,.301f};
  float[] r={.024f,.061f,.092f,.096f,.073f,.071f,.054f,.019f};
  float[] h={.032f,.012f,0,.009f,.056f,.085f,.08f,.071f};
  V Hull(int i,int k)=>new V(r[i]*Cos(k*PI/6),h[i]+r[i]*Sin(k*PI/6),z[i]);
  for(int i=0;i<z.Length-1;i++)for(int k=0;k<12;k++)
   body.Quad(0,k<5&&i<5?back:breast,Hull(i,k),Hull(i,k+1),Hull(i+1,k),Hull(i+1,k+1),1,1);
  body.Tube(0,feet,new V(0,.072f,.28f),new V(0,.055f,.378f),.022f,.007f,7);
  for(int s=-1;s<=1;s+=2){
   var eye=new V(.051f*s,.096f,.261f);
   body.Tube(0,0x11121B,eye-V.right*s*.004f,eye+V.right*s*.009f,.009f,.009f,7);
   body.Beam(0,feet,new V(.037f*s,-.051f,-.071f),new V(.041f*s,-.063f,-.241f),.012f,.013f);
  }
  for(int i=-4;i<=4;i++){
   V stem=new V(.013f*i,.014f,-.154f);
   V tip=new V(.026f*i,.031f,-.378f+.003f*i*i);
   body.Beam(0,i%2==0?back:breast,stem,tip,.039f,.011f);
  }
  wings[kind,0]=Cast(body,"Flight • keel "+kind);
  for(int sign=-1;sign<=1;sign+=2){
   var arm=new Fabric();var hand=new Fabric();
   // Two hinged wing sections with overlapping primaries around each wrist.
   for(int i=0;i<7;i++){
    float u=i/7f;
    V a=new V(.339f*u*sign,.025f*Sin(PI*u),.061f+.043f*u);
    V b=new V(.339f*(u+.14286f)*sign,.025f*Sin(PI*(u+.14286f)),.061f+.043f*(u+.14286f));
    V edge=a+new V(.034f*sign,-.043f,-.252f+.061f*u);
    V end=b+new V(.034f*sign,-.043f,-.252f+.061f*(u+.14286f));
    arm.Quad(0,sign>0?breast:back,a,edge,b,end,1,1);
    arm.Quad(0,sign>0?back:breast,edge,a,end,b,1,1);
    arm.Beam(0,back,a,b,.031f,.021f);
    arm.Beam(0,kind>0?dark:back,edge,end,.056f,.007f);
   }
   // Taper at the outer end. Buzzards fan the separate finger feathers.
   for(int j=0;j<10;j++){
    float u=j/9f;
    V start=new V(.078f*sign*u,0,.101f-.169f*u);
    float length=kind==2?.438f:.405f;
    float behind=(kind==0?.172f:kind==2?.044f:.116f)+.19f*u;
    var tip=new V(sign*length*(1-.37f*u*u),-.026f*(1-u),.101f-behind);
    if(kind==2)tip.z+=.049f*(1-2*u);
    V axis=tip-start;
    V across=V.Cross(V.up,axis).normalized*.029f;
    V v=tip-axis*.26f;
    hand.Beam(0,j>5?back:dark,v,tip,.039f,.009f);
    hand.Quad(0,back,start-across,v-across*.74f,start+across,v+across*.74f,1,1);
    hand.Quad(0,breast,start+across,v+across*.74f,start-across,v-across*.74f,1,1);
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
    if(weather==3){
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