#if RR_VERIFY
using UnityEngine;
using System.Collections;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Rivals{
 IEnumerator ReviewStreets(){
  BeginFrameSet("Streets",1600,900,2);
  SelectCar(1);Drive();EmptyStreet();
  Ensure(signals>=9&&signalHeads==4*signals,"intersection signals");
  int conflict=0,yellow=0;
  for(int k=0;k<160;k++){
   if(RRCrossing.Phase(7,k*.1)==0&&RRCrossing.Phase(-7,k*.1)==0)conflict++;
   if(RRCrossing.Phase(7,k*.1)==1)yellow++;
  }
  Ensure(conflict==0&&yellow>=12,"green conflict");
  foreach(var j in junctions){
   if(j.phase==0)continue;
   var waiting=new Vehicle{civil=true,roam=1,scanExit=4,gate=j,toGate=29,stopLine=14,roadSpeed=11};
   cityClock=24-(j.phase-1);
   Ensure(RedLight(waiting)&&GateSpeed(waiting,.029f)<15,"crosswalk brake");
   waiting.toGate=14;
   Ensure(GateSpeed(waiting,.02f)==0,"stop line");
   cityClock+=8.1;j.first=waiting;waiting.scanExit=3;waiting.exitBlocked=false;
   Ensure(!RedLight(waiting)&&GateSpeed(waiting,.01f)>21,"green release");
   j.first=null;
  }
  cityClock=0;
  int[] counts=new int[12];
  foreach(var s in estates){
   counts[(int)s.kind]++;
   Ensure(s.id>=0&&s.id<barriers.Count&&barriers[s.id].Separation(Flat(s.p),1.144f).sqrMagnitude>.015f,"no facade contact");
  }
  Debug.Log("FRONTS "+string.Join(" ",counts)+" prototypes="+catalogue.Count);
  Ensure(estates.Count>300,"unfilled city");
  foreach(int light in new[]{0,1,4}){
   int j=0;
   foreach(V pt in new[]{XZ(365,98),XZ(438,0),XZ(630,147),XZ(256,-98),XZ(740,-168),XZ(960,50),XZ(927,294)}){
    V f=j==2||j==4||j==5?V.forward:V.right;
    yield return SetScene(pt,f,light,11);
    ReviewCapture("drive"+j+"-"+light);j++;
   }
   V at=Ground(XZ(620,30));
   FrameAt(at+new V(-282,116,-207),at+V.up*15,64);
   ReviewCapture("skyline"+light);
  }
  Ensure(shelters>14&&speedPosts>135&&powerPoles>47,"transit coverage");
  foreach(int light in new[]{0,1,4}){
   yield return SetScene(stopCheck+stopFront*14,-stopFront,light);
   FrameAt(stopCheck+stopFront*9+V.Cross(V.up,stopFront)*5+V.up*1.79f,stopCheck+V.up*1.391f,35);
   ReviewCapture("bus"+light);
  }
  var sign=barriers.Find(v=>v.kind=="speed"&&(Flat(speedCheck)-v.p).sqrMagnitude<.01f);
  yield return SetScene(speedCheck+sign.forward*16,-sign.forward,0);
  FrameAt(speedCheck+sign.forward*6+V.up*1.39f,speedCheck+V.up*2.206f,28);
  ReviewCapture("limit");
  var node=junctions.Find(a=>a.phase!=0);
  for(int k=0;k<3;k++){
   var pt=node.center-V.right*22-V.forward*5;
   yield return SetScene(pt,V.right,4);
   cityClock=16-(node.phase-1)+(k==0?2:k==1?6.5:10);
   FrameAt(AtPaving(pt,1.638f),AtPaving(pt+V.right*10-V.forward*2,3.23f),40);
   ReviewCapture("lights"+k);
  }
  for(int k=0;k<counts.Length;k++){
   if(counts[k]==0)continue;
   var s=estates.Find(o=>(int)o.kind==k&&Clearance(o.p+o.face*(o.depth*.5f+13))<.1f);
   if(s.width==0)s=estates.Find(o=>(int)o.kind==k);
   V b=s.p+s.face*(s.depth*.5f);
   V p=b+s.face*16;
   yield return SetScene(p,-s.face,0);
   FrameAt(Ground(p+V.Cross(s.face,V.up)*6,2.381f),b+V.up*4,45);
   ReviewCapture("facade"+s.kind);
  }
  foreach(V p in new[]{XZ(355,147),XZ(575,-49),XZ(814,245),XZ(814-40,245),XZ(583,0)}){
   yield return SetScene(p,V.right,1);
   FrameAt(Ground(p+XZ(-24,-38),22),Ground(p),52);
   ReviewCapture("plaza"+(int)p.x);
  }
  Ensure(squares>0&&parkCount>0&&bays>2,"parks and parking");
  Debug.Log("TOWN_PASS");
 }
}
#endif
