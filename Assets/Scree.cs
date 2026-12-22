using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using R=UnityEngine.Random;
using static UnityEngine.Mathf;
using System.Collections.Generic;
public partial class Rivals {
 readonly Mesh[] shale=new Mesh[8];
 // A jointed upper face and a buried skirt. Split selected joints for sharp
 // fracture lines, share the middle for softer, river-rounded material.
 Mesh Slab(int seed){
  int sides=6+seed%4;
  var verts=new List<V>();var tri=new List<int>();
  void T(int a,int b,int c){tri.Add(a);tri.Add(b);tri.Add(c);}
  float tilt=R.Range(-.18f,.32f),skew=R.Range(-.34f,.28f),tip=R.Range(-.21f,.18f);
  for(int i=0;i<sides;i++){
   float angle=(i+R.Range(-.22f,.22f))*2*PI/sides;
   V p=new V(Cos(angle),0,Sin(angle))*R.Range(.79f,1.078f);
   float y=R.Range(.44f,.646f)+p.x*tilt+p.z*tip;
   V q=p*R.Range(.48f,.97f)+V.right*skew;
   verts.Add(.79f*p-V.up);verts.Add(p+V.up*R.Range(-.21f,.13f));
   verts.Add(q+V.up*y);verts.Add(q+V.up*y);
  }
  int tipIndex=verts.Count;
  verts.Add(new V(skew,R.Range(.57f,.82f),0));
  for(int i=0;i<sides;i++){
   int a=i*4,b=(i+1)%sides*4;
   T(a,a+1,b);T(b,a+1,b+1);T(a+1,a+2,b+2);T(a+1,b+2,b+1);T(a+3,tipIndex,b+3);
  }
  var mesh=new Mesh{name="Shale "+seed};
  mesh.SetVertices(verts);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();return mesh;
 }
 void RockShelf(V p,float size,float ratio,float height,float yaw,int variety,bool solid=true){
  string mat=variety%4==0?"94999A/Strata":variety%4==1?"ABA398/Strata":variety%4==2?"A5ADA9/Strata":"8B867C/Strata";
  Part(mat,p,new V(size,height,size*ratio),yaw,shale[variety%shale.Length]);
  if(solid)Block(p,"rock",size*.83f,size*ratio*.79f,yaw);
 }
 void RiverBluffs(){
  var original=R.state;R.InitState(47903);
  for(int i=0;i<shale.Length;i++)shale[i]=Slab(i);
  int count=0;
  for(int block=0;block<landform.beds.Length;block++){
   var cell=landform.beds[block];if(cell==null)continue;
   for(int j=0;j<20;j++)for(int i=0;i<20;i++){
    int n=i+j*21;if(cell.surface[n]==0)continue;
    bool torrent=cell.rapid[n]>78;
    if(R.value>(torrent?.69f:.041f))continue;
    float x=OriginX+(block%Highlands.U)*100+i*5,z=OriginZ+(block/Highlands.U)*100+j*5;
    V p=Ground(XZ(x+R.Range(-2,2),z+R.Range(-2,2)));
    float water=landform.Level(p.x,p.z),height=p.y-water;
    if(water< -2||height<(torrent?-2.17f:-.77f)||height>(torrent?14:2.78f))continue;
    float size=torrent?R.Range(1.17f,5.36f):R.Range(.47f,2.62f);
    if(Clearance(p)<size+4||Reserved(p))continue;
    float yaw=90-(cell.flow[n]-1)*(180f/127f)+R.Range(-23,23);
    float rise=size*R.Range(.78f,1.93f);
    RockShelf(p-V.up*.059f,size,R.Range(.71f,1.38f),rise,yaw,n+block,size>.72f);
    count++;
    for(int k=0;k<2;k++){
     V q=Ground(p+Q.Euler(0,yaw+92*k,0)*V.forward*size*1.21f);
     float r=size*R.Range(.21f,.56f);
     if(Clearance(q)>r+3)RockShelf(q,r,.76f,r*1.21f,yaw-27,k+n,r>.8f);
    }
   }
  }
  R.state=original;
  Debug.Log("BANK_SHELVES "+count);
 }
}
