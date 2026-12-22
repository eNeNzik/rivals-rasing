#if RR_VERIFY
using System.Collections;
using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Rivals{
 IEnumerator ReviewByways(){
  BeginFrameSet("Scenic",1600,900,2);
  SelectCar(1);Drive();EmptyStreet();
  int tries=0,railCheck=0;
  for(int i=0;i<guardedBends.Count;i++){
   var run=guardedBends[i];
   for(int n=run.first;n<run.end;n++){
    var piece=barriers[n];
    for(int j=-4;j<=4;j++){
     V p=piece.p+piece.forward*(j*piece.h*.25f);
     Ensure(Clearance(p)>1.012f&&!Decked(p,.81f),"edge across road or driveway "+i+" "+p);
     railCheck++;
    }
   }
  }
  Debug.Log($"RAIL_PASS samples={railCheck} bends={guardedBends.Count}");
  Ensure(guardedMetres>4350&&guideBoards.Count>70,"protection and direction coverage");
  int taken=0;
  for(int i=0;i<guideBoards.Count;i++){
   var g=guideBoards[i];
   Ensure(Clearance(g.center)<0&&!OccupiedPlot(g.center,2.47f)&&routes[g.road].choices.Exists(t=>t.route==g.exit),"sign route "+g.caption);
   if(i%Max(1,guideBoards.Count/11)!=0)continue;
   V view=g.center-g.dir*22.4f+V.Cross(V.up,g.dir)*3;
   yield return SetScene(view,g.dir,i%3==1?3:0,15);
   FrameAt(AtPaving(view,2.148f),g.center+V.up*4.9f,46);
   ReviewCapture("board"+(taken++));
  }
  for(int i=0;i<guardedBends.Count;i+=Max(1,guardedBends.Count/12)){
   var run=guardedBends[i];
   var edge=barriers[(run.first+run.end)/2];
   V forward=edge.forward,side=edge.right;
   if(Clearance(edge.p+side*6)>0)side=-side;
   V p=edge.p+side*4.938f;
   yield return SetScene(p,forward,i%4==1?1:0,13);
   FrameAt(AtPaving(p-forward*7,2.159f),AtPaving(p+forward*6,1.468f),54);
   ReviewCapture("corridor"+i);
  }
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
    V label=AtPaving(b.Plan(10.56f,15.47f),1.847f);
    FrameAt(label-b.inland*4.836f+V.up*.297f+b.along*.836f,label,40);
    ReviewCapture("altitude"+id);
   }
  }
  Ensure(balconies.Count>=14,"rest area coverage");
  Debug.Log($"BALCONY_PASS views={balconies.Count} samples={tries}");
 }
}
#endif