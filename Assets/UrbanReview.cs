#if RR_VERIFY
using UnityEngine;
using System.Collections;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Rivals{
 IEnumerator ReviewStreets(){
  BeginFrameSet("Streets",1600,900,2);
  SelectCar(1);Drive();EmptyStreet();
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
