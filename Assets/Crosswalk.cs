using UnityEngine;
using static UnityEngine.Mathf;
using Q=UnityEngine.Quaternion;
using V=UnityEngine.Vector3;
public partial class Rivals {
 double cityClock;
 int signals,signalHeads;
 double TrafficTime=>online&&playback.ready?playback.cursor:cityClock;
 static int SignalCode(Junction g,int approach)=>g==null||g.phase==0?0:approach>=16&&approach<=22?-g.phase:g.phase;
 bool RedLight(Vehicle b)=>b.civil&&!b.inEvent&&b.gate!=null&&b.gate.phase!=0&&
  RRCrossing.Wait(SignalCode(b.gate,b.roam),TrafficTime,b.toGate-b.stopLine,b.roadSpeed,b.admitted);
#if !RR_BOT
 Mesh signalGlass;
 void Lantern(Transform post,int code){
  if(!signalGlass){
   var glass=new Fabric();
   glass.Plane(24,0xffffff,new V(0,3.806f,.201f),V.left*.445f,V.up*1.361f,1,1,1);
   signalGlass=glass.Finish("Triplex lens");
  }
  var panel=new GameObject("Light phase",typeof(MeshFilter),typeof(MeshRenderer));panel.layer=9;
  panel.transform.SetParent(post,false);
  panel.GetComponent<MeshFilter>().sharedMesh=signalGlass;
  var lens=panel.GetComponent<MeshRenderer>();
  lens.sharedMaterial=facadePaint;lens.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  var ink=new MaterialPropertyBlock();
  ink.SetFloat("_BikeSignal",code);
  lens.SetPropertyBlock(ink);
 }
#endif
 void TrafficLights(){
  // Synchronized green waves on the main boulevard, the spine to the
  // harbour and two collector streets. Side streets retain priority rules.
  V[] foot=new V[4];
  foreach(var g in junctions){
   V at=g.center;
   int ix=RoundToInt((at.x-300)/110),iz=RoundToInt(at.z/98);
   if(ix<0||ix>6||Abs(iz)>4)continue;
   if((at-XZ(300+ix*110,iz*98)).sqrMagnitude>.41f)continue;
   if(!(iz==0||ix==3||((ix==1||ix==5)&&Abs(iz)<=2)))continue;
   bool clear=true;
   float horizontal=iz==0?7f:4.9f,vertical=ix==3?6:4.9f;
   for(int j=0;j<4&&clear;j++){
    bool east=j%2==0;
    V f=(east?V.right:V.forward)*(j>=2?-1:1);
    V edge=V.Cross(V.up,f)*(east?horizontal:vertical);
    bool good=false;
    for(int s=0;s<6&&!good;s++){
     V p=at-f*((east?vertical:horizontal)+5.85f+s%3*.858f)+edge+V.Cross(V.up,f)*(1.19f+s/3*.95f);
     if(Vacant(p,.692f,.274f)){foot[j]=AtPaving(p,-.076f);good=true;}
    }
    clear=good;
   }
   if(!clear)continue;
   g.phase=1+((8*ix+5*iz+32)%16);
   signals++;
   for(int j=0;j<4;j++){
    V f=(j%2==0?V.right:V.forward)*(j>=2?-1:1);
    int id=barriers.Count;
    PlaceProp("trafficlamp",foot[j],-f,.193f);
    if(barriers.Count==id)continue;
    signalHeads++;
#if !RR_BOT
    Lantern(loose[id].t,g.phase*(j%2==0?1:-1));
#endif
   }
  }
  Debug.Log($"SIGNALS crossings={signals} heads={signalHeads}");
 }
}
