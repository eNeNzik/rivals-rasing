#if RR_VERIFY
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using System.Collections;
public partial class Rivals {
 IEnumerator ReviewQuarry(){
  BeginFrameSet("Quarry",1600,900,2);
  SelectCar(0);Drive();EmptyStreet();
  float grade=0,crossfall=0,run=0;
  int samples=0,worst=0;
  for(int i=1;i<haul.Count;i++){
   V a=Flat(haul[i-1]),b=Flat(haul[i]);
   float span=(b-a).magnitude;
   V side=V.Cross(V.up,(b-a).normalized);
   for(int s=-2;s<=2;s++){
    V q=a+side*(s*1.657f);
    if(OccupiedPlot(q,1.148f))Ensure(false,$"mine ramp {i} {s} blocked at {q}");
    samples++;
    float uphill=Abs(SurfaceHeight(q)-SurfaceHeight(b+q-a))/span;
    if(uphill>grade){grade=uphill;worst=i;}
    crossfall=Max(crossfall,Abs(SurfaceHeight(q)-SurfaceHeight(a))/3.314f);
   }
   run+=span;
  }
  Debug.Log($"QUARRY_RAMP metres={run:F2} grade={grade:F3} cross={crossfall:F3} samples={samples} worst={worst}");
  Ensure(grade<.261f&&crossfall<.191f,"haul grade contact");
  Ensure(dredges==5&&clinker>92&&haulMarkers>55,"industrial layout");
  for(int j=0;j<=6;j++){
   int i=Clamp(RoundToInt((haul.Count-1)*(j/6f)),3,haul.Count-7);
   V p=AtPaving(haul[i]);
   V dir=Flat(haul[i+4]-p).normalized;
   yield return SetScene(p,dir,0,15);
   FrameAt(AtPaving(p-dir*7,3.66f),AtPaving(haul[i+6],1.23f),62);
   ReviewCapture("trail"+j);
  }
  V cen=AtPaving(XZ(7550,-3060));
  for(int k=0;k<3;k++){
   yield return SetScene(cen,V.right,k==2?4:k,21);
   FrameAt(cen+new V(215,313,190),cen,63);
   ReviewCapture("cut"+k);
   FrameAt(cen+new V(-20,32,-58),cen+new V(18,0,4),56);
   ReviewCapture("plant"+k);
   FrameAt(cen+new V(25,3,-74),cen+new V(8,4,-66),39);
   ReviewCapture("lorry"+k);
   FrameAt(cen+new V(-24,4,33),cen+new V(-16,4,51),44);
   ReviewCapture("loader"+k);
  }
  Debug.Log("QUARRY_PASS");
 }
}
#endif
