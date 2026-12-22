#if RR_VERIFY
using System.Collections;
using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Rivals{
 IEnumerator ReviewByways(){
  BeginFrameSet("Scenic",1600,900,2);
  SelectCar(2);Drive();EmptyStreet();
  int tries=0;
  for(int id=0;id<balconies.Count;id++){
   var b=balconies[id];
   for(int i=-12;i<=12;i+=2){
    float last=0;
    for(int j=0;j<=26;j++){
     V p=b.Plan(i,j*.53f);
     if(i==0||j<12||Abs(i)<9){
      Ensure(!OccupiedPlot(p,1.092f),"lay-by obstruction "+b.name+" "+p);
      Ensure(!LooseRoad(p),"parking contact "+b.name+" "+p);
      tries++;
     }
     float y=SurfaceHeight(p);
     if(j>0)Ensure(Abs(y-last)<.23f,"parking slope "+b.name+" "+p);
     last=y;
    }
   }
   yield return SetScene(b.Plan(-1.662f,9.31f),b.inland,id%5==4?1:0,12);
   V car=loc;
   FrameAt(car+b.along*6.39f-b.inland*7.12f+V.up*3.387f,car+V.up*1.169f+b.inland*3.73f,57);
   ReviewCapture("view"+id);
   FrameAt(car-b.along*19.486f+b.inland*20.17f+V.up*13,car,53);
   ReviewCapture("entry"+id);
   if(id%4==0){
    V label=AtPaving(b.Plan(10.56f,14.768f),1.847f);
    FrameAt(label-b.inland*4.836f+V.up*.297f+b.along*.836f,label,40);
    ReviewCapture("altitude"+id);
   }
  }
  Ensure(balconies.Count>=14,"rest area coverage");
  Debug.Log($"BALCONY_PASS views={balconies.Count} samples={tries}");
 }
}
#endif