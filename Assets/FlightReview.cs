#if RR_VERIFY
using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections;
using V=UnityEngine.Vector3;

public partial class Rivals {
 IEnumerator ReviewFlight(){
  BeginFrameSet("Airfield",1600,900,2);
  owned|=1<<9;
  SelectCar(9);Drive();EmptyStreet();
  int samples=0;
  for(int i=-1;i<=1;i++){
   float ground=SurfaceHeight(XZ(4775,970));
   for(int j=0;j<=1900;j++){
    V p=XZ(4300+j*.5f,970+i*13.78f);
    Ensure(!OccupiedPlot(p,1.26f)&&!LooseRoad(p),"runway clear "+p);
    Ensure(Abs(SurfaceHeight(p)-ground)<.115f,"runway level "+p);
    samples++;
   }
  }
  foreach(var plan in registeredPlanes){
   Ensure(OccupiedPlot(plan.at,.973f),"fuselage contact");
   for(int s=-1;s<=1;s+=2){
    foreach(V point in new[]{new V(s*1.653f,0,-.61f),new V(s*3.582f,0,3.725f)})
     Ensure(OccupiedPlot(plan.at+plan.q*point*plan.size,.093f),"wing contact");
    Ensure(!OccupiedPlot(plan.at+plan.q*new V(s*7,0,0)*plan.size,1.09f),"wing clearance");
   }
  }
  for(int i=0;i<3;i++){
   float low=9999,lowest=0;
   for(int j=0;j<2300;j++){
    V p=FlightAt(j/2300f,i);
    float clearance=p.y-SurfaceHeight(p);
    if(clearance<low){low=clearance;lowest=j/2300f;}
   }
   Debug.Log($"AIR_clearance {i} floor {low:F1} phase {lowest:F3}");
   Ensure(low>10,"minimum overflight "+low);
  }
  yield return SetScene(XZ(4314,970),V.right,0,31);
  FrameAt(AirPt(4148,964,147),AirPt(4540,1053),58);
  ReviewCapture("layout");
  yield return SetScene(XZ(4611,1168),V.left,0,31);
  FrameAt(AirPt(4583,1209,6),AirPt(4630,1142,6),57);
  ReviewCapture("departures");
  FrameAt(AirPt(4582,1176,1.7f),AirPt(4607,1141,6.2f),63);
  ReviewCapture("door");
  yield return SetScene(XZ(4745,1117),V.left,1,14);
  FrameAt(AirPt(4802,1058,24),AirPt(4739,1143,17),48);
  ReviewCapture("tower");
  yield return SetScene(XZ(4874,1071),V.right,0,23);
  FrameAt(AirPt(4844,1071,4),AirPt(4865,1087,2),46);
  ReviewCapture("park");
  FrameAt(AirPt(4857,1077,2),AirPt(4867,1087,2),56);
  ReviewCapture("wing");
  FrameAt(AirPt(4922,1055,9),AirPt(4955,1146,3),49);
  ReviewCapture("hangar");
  for(int k=0;k<4;k++){
   int day=k==0?0:k==1?1:k==2?3:4;
   yield return SetScene(XZ(4404,970),V.right,day,24);
   scenicClock=0;
   FrameAt(AirPt(4315,970,5.32f),AirPt(4460,971,1.2f),46);
   ReviewCapture("run"+k);
   FrameAt(AirPt(4403,1053,65),AirPt(4596,1149,6),58);
   ReviewCapture("hall"+k);
   yield return SetScene(XZ(4758,960),V.right,day,8);
   scenicClock=0;
   FrameAt(AirPt(4790,947,17.1f),AirPt(4775,970,17),54);
   ReviewCapture("pass"+k);
   FrameAt(AirPt(4876,967,2),AirPt(4770,969,13),37);
   ReviewCapture("glide"+k);
  }
  Debug.Log($"FLIGHT_PASS samples={samples} parked={registeredPlanes.Count}");
 }
}
#endif
