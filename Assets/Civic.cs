using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using Q=UnityEngine.Quaternion;
using V=UnityEngine.Vector3;
public partial class Rivals {
 int parkCount,bays,squares;
 // A grid follows the same XZ lattice as the suspension triangles. Insets
 // at cross streets leave a narrow visible strip of sidewalk and kerb.
#if !RR_BOT
 void Pavement(V center,float width,float depth,int mat=streetTile,int paint=0xD0C9BB,float lift=.052f){
  var book=Blocks(center);
  float x0=center.x-width*.5f,x1=x0+width;
  float z0=center.z-depth*.5f,z1=z0+depth;
  V Floor(float x,float z){
   V p=XZ(x,z);p.y=SurfaceHeight(p)+lift;return p;
  }
  for(float x=x0;x<x1-.002f;){
   float u=Min((FloorToInt(x/2.5f+.0001f)+1)*2.5f,x1);
   for(float z=z0;z<z1-.002f;){
    float v=Min((FloorToInt(z/2.5f+.0001f)+1)*2.5f,z1);
    book.Quad(mat,paint,Floor(x,z),Floor(x,v),Floor(u,z),Floor(u,v),u-x,v-z);
    if(v<=z+.0001f)break;z=v;
   }
   if(u<=x+.0001f)break;x=u;
  }
 }
 void ParkVehicle(V at,int k,float yaw,int colour){
  PrepareCoatings();
  var model=Resources.Load<GameObject>(civilianNames[k]);
  var root=new GameObject("Parked "+k).transform;root.SetParent(world,false);
  var levels=root.gameObject.AddComponent<LODGroup>();
  MaterialPropertyBlock tint=new MaterialPropertyBlock();
  FixColour(tint,"_Basecoat",fleetColors[colour]);
  tint.SetVector("_Condition",new Vector4(.068f,0,0,0));
  LOD Setup(string name,float threshold){
   var original=model.transform.Find(name);
   var body=Instantiate(original,root,false);
   body.localPosition=original.localPosition;body.localRotation=original.localRotation;body.localScale=original.localScale;
   var r=body.GetComponent<MeshRenderer>();
   var slots=r.sharedMaterials;
   for(int i=0;i<slots.Length;i++)slots[i]=vehicleFinish;
   r.sharedMaterials=slots;r.SetPropertyBlock(tint);
   return new LOD(threshold,new Renderer[]{r});
  }
  levels.SetLODs(new[]{Setup("Street",.044f),Setup("Horizon",.0086f)});
  levels.RecalculateBounds();
  var slope=Up(at);
  root.SetPositionAndRotation(at+V.up*.09f,Q.FromToRotation(V.up,slope)*Q.Euler(0,yaw,0));
 }
#endif
 void ReserveParking(V at,float w,float d,int seed){
  bool Safe(V q,float gap)=>Clearance(q)>=gap&& !Reserved(q)&&!WaterMargin(q,1.64f)&&!OccupiedPlot(q,gap*.5f);
  if(!Safe(at,w*.4f))return;
  for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)if(!Safe(at+XZ(w*.49f*i,d*.49f*j),.96f))return;
  parkCount++;
#if !RR_BOT
  var mesh=Blocks(at);
  Pavement(at,w,d,parkFloor,0x827F7C);
  void Mark(V a,V b,float width=.105f){
   int count=CeilToInt((a-b).magnitude);
   V prev=V.zero;
   for(int i=0;i<=count;i++){
    V p=V.Lerp(a,b,i/(float)count);
    p.y=SurfaceHeight(p)+.078f;
    if(i!=0)mesh.Beam(0,0xEBE4CD,prev,p,width,.02f);
    prev=p;
   }
  }
#endif
  int slots=FloorToInt((d-8)/3.29f);
  for(int side=-1;side<=1;side+=2){
   V start=at+XZ(side*(w*.5f-3.56f),-slots*1.645f);
   for(int j=0;j<=slots;j++){
    var p=start+XZ(0,j*3.29f);
#if !RR_BOT
    Mark(p-XZ(2.65f,0),p+XZ(2.65f,0));
#endif
    if(j==slots)continue;
    var b=Ground(p+XZ(0,1.645f));
    int id=StableLot(b,seed);
    if(id%11>5||!Safe(b,1.89f))continue;
    int k=new[]{0,4,6,1,8,10,12,13,14,15}[id%10];
    float yaw=90*side*(id%3==0?-1:1);
    RegisterSolid(b,"parked",.947f,2.29f,yaw,0);bays++;
#if !RR_BOT
    ParkVehicle(b,k,yaw,(id/17)%fleetColors.Length);
#endif
   }
   V pole=at+XZ(side*(w*.5f-1),d*.5f-1.1f);
   Lamp(pole,XZ(-side,0),true);
  }
  V post=Ground(at+XZ(4.1f,-d*.5f+1.42f));
  RegisterSolid(post,"parking",.099f,0,0,0);
#if !RR_BOT
  mesh.Beam(alloy,0x626C73,post,post+V.up*2.88f,.126f,.127f);
  mesh.Box(alloy,0xAAB9CB,post+V.up*2.67f,new V(2.7f,.94f,.139f),Q.identity);
  StreetSign(post+V.up*2.67f+V.back*.084f,Q.Euler(0,180,0),31,2.58f,.847f,false);
#endif
 }
 void ReserveSquare(V at,float w,float d,int seed){
  bool Usable(V v,float space)=>Clearance(v)>space&&!Reserved(v)&&!OccupiedPlot(v,space)&&!WaterMargin(v);
  if(!Usable(at,9))return;
  float a=w*.5f,b=d*.5f;
  V center=Ground(at,.085f);squares++;
#if !RR_BOT
  var mesh=Blocks(at);
  Pavement(at,w,5.22f);Pavement(at,5.22f,d,trackSlab,0xE3DBBF,.072f);
  Pavement(at,14.83f,14.83f,streetTile,0xC7BFB6,.091f);
#endif
  if(Usable(center,4.52f)){
   Block(center,"fountain",3.79f);
   Part("CEC9BB/DeckConcrete",center,new V(8,.59f,8),0,pipe);
   Part("2F95A1/Water",center+V.up*.337f,new V(7,.135f,7),0,pipe);
   Rod("9D998E",center,center+V.up*2.18f,.893f);
   Part("D4D0BC",center+V.up*1.67f,new V(3.67f,.49f,3.67f),0,pipe);
   for(int n=0;n<24;n++){
    float t=n*15;
    V edge=center+Q.Euler(0,t,0)*V.forward*3.61f;
    Part("D6D3C8/DeckConcrete",edge+V.up*.37f,new V(1,.385f,.431f),t);
   }
  }
  for(int side=-1;side<=1;side+=2)for(int row=-1;row<=1;row+=2){
   V island=at+XZ(side*a*.52f,row*b*.54f);
   for(int i=0;i<8;i++){
    V p=island+XZ(Sin(i*5.717f+seed%8)*a*.32f,Cos(i*1.72f)*b*.338f);
    if(Usable(p,1.52f))Canopy(Ground(p,-.11f),8+(i*7+seed%7)%6,i*46,2);
   }
   for(int j=0;j<7;j++){
    V bush=island+XZ(j*1.75f-5.1f,-row*b*.34f);
    if(Usable(bush,1.4f))Sow(new Plant(Ground(bush),12,.98f,1.79f,27*j));
   }
   V pole=at+XZ(side*8.85f,row*8.86f);
   if(Usable(pole,1))Lamp(pole,-Flat(pole-at).normalized,true);
   V bench=at+XZ(side*13,row*2.53f);
   if(Usable(bench,2.18f))StreetFurniture(bench,V.back*row,2);
  }
 }
}
