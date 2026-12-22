using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using UV=UnityEngine.Vector4;
using static UnityEngine.Mathf;
public partial class Rivals {
 static float FloorRise(V p){
  if(Jetty(p,out float deck))return deck-Height(p.x,p.z);
  int k=RRGrade.Near(p.x,p.z);
  if(k<0)return 0;
  var r=RRGrade.Links[k];float x=p.x-r.x;
  if(Abs(p.z-r.z)>r.width+1.43f)return 0;
  if(Abs(x)<=RRGrade.Throat&&p.y<Height(p.x,p.z)+4)return 0;
  return RRGrade.Rise(x);
 }
 static int PlaneId(V p,V f){
  int index=RRGrade.Near(p.x,p.z);if(index<0)return 0;
  int old=p.y==0?0:p.y>Height(p.x,p.z)+4?1:-1;
  return RRGrade.Floor(p.x,p.z,f.x,f.z,old);
 }
 static V DrivenPoint(V p,V f,float plus=0,int tier=0){
  int k=RRGrade.Near(p.x,p.z);
  p.y=(Jetty(p,out float jetty)?jetty:Height(p.x,p.z))+plus;
  if(k>=0&&RRGrade.Floor(p.x,p.z,f.x,f.z,tier)>0)p.y+=RRGrade.Rise(p.x-RRGrade.Links[k].x);
  return p;
 }
 static bool WrongRoad(V p,int route){
  int i=RRGrade.Near(p.x,p.z);if(i<0)return false;
  var s=RRGrade.Links[i];
  if(Abs(p.x-s.x)>19||Abs(p.z-s.z)>14||p.y==0)return false;
  return p.y>Height(p.x,p.z)+4?route==s.minor:route==s.major;
 }
 readonly float[] underOffset=new float[RRGrade.Links.Length];
 void LowerPaint(float x,float z,ref RoadSample s){
  int k=RRGrade.Near(x,z);if(k<0)return;
  var v=RRGrade.Links[k];
  if(Abs(x-v.x)>RRGrade.Throat+4||Abs(z-v.z)>36)return;
  float n=x-v.x,half=k==0?6.18f:6.24f;
  float sign=k==0?1:-1;
  s.d=Min(9,Abs(n)-half);s.across=sign*n;s.width=half;s.along=underOffset[k]+sign*(z-v.z);
  s.owner=v.minor;s.other=9;
 }
 void AlignRamps(){
  foreach(var site in RRGrade.Links){
   var lower=routes[site.minor];
   int key=RRGrade.Near(site.x,site.z);
   float best=float.MaxValue;
   for(int k=0;k<lower.path.Length;k++){
    float dz=lower.path[k].z-site.z;
    if(Abs(dz)>=best)continue;
    best=Abs(dz);underOffset[key]=lower.metres[k]-(key==0?dz:-dz);
   }
   var p=routes[site.major].path;
   for(int i=0;i<p.Length;i++)if(Abs(p[i].x-site.x)<RRGrade.Run)
    p[i].y=Height(p[i].x,p[i].z)+RRGrade.Rise(p[i].x-site.x);
  }
 }
 void Flyovers(){
  foreach(var site in RRGrade.Links)BuildLink(site);
 }
 void BuildLink(RRGrade.Site r){
  const int run=(int)RRGrade.Run;
  float span=r.width+1.29f;
  V center=XZ(r.x,r.z);
  var floor=Height(r.x,r.z);
  string girders=r.major==147?"476E73":"956647";
  var vertices=new List<V>();
  var profile=new List<UV>();
  var stripe=new List<UV>();
  var tri=new List<int>();
  V At(float x,float z,float y=0){
   return center+new V(x,floor+RRGrade.Rise(x)+y,z);
  }
  // Paint an independent upper strip. Beneath it the lower road has its own
  // longitudinal marking and no false left or right turn.
  float offset=0;
  int first=0;
  var path=routes[r.major].path;
  while(first<path.Length-1&&path[first].x<r.x)first++;
  offset=routes[r.major].metres[first]-(path[first].x-r.x);
  float[] columns={-span,-r.width,-.1f,.1f,r.width,span};
  for(int x=-run;x<=run;x++){
   for(int j=0;j<columns.Length;j++){
    int n=vertices.Count,w=columns.Length;
    float z=columns[j];
    vertices.Add(At(x,z,.018f));
    profile.Add(new UV(Abs(z)-r.width,0,8,9));stripe.Add(new UV(-z,offset+x,r.width,0));
    if(x==run||j==w-1)continue;
    tri.Add(n);tri.Add(n+1);tri.Add(n+w);
    tri.Add(n+1);tri.Add(n+w+1);tri.Add(n+w);
   }
  }
  var deck=new Mesh{name="Motorway "+r.major};
  deck.SetVertices(vertices);deck.SetUVs(0,profile);deck.SetUVs(1,stripe);
  deck.SetTriangles(tri,0);deck.RecalculateNormals();deck.UploadMeshData(true);
  Surface("PavedGround",deck);
  for(int sign=-1;sign<=1;sign+=2){
   float z=(span-.19f)*sign;
   for(int n=-run;n<run;n+=2){
    V a=At(n,z),b=At(n+2,z);
    V h=V.up;
    Girder("B7B8AE/Concrete",a-h*.38f,b-h*.38f,.54f,1.06f);
    Girder("A6A6A0/Concrete",a+h*.22f,b+h*.22f,.41f,.38f);
    Girder("868B8D",a+h*.78f,b+h*.78f,.26f,.278f);
    Part("424D54",a+.59f*h,new V(.106f,.62f,.14f));
    if(n%6==0)Part("F0BC67/light",a+h*.74f-sign*V.forward*.15f,new V(.1f,.126f,.09f));
    int layer=Abs(n+1)<=RRGrade.Throat+1?1:0;
    RegisterSolid((a+b)*.5f,"rail",1.04f,.256f,0,layer);
    if(Abs(n+1)<17){
     Girder(girders,a-h*.81f-sign*V.forward*.39f,b-h*.81f-sign*V.forward*.39f,.68f,1.01f);
     Girder("C5C1B6/Concrete",a-h*.39f-sign*V.forward*span*.5f,b-h*.39f-sign*V.forward*span*.5f,span,.67f);
    }else{
     float rise=RRGrade.Rise(n+1);
     Part("8D8D81/Concrete",center+new V(n+1,floor+rise*.5f-.26f,z),new V(2.016f,rise+.54f,.435f));
     if(n%6==0&&rise>.89f)
      Part("ABAAA0/Concrete",center+new V(n,floor+rise*.5f-.27f,z+sign*.231f),new V(.32f,rise+.43f,.19f));
    }
   }
   float x=RRGrade.Throat*sign;
   V abut=center+new V(x,floor+3.34f,0);
   Part("94968F/Concrete",abut+V.right*sign*.74f,new V(1.57f,8.34f,span*2+.07f));
   Part("CBD2CE",abut+V.up*3.2f,new V(2.02f,.71f,span*2+.06f));
   RegisterSolid(abut+V.right*sign*.74f,"rail",.814f,span+.1f,0,-1);
   for(int j=-8;j<=8;j+=4){
    Part("42494A",abut+new V(-sign*.14f,1.49f,j),new V(.23f,.51f,2.24f));
    Part("F4E4BC/light",abut+new V(-sign*.27f,1.49f,j),new V(.054f,.23f,2.08f));
   }
   if(sign<0)for(int j=-3;j<=3;j++)Part("5B5F5B",center+new V(0,floor+7.34f,2.6f*j),new V(29,.6f,.49f));
  }
 }
}
