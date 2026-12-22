using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using R=UnityEngine.Random;
public partial class Rivals {
 struct Development{
  public V p,face;
  public float width,depth,top;
  public int id,sign;
  public Form kind;
 }
 readonly List<Development> estates=new List<Development>(1536);

 // Check the footprint rather than a bounding circle which kept empty
 // lots beside the short end walls of large shops. No storefront can
 // obstruct traffic, bury a fuel pump or cover an access to a garage.
 bool SurveyPlot(V at,Q q,float w,float d,float setback,out float floor){
  V x=q*V.right,z=q*V.forward;
  float lo=9999,hi=-9999,limit=.133f;
  floor=0;
  if(Reserved(at)||Clearance(at)<Min(w,d)*.5f+setback||WaterMargin(at,1.3f))return false;
  if(InBore(at,Max(w,d)*.83f))return false;
  float a=w*.5f,b=d*.5f;
  int nx=CeilToInt(w/4.8f),nz=CeilToInt(d/4.8f);
  for(int i=0;i<=nx;i++)for(int j=0;j<=nz;j++){
   bool rim=i==0||i==nx||j==0||j==nz;
   V p=at+x*(w*i/nx-a)+z*(d*j/nz-b);
   if(OccupiedPlot(p,2.65f))return false;
   if(!rim)continue;
   if(Reserved(p)||WaterMargin(p,1.2f)||Clearance(p)<setback+limit)return false;
   float y=Height(p.x,p.z);lo=Min(lo,y);hi=Max(hi,y);
   if(hi-lo>3.65f)return false;
  }
  V door=at+z*(b+.937f);
  floor=Clamp(Height(door.x,door.z)+.016f,hi-1.53f,lo+2.81f);
  return Abs(floor-Height(door.x,door.z))<.936f;
 }
 bool Premises(V at,float width,float depth,int floors,float yaw,Form style,int brand=-1,int variation=-1){
  Q face=Q.Euler(0,yaw,0);
  if(!SurveyPlot(at,face,width,depth,2.96f,out float y))return false;
  at.y=y;
  int seed=StableLot(at),alt=variation>=0?variation:seed%3;
  var design=new BlockFace(style,Max(1,floors),alt);
  int id=barriers.Count;
  V f=face*V.forward;
  RegisterSolid(at+f*.181f,design.Works?"warehouse":"house",width*.5f+.172f,depth*.5f+.372f,yaw,0);
  if(brand<0&&design.Commerce)brand=style switch{
   Form.Market=>8+seed%3, Form.Inn=>16+seed%2,Form.Expo=>18+seed%3,_=>seed%16
  };
  estates.Add(new Development{p=at,width=width,depth=depth,face=f,id=id,kind=style,sign=brand,top=design.Height});
#if !RR_BOT
  design.window=design.Office||style==Form.Inn||brand==7||brand==13?2:
    brand==0||brand==1||brand==2||brand==11||brand==27?1:
    brand==4||brand==14||brand==6?3:0;
  PlaceHouse(at,face,width,depth,design);
  if(design.Commerce||design.Office){
   V portico=at+f*(depth*.5f+1.343f);
   float rise=design.Office?2.88f:2.68f;
   RegisterLight(-1,portico+V.up*rise,portico+f*1.91f,!design.Office,true);
  }
  if(brand>=0&&brand<64){
   float sw=Min(7.51f,width*.46f),sh=sw*.219f;
   bool works=design.Works;
   float level=works?5.717f:design.Office&&floors>4?design.Height-2.62f:
    design.style==Form.Market?design.Height-.815f:design.Bay+.771f;
   if(design.style==Form.Inn&&floors>4)level=design.Height-1.598f;
   if(design.Office)sw=Min(width*.746f,14.62f);
   if(works)sw=Min(width*.495f,9f);
   sh=sw*.221f;
   V p=at+f*(depth*.5f+.562f)+V.up*level;
   var builder=Blocks(at);
   builder.Box(alloy,0x343944,p-f*.118f,new V(sw+.23f,sh+.18f,.219f),face);
   StreetSign(p+f*.046f,face,brand,sw,sh,true);
   if(!design.Office&&!works&&style!=Form.Market){
    V blade=at+face*new V(width*.413f,3.97f,depth*.5f+1.49f);
    V side=face*V.right;
    builder.Beam(alloy,0x242E34,blade-f*1.51f+V.up*.48f,blade+f*1.38f+V.up*.48f,.065f,.097f);
    builder.Box(alloy,0x1B292A,blade,new V(.142f,.752f,2.52f),face);
    for(int s=-1;s<=1;s+=2)StreetSign(blade+side*(.088f*s),face*Q.Euler(0,90*s,0),brand,2.41f,.627f,true);
   }
  }
#endif
  return true;
 }
 void House(V at,float w,float depth,int floors,float yaw){
  int roll=StableLot(at,34);
  Form theme=InTown(at)?(floors>=6?Form.Sky:floors==2?Form.Cottage:roll%4==0?Form.Inn:roll%3==1?Form.Arcade:Form.Balcony):Form.Chalet;
  Premises(at,w,depth,floors,yaw,theme);
 }
 void Warehouse(V p,float yaw)=>Premises(p,28,20,2,yaw,Form.Hangar,19+StableLot(p)%3);
 void Capital(){
  // Via Centrale is an east-west transit spine. At its heart, hotels
  // face the square and offices rise in a contiguous group behind them.
  for(int ix=-1;ix<9;ix++)for(int iz=-5;iz<5;iz++){
   V origin=XZ(300+ix*110,iz*98);
   V center=origin+XZ(55,49);
   int tag=StableLot(center,72);
   bool business=ix>=2&&ix<=4&&iz>=-2&&iz<=1;
   bool garden=ix<0||ix>=6||iz==-5||iz==4;
   bool central=iz==0||iz==-1;
   if((ix==2&&iz==-1)||(ix==0&&iz==1)||(ix==5&&iz==2)||(ix==4&&iz==-4)||(ix==7&&iz==-2)){
    ReserveSquare(center,66,58,tag);continue;
   }
   if(ix==4&&iz==2||ix==0&&iz==-3||ix==6&&iz==1||ix==8&&iz==-3){
    Premises(center+XZ(-21,0),31,23,2,0,Form.Market,8+(ix+iz+8)%3);
    ReserveParking(center+XZ(19,1),32,54,0);continue;
   }
   for(int side=-1;side<=1;side+=2){
    float yaw=side>0?0:180;
    bool highStreet=iz==0&&side<0||iz==-1&&side>0;
    int count=business?3:garden?3:4;
    for(int k=0;k<count;k++){
     int f=(tag/17+k+iz*iz+6+side)%12;
     float x=(k-.5f*(count-1))*(business?29:garden?28:21);
     float depth=business?19.2f:garden?12.58f:15.4f;
     float w=business?22.6f:garden?15.1f:17.25f;
     float setback=highStreet?13:garden?18:12.58f;
     V point=center+XZ(x,side*(49-setback-.5f*depth));
     int floors=garden?1+f%2:3+f%3;
     Form type=garden?(f%3==0?Form.Chalet:Form.Cottage):
      f%5==0?Form.Inn:f<5?Form.Arcade:f<8?Form.Balcony:Form.LoftGarden;
     int logo=-1;
     if(business){
      floors=highStreet?6+f%4:8+f%8;
      type=highStreet?f%4==0?Form.Inn:Form.Marble:f%3==0?Form.Expo:Form.Sky;
      if(ix==3&&iz==0&&k==1&&side>0){floors=22;type=Form.Sky;}
      if(f%3==1||k==1)logo=16+f%6;
     }else if(highStreet||ix==1&&Abs(iz)<3){
      type=f%3==0?Form.Inn:Form.Arcade;floors=3+f%3;
      logo=f%3==0?16+f%2:(k+ix*5+iz*3+19)%16;
     }else if(central&&ix>6){
      type=Form.LoftGarden;floors=3;
     }
     if(!Premises(point,w+.311f*(f%3),depth,floors,yaw,type,logo)){
      if(!Premises(point,12.73f,10.9f,Min(4,floors),yaw,garden?Form.Cottage:Form.Balcony))continue;
     }
    }
   }
   for(int s=-1;s<=1;s+=2)for(int j=-1;j<=1;j++){
    V p=center+XZ(j*26+7,s*39.11f);
    if(Clearance(p)>4&&!OccupiedPlot(p,2.33f))Tree(p,8+tag%4,true);
   }
  }
 }
}
