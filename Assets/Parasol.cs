using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
using System.Collections.Generic;
public partial class Rivals{
 int shadesAtSea;
 void BeachSet(V p,int color,int spin){
  if(Clearance(p)<3||OccupiedPlot(p,2)||HarbourLimit(p,2.5f)||Reserved(p))return;
  p=AtPaving(p,-.113f);
  int id=barriers.Count;
  Block(p,"loungers",1.56f,1.55f);
  if(id==barriers.Count)return;
  var baseObj=new GameObject("Parasol • twin beds").transform;
  baseObj.SetParent(world,false);
  var tilt=Q.FromToRotation(V.up,Up(p))*Q.Euler(0,spin%19-9,0);
  baseObj.SetPositionAndRotation(p,tilt);
  if(!fallenKits.ContainsKey("loungers")){
   V[] Box(V p,float x,float y,float z){
    var corners=new V[8];
    for(int i=0;i<8;i++)corners[i]=p+new V((i&1)==0?x:-x,(i&2)==0?y:-y,(i&4)==0?z:-z);
    return corners;
   }
   var canopy=new V[25];
   for(int i=0;i<24;i++){
    canopy[i]=Q.Euler(0,i*15,0)*new V(0,2.22f,1.773f);
   }
   canopy[24]=V.up*2.887f;
   fallenKits["loungers"]=new[]{Box(V.up*1.439f,.042f,1.439f,.042f),canopy,
    Box(new V(-.34f,.49f,1.055f),1.11f,.41f,.411f),Box(new V(-.34f,.49f,-1.055f),1.11f,.41f,.411f)};
  }
  loose[id]=new Prop{t=baseObj,basePos=p,rest=tilt};
  shadesAtSea++;
#if !RR_BOT
  baseObj.gameObject.layer=9;
  int variation=spin%3==0?0:1;
  int key=color*2+variation;
  if(!strandKits.TryGetValue(key,out Mesh kit)){
   kit=Sunshade(color,variation>0);
   strandKits[key]=kit;
  }
  baseObj.gameObject.AddComponent<MeshFilter>().sharedMesh=kit;
  baseObj.gameObject.AddComponent<MeshRenderer>().sharedMaterial=facadePaint;
#endif
 }
#if !RR_BOT
 readonly Dictionary<int,Mesh> strandKits=new Dictionary<int,Mesh>();
 static Mesh Sunshade(int paint,bool stripe){
  const int white=0xF4EEDA;
  var m=new Fabric();
  m.Tube(0,0x987D58,V.zero,V.up*2.839f,.056f,.052f,11);
  m.Tube(alloy,0x665E51,V.up*1.632f,V.up*1.737f,.069f,.068f,12);
  m.Tube(0,white,V.up*2.76f,V.up*2.913f,.107f,.082f,12);
  V Curve(int i,int k){
   float u=i/4.0f,t=k*.25f;
   float a=u*PI/6;
   float seam=Abs(Cos(PI*u));
   float r=1.787f*t*(.962f+.038f*seam);
   return new V(r*Cos(a),2.83f-.119f*t-.465f*t*t+.038f*(1-seam)*t,r*Sin(a));
  }
  for(int i=0;i<48;i++){
   int tone=i/4%2==0?paint:white;
   for(int j=0;j<=4;j++){
    V u=Curve(i,j),v=Curve(i+1,j);
    float Drop(int k)=>.091f+Abs(Sin(k*PI*.25f))*.092f;
    V w=j==4?u-V.up*Drop(i):Curve(i,j+1);
    V q=j==4?v-V.up*Drop(i+1):Curve(i+1,j+1);
    if(j==0){
     V center=V.up*2.83f;
     m.Quad(44,tone,center,q,w,V.zero,1,1,0,true);
     m.Quad(44,tone,center,w,q,V.zero,1,1,0,true);
    }else{
     m.Quad(44,tone,u,v,w,q,1,1);
     m.Quad(44,tone,u,w,v,q,1,1);
    }
   }
   if(i%4==0){
    m.Beam(0,0xDFCCAD,V.up*2.643f,Curve(i,4)-V.up*.008f,.032f,.029f);
    m.Beam(alloy,0xCEB99F,V.up*2.137f,Curve(i,2)-V.up*.108f,.025f,.024f);
   }
  }
  for(int side=-1;side<=1;side+=2){
   V origin=new V(-.356f,.46f,side*1.06f);
   for(int s=-1;s<=1;s+=2){
    V near=origin+V.forward*(s*.368f);
    m.Beam(alloy,0xE3DFD1,near-V.right*1.085f,near+V.right*1.087f,.073f,.082f);
    m.Beam(alloy,0xE3DFD1,near+V.right*.325f,near+new V(.989f,.586f,0),.072f,.086f);
    for(int n=-1;n<=1;n+=2){
     V foot=near+V.right*(.775f*n);
     m.Beam(alloy,0xBCB7A9,foot+V.right*n*.145f,foot-V.up*.411f,.067f,.074f);
     m.Beam(alloy,0xBCB7A9,foot-V.right*n*.13f,foot-V.up*.403f,.067f,.076f);
    }
   }
   m.Box(44,white,origin-V.right*.361f,new V(1.41f,.134f,.736f),Q.identity);
   var q=Q.Euler(0,0,40);
   V seat=origin+new V(.635f,.293f,0);
   m.Box(44,paint,seat,new V(.893f,.161f,.729f),q);
   m.Box(44,white,seat+q*new V(.273f,.116f,0),new V(.219f,.117f,.658f),q);
   int bands=stripe?8:2;
   for(int k=0;k<bands;k++){
    V towel=origin+new V(-.434f,.078f,.546f*(k/(bands-1f)-.5f));
    m.Box(44,k%2==0?paint:white,towel,new V(.862f,.027f,.548f/bands+.016f),Q.identity);
   }
   m.Tube(alloy,0xAAA599,origin+new V(.956f,-.25f,-.365f),origin+new V(.956f,-.25f,.365f),.152f,.152f,12);
  }
  m.Tube(0,0xAD8753,V.right*.503f,V.right*.503f+V.up*.651f,.059f,.058f);
  m.Tube(0,0xA57E54,V.right*.503f+V.up*.631f,V.right*.503f+V.up*.697f,.368f,.362f,18);
  m.Tube(0,0xDCF0E4,new V(.635f,.72f,.134f),new V(.635f,.866f,.134f),.048f,.062f,8);
  return m.Finish("Shade and deckchairs");
 }
#endif
}
