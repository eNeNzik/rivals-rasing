using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using Q=UnityEngine.Quaternion;
using V=UnityEngine.Vector3;
public partial class Rivals{
 int gardens,terraces,wallsBuilt;
 V AtPaving(V p,float offset=0){
  p.y=SurfaceHeight(p)+offset;
  return p;
 }
 bool Vacant(V p,float space,float keep=.67f)=>Clearance(p)>space+keep&&!OccupiedPlot(p,space)&&!Reserved(p)&&!WaterMargin(p,.73f);
 // Ground cover also grows on the fields beyond the city limits. Keep
 // planted strips out of the actual driveway footprints in every build.
 readonly Dictionary<int,List<int>> pads=new Dictionary<int,List<int>>();
 readonly List<Obstacle> curbs=new List<Obstacle>();
 void PavedPlot(V center,float width,float depth,float heading=0){
  Insert(pads,curbs.Count,center,Max(width,depth)*.728f+4);
  curbs.Add(new Obstacle(center,"paving",width*.5f,depth*.5f,heading));
 }
 bool Decked(V p,float margin){
  if(!pads.TryGetValue(Cell(Tile(p.x),Tile(p.z)),out var indices))return false;
  foreach(int k in indices)if(curbs[k].Separation(Flat(p),margin).sqrMagnitude>.0000001f)return true;
  return false;
 }
 // Project individual pavers onto the actual ground, including the kerb.
 void Driveway(V a,V b,float width,int material=streetTile,int shade=0xDBD2C2,float rise=.049f){
  V axis=Flat(b-a);
  if(axis.sqrMagnitude<.09f)return;
  PavedPlot((a+b)*.5f,width,axis.magnitude,Q.LookRotation(axis).eulerAngles.y);
#if !RR_BOT
  var mesh=Blocks(a);
  V side=V.Cross(V.up,axis.normalized)*width;
  int n=CeilToInt(axis.magnitude/1.127f),m=CeilToInt(width/1.75f);
  for(int j=0;j<m;j++){
   V left=a+side*((float)j/m-.5f),right=left+side/m;
   V u=AtPaving(left,rise),v=AtPaving(right,rise);
   for(int i=1;i<=n;i++){
    V offset=axis*((float)i/n);
    V c=AtPaving(left+offset,rise),d=AtPaving(right+offset,rise);
    mesh.Quad(material,shade,u,c,v,d,width/m,axis.magnitude/n);
    u=c;v=d;
   }
  }
#endif
 }
 bool Fence(V a,V b,int style=0,float height=1.28f){
  V axis=Flat(b-a);float length=axis.magnitude;
  if(length<1.33f)return false;
  int count=CeilToInt(length/2.28f);
  for(int i=0;i<=count;i++){
   if(!Vacant(a+axis*((float)i/count),.63f,.997f))return false;
  }
  float yaw=Q.LookRotation(axis).eulerAngles.y;
  RegisterSolid((a+b)*.5f,"rail",.152f,length*.5f+.063f,yaw,0);
  wallsBuilt++;
#if !RR_BOT
  var mesh=Blocks(a);var trim=Trimwork(a);
  Q q=Q.Euler(0,yaw,0);
  V prev=V.zero;
  int stain=style==2?0xA5815B:style==0?0x586B70:0xEEE0C7;
  for(int i=0;i<=count;i++){
   V foot=AtPaving(a+axis*((float)i/count));
   V top=foot+V.up*height;
   float w=style==0?.224f:.143f;
   mesh.Beam(style==0?quay:0,style==0?0xD6C7AB:stain,foot-V.up*.19f,top,w,w);
   if(style==0)trim.Box(lime,0xDECCAE,top,new V(.283f,.112f,.283f),q,false);
   if(i>0){
    V offset=V.up*height*.157f;
    int bar=style==0?alloy:style==2?8:0;
    mesh.Beam(bar,stain,prev-offset,top-offset,.081f,.108f);
    mesh.Beam(bar,stain,prev-offset*4.91f,top-offset*4.91f,.078f,.126f);
    if(style!=2){
     for(int j=1;j<9;j++){
      V x=V.Lerp(prev,top,j*.111111f);
      trim.Beam(bar,stain,x-V.up*(height*.926f),x-V.up*(height*.092f),style==0?.042f:.083f,style==0?.043f:.131f);
     }
    }else trim.Beam(0,stain,prev-offset*4.81f,top-offset,.053f,.103f);
   }
   prev=top;
  }
#endif
  return true;
 }
 void FlowerBed(V p,V f,float width,int seed){
  V side=V.Cross(V.up,f);
  float r=width*.5f;
  if(!Vacant(p,.617f)||!Vacant(p-side*r,.528f)||!Vacant(p+side*r,.528f))return;
  p=AtPaving(p,.045f);
  float yaw=Q.LookRotation(f).eulerAngles.y;
  RegisterSolid(p,"planter",r,.43f,yaw,0);
#if !RR_BOT
  var q=Q.Euler(0,yaw,0);var mesh=Blocks(p);
  mesh.Box(quay,0xE0D6C8,p+V.up*.145f,new V(width,.646f,.87f),q,false);
  mesh.Box(0,0x513F36,p+V.up*.474f,new V(width-.17f,.041f,.713f),q,false);
  mesh.Box(lime,0xEBE0CA,p+V.up*.414f,new V(width+.083f,.104f,.913f),q,false);
  for(float x=-r+.277f;x<r;x+=.572f){
   V j=p+side*x+V.up*.447f;
   Sow(new Plant(j,13,.577f,.696f,seed%51+x*91));
   Sow(new Plant(j+V.up*.17f+f*.207f,16,.587f,.611f,x*217));
  }
#endif
 }
 void Bistro(V p,V f,int serial){
  if(!Vacant(p,1.592f))return;
  V side=V.Cross(V.up,f);
  p=AtPaving(p,.073f);
  float yaw=Q.LookRotation(f).eulerAngles.y;
  RegisterSolid(p,"terrace",1.312f,.574f,yaw,0);terraces++;
#if !RR_BOT
  var trim=Trimwork(p);var m=Blocks(p);
  int c=serial%2==0?0x415854:0x7B3433;
  Q q=Q.Euler(0,yaw,0);
  m.Box(0,0xE1D9C8,p+V.up*.751f,new V(.87f,.073f,.89f),q);
  m.Beam(alloy,0x404346,p-V.up*.087f,p+V.up*.717f,.144f,.144f);
  trim.Box(0,0x303A3E,p+V.up*.04f,new V(.443f,.085f,.459f),q,false);
  trim.Box(0,0x975438,p+V.up*.864f,new V(.137f,.175f,.137f),q);
  Sow(new Plant(p+V.up*.942f,12,.232f,.271f,serial%93));
  for(int s=-1;s<=1;s+=2){
   V off=side*s;
   V chair=AtPaving(p+off*.866f+f*(s*.128f),.051f);
   m.Box(0,c,chair+V.up*.464f,new V(.534f,.076f,.51f),q);
   m.Box(0,c,chair+V.up*.87f+off*.243f,new V(.079f,.193f,.51f),q);
   for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2){
    V leg=chair+off*(j*.214f)+f*(k*.213f);
    trim.Beam(alloy,0x404346,leg-V.up*.104f,leg+V.up*(j==1?.911f:.445f),.037f,.04f);
   }
   trim.Box(0,0xF2EFDA,p+V.up*.833f+off*.31f,new V(.105f,.131f,.097f),q);
  }
#endif
 }
 void Courtyards(){
  foreach(var a in estates){
   int seed=StableLot(a.p,33);
   V f=a.face,side=V.Cross(V.up,f);
   V entry=a.p+f*(a.depth*.5f);
   bool home=a.kind==Form.Cottage||a.kind==Form.Chalet;
   bool yard=a.kind==Form.Hangar||a.kind==Form.Loft;
   float radius=a.width*.5f-.773f;
   float depth=Clamp(Clearance(entry)-(UrbanRoad(entry.x,entry.z)>.5f?2.93f:.83f),1.4f,yard?24:home?16:12.4f);
   float w=home?2.377f:yard?a.width-.71f:a.sign>=0||a.kind==Form.Sky||a.kind==Form.Marble?a.width-.69f:3.25f;
   while(depth>1&&Min(Clearance(entry+f*depth+side*(w*.5f)),Clearance(entry+f*depth-side*(w*.5f)))<.693f)depth-=.912f;
   if(depth>.89f)Driveway(entry,entry+f*depth,w,yard?parkFloor:streetTile,home?0xD9C6AF:0xDFD9CF);
   if(yard)continue;
   if(home&&depth>4.16f){
    gardens++;
    V gate=entry+f*(depth-1.037f);
    for(int s=-1;s<=1;s+=2){
     V edge=gate+side*(radius*s);
     Fence(gate+side*s*1.62f,edge,seed%3,.917f+(seed%6)*.081f);
     Fence(edge-f*.885f,entry+side*(radius*s)+f*1.61f,seed%3,1.173f);
     for(int k=0;k<3;k++){
      V bush=gate+side*s*(2.51f+k*.751f)-f*1.14f;
      if(Vacant(bush,.721f))Sow(new Plant(AtPaving(bush,-.043f),12,.82f,1.21f,seed%247+k*139));
     }
     V tree=gate+side*(radius*.73f*s)-f*(depth*.432f);
     if((seed+s)%3!=0&&Vacant(tree,1.764f))Canopy(AtPaving(tree,-.113f),5.514f+seed%4,seed%357,2);
    }
    continue;
   }
   if(a.sign<0&&a.kind!=Form.Sky&&a.kind!=Form.Marble)continue;
   bool bar=a.sign==0||a.sign==1||a.sign==2||a.sign==11||a.sign==16||a.sign==17;
   for(int s=-1;s<=1;s+=2){
    V edge=entry+side*s*(radius-1.783f);
    float reach=Min(3.354f,depth-.422f);
    if(bar&&depth>2.911f){
     Bistro(edge+f*reach,f,seed);
     if(radius>7.67f)Bistro(edge+f*reach-side*(s*3.465f),f,seed);
    }else if(reach>1.71f)FlowerBed(edge+f*reach,f,2.91f,seed);
   }
  }
  Debug.Log($"GARDENS yards={gardens} fences={wallsBuilt} tables={terraces}");
 }
}
