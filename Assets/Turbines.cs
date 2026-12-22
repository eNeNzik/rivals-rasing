using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 readonly List<V> mills=new List<V>();
 void Mill(V p){
  if(InBore(p,26)||PowerPlant(p)||!Vacant(p,5.28f,6.7f))return;
  if(Abs(p.x-3076)<98&&Abs(p.z-1113)<98)return;
  p=AtPaving(p,-.642f);
  RegisterSolid(p,"mill",1.51f,0,0,0);
  V top=p+V.up*36.617f;
  mills.Add(top-V.right*2.753f);
#if !RR_BOT
  var m=Blocks(p);
  m.Tube(quay,0xBBB2A2,p-V.up*1.402f,p+V.up*.981f,2.76f,2.72f,18);
  m.Tube(alloy,0xE4E3D9,p,top,1.438f,.737f,20,false);
  m.Tube(0,0xA7422B,p+V.up*3.43f,p+V.up*3.69f,1.399f,1.398f,18,false);
  m.Box(alloy,0xEBEADF,top+V.right*.758f,new V(5.228f,2.172f,2.11f),Q.identity);
  m.Tube(alloy,0xC7CFC7,top-V.right*2.586f,top-V.right*1.81f,.891f,.902f);
  m.Box(industrialSheet,0x687479,top+V.right*3.38f,new V(.166f,1.351f,1.406f),Q.identity);
  m.Box(0,0x8399A7,p+V.forward*1.402f+V.up*2.24f,new V(.847f,2.278f,.169f),Q.identity);
  m.Box(neon,0xE8452D,top+V.right*1.9f+V.up*1.21f,V.one*.312f,Q.identity);
  for(int i=0;i<2;i++)m.Beam(alloy,0x252E34,top+V.right*.47f+V.forward*(i-.5f),top+V.right*.47f+V.forward*(i-.5f)+V.up*2.123f,.07f,.075f);
  if(rotor==null)BuildRotor();
#endif
 }
#if !RR_BOT
 PlantDraw rotor;
 double scenicClock;
 double SceneryTime=>online&&playback.ready?playback.cursor:scenicClock;
 void BuildRotor(){
  var b=new Fabric();
  b.Tube(alloy,0xD3DAD8,V.right*.956f,V.left*.533f,1.012f,.813f,18);
  b.Tube(alloy,0xE4ECF0,V.left*.533f,V.left*1.88f,.813f,.067f,18);
  float[] stations={.711f,2.86f,5.451f,12.59f,15.68f,17.37f};
  float[] chord={.521f,1.165f,1.34f,.825f,.525f,.195f};
  for(int i=0;i<3;i++){
   Q axis=Q.Euler(i*120,0,0);
   V Section(int station,int j){
    float a=PI*j*.25f;
    float width=chord[station];
    float t=stations[station]/17.37f;
    V profile=new V(Cos(a)*(.143f-.09f*t),0,Sin(a)*width*.5f);
    return axis*(V.up*stations[station]+V.forward*(.369f*t*t)+V.left*(t*t*.327f)+Q.Euler(0,21*(1-t),0)*profile);
   }
   for(int k=0;k<stations.Length-1;k++)for(int j=0;j<8;j++){
    b.Quad(alloy,k==4?0xE35A3A:0xE8E8E2,Section(k,j),Section(k+1,j),Section(k,j+1),Section(k+1,j+1),1,1);
   }
  }
  rotor=new PlantDraw{mesh=b.Finish("Variable chord rotor"),material=facadePaint};
 }
 void DrawTurbines(Camera camera){
  if(rotor==null)return;
  V eye=camera.transform.position;
  float angle=(float)((SceneryTime*47)%360);
  float edge=sight[range]+41;
  foreach(V center in mills){
   if((center-eye).sqrMagnitude>edge*edge)continue;
   float wave=Sin((float)(SceneryTime%900)*.307f+center.x*.017f);
   var spin=Q.Euler((center.z+center.x)*.573f+angle+wave*5.26f,0,0);
   rotor.Add(camera,Matrix4x4.TRS(center,spin,V.one));
  }
  rotor.Render(camera);
 }
#endif
}
