using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 // The trunk and leaf bases bend toward the sea. The same origin is
 // used for the palm's contact, crown and distant silhouette.
 int palms;
 void Palm(V at,float height,float angle){
  if(!Vacant(at,1.85f)||HarbourLimit(at,1.93f)||Decked(at,.61f))return;
  at=AtPaving(at,-.32f);
  Block(at,"palm",.287f);
  palms++;
#if !RR_BOT
  int id=StableLot(at)%4;
  if(palmDrafts==null){
   palmDrafts=new PlantDraw[12];
   for(int i=0;i<palmDrafts.Length;i++)palmDrafts[i]=Fronds(i%4,i/4);
  }
  float s=height/8.26f;
  palmRows.Add((at,Matrix4x4.TRS(at,Q.Euler(0,angle,0),new V(.67f+s*.33f,s,.67f+s*.33f)),id));
#endif
 }
#if !RR_BOT
 readonly List<(V p,Matrix4x4 matrix,int type)> palmRows=new List<(V,Matrix4x4,int)>();
 PlantDraw[] palmDrafts;
 PlantDraw Fronds(int v,int lod){
  var b=new Fabric();
  bool near=lod==0;
  V Trunk(float u)=>new V((.81f+.18f*v)*u*u*(1.674f-.7f*u),u*8.26f,.201f*Sin(3.6f*u));
  float Radius(float u)=>.285f-.155f*u+.083f*Pow(u,9)+.073f*Exp(-16*u);
  int steps=near?47:lod==1?12:5;
  for(int j=0;j<steps;j++){
   float u=(float)j/steps,t=(j+1f)/steps;
   b.Tube(41,u>.92?0x877040:j%4==1?0x8A644B:0xA68060,Trunk(u),Trunk(t),Radius(u),Radius(t)+(near?.021f:0),near?10:6,false);
   if(near){
    V mark=Trunk(t);
    b.Tube(0,0x564632,mark,mark+V.up*.034f,Radius(t)+.023f,Radius(t)+.005f,10,false);
   }
  }
  var top=Trunk(1);
  for(int k=0;k<(lod==2?19:24);k++){
   V dir=Q.Euler(0,137.51f*k+v*11,0)*V.right,cross=V.Cross(dir,V.up);
   float u=k/23f,length=(.84f+.18f*Sin(82.12f*k+v))*3.828f;
   float h=Lerp(2.17f,-2.846f,u)+.41f*Cos(k*52.114f+v);
   int tint=k>=21?0x898346:k>14?0x405834:k%3==1?0x748E3A:k%3==2?0x60872D:0x52712C;
   if(near){
    V baseLeaf=top+dir*.231f-V.up*(u*.694f);
    b.Beam(0,0x776033,baseLeaf,baseLeaf+dir*.213f+V.up*.196f,.231f,.265f);
    if(k%3==0&&k<18){
     V nut=top+dir*.361f-V.up*(.33f+u*.21f);
     b.Tube(0,0x6B6435,nut,nut+V.up*.235f,.095f,.176f,8);
     b.Tube(0,0x7F7436,nut+V.up*.235f,nut+V.up*.328f,.176f,.071f,8);
    }
   }
   V Stem(float t)=>top+dir*(length*t*(.8f+.24f*u))+
    V.up*(t*h+Sin(t*PI)*(1.312f-.418f*u)-.348f*u)+cross*(.197f*t*t*Cos(k));
   int n=near?24:lod==1?9:4;
   for(int j=0;j<n;j++){
    float a=j/(float)n,c=(j+1f)/n;
    V start=Stem(a),end=Stem(c);
    if(near&&j%3==0){
     V rib=Stem(Min(1,a+3f/n));
     float w=.042f-.038f*a;
     b.Quad(45,0x7A843E,start-cross*w,start+cross*w,rib-cross*w,rib+cross*w,1,1,a,false,Min(1,a+3f/n));
    }
    foreach(int s in new[]{-1,1}){
     V Side(float t,float lag){
      float width=(.416f+.153f*Sin(k*4.18f))*Pow(Max(0,Sin(t*PI)),.57f);
      return Stem(t)+((cross*s-V.up*(.43f+t*.371f))+dir*(.41f+t*.459f+lag))*width;
     }
     V edge=Side(a,0),tip=Side(c,near?-.121f:0);
     b.Quad(45,tint,start,edge,end,tip,1,1,a,false,c);
     b.Quad(45,tint,edge,start,tip,end,1,1,a,false,c);
    }
   }
  }
  return Cast(b,"Fan palm "+v+" • "+lod,lod<2);
 }
 void PalmDraw(Camera lens){
  if(lens.transform.position.x> -1140+sight[range]||palmDrafts==null)return;
  V eye=lens.transform.position;
  float near=quality==0?18:quality==1?45:81,mid=quality==0?98:quality==1?196:273;
  float horizon=Min(lens.farClipPlane+12,sight[range]);
  foreach(var item in palmRows){
   float d=(eye-item.p).sqrMagnitude;
   if(d>horizon*horizon)continue;
   if(!GeometryUtility.TestPlanesAABB(clipping,new Bounds(item.p+V.up*5,V.one*15)))continue;
   int lod=d>mid*mid?2:d>near*near?1:0;
   palmDrafts[item.type+4*lod].Add(lens,item.matrix);
  }
  foreach(var draw in palmDrafts)draw.Render(lens);
 }
#endif
}