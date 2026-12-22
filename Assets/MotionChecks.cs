#if RR_VERIFY || RR_BOT
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 void CheckMotion(){
  int saved=active,graphics=quality;int joins=0;
  float maximum=0;
  for(active=1;active<meets.Length;active++){
   var route=Current;
   for(int i=1;i<route.path.Length-1;i++){
    float at=route.distance[i];
    foreach(int side in new[]{-1,1}){
     V a=EventPoint(at-.001f,side*2.2f,out _,true);
     V b=EventPoint(at+.001f,side*2.2f,out _,true);
     maximum=Max(maximum,V.Distance(a,b));joins++;
    }
   }
  }
  active=saved;
  Debug.Log($"KNOT_PASS joins={joins} gapMM={maximum*1000:F3}");
  Ensure(maximum<.007f,"continuous racing line "+maximum);
  float slipAngle=0,yawRate=0;
  int runs=0;
  foreach(int hz in new[]{30,60,120})foreach(bool civil in new[]{true,false})foreach(bool queue in new[]{true,false}){
   EmptyStreet();
   // Release the opposing queue at the beginning of the green phase.
   if(queue)cityClock=10;
   Vehicle block=queue?TestDriver(494,true,0,-1):null;
   var b=TestDriver(462,civil,civil?14:18);
   float health=b.hp;
   V Face()=>Flat(b.body.rotation*Q.Inverse(b.correction)*V.forward).normalized;
   float min=testLane,steered=0;
   for(int j=0;j<hz*(queue?14:7);j++){
    if(queue&&j==hz*6){
     Ensure(b.roadSpeed<.1f&&Abs(b.offset-testLane)<.1f,"wait then pull away");
     RemoveAt(commuters,commuters.IndexOf(block));
    }
    V p=b.position,dir=Face();
    TrafficFixtureStep(1f/hz);
    V delta=Flat(b.position-p);V heading=Face();
    min=Min(min,b.offset);
    if(delta.sqrMagnitude>.0001f)slipAngle=Max(slipAngle,V.Angle(delta,heading));
    yawRate=Max(yawRate,V.Angle(dir,heading)*hz);
    steered=Max(steered,Abs(b.wheelSteer));
    Ensure(delta.sqrMagnitude<.000001f||V.Dot(delta,dir)>.55f*delta.magnitude,"no sideways step "+hz+" "+civil+" "+queue+" "+j+" "+delta);
    Ensure(b.hp==health&&damage==0,"contact during pass");
   }
   Ensure(min<-.55f&&b.offset>2.5f&&b.position.x>517&&steered>1,"complete manoeuvre "+hz+" "+civil+" "+queue+" "+b.position+" "+min+" "+b.offset);
   runs++;
  }
  int bends=0;
  foreach(bool civil in new[]{true,false})foreach(int sign in new[]{-1,1}){
   EmptyStreet();PutCar(XZ(358,-testLane),V.right);
   var b=TestDriver(450,civil,civil?14:18);
   for(int seed=0;seed<90;seed++){
    b.itinerary=7919*seed+123;ChooseTurn(b);
    if(b.junction.route!=1&&b.turnDistance<90&&b.junction.sign==sign)break;
   }
   Ensure(b.junction.sign==sign&&b.turnDistance<90,"intersection setup");
   for(int j=0;j<800&&b.turnCount==0;j++){
    V p=b.position,dir=Flat(b.body.rotation*Q.Inverse(b.correction)*V.forward);
    TrafficFixtureStep(.02f);
    V delta=Flat(b.position-p),heading=Flat(b.body.rotation*Q.Inverse(b.correction)*V.forward);
    if(delta.sqrMagnitude>.0001f)slipAngle=Max(slipAngle,V.Angle(delta,heading));
    yawRate=Max(yawRate,V.Angle(dir,heading)*50);
   }
   Ensure(b.turnCount==1&&b.roam!=1,"turn completes "+civil+" "+sign+" "+b.position);bends++;
  }
  Debug.Log($"SMOOTH_PASS turns={bends} tests={runs} maxSlip={slipAngle:F3} maxDegPerSec={yawRate:F2}");
  Ensure(slipAngle<4&&yawRate<90,"consistent heading in lane changes");
  Record("steering_pass",$"cases={runs} turns={bends} slipDeg={slipAngle:F3} rate={yawRate:F2}");
  EmptyStreet();
  var eye=cam.transform;V origin=eye.position;Q orientation=eye.rotation;
  var test=TestDriver(450);
  const float dt=1f/60;
  for(quality=0;quality<=2;quality++){
   eye.SetPositionAndRotation(test.position+V.right*1350,Q.LookRotation(V.right));
   test.skipped=0;
   Ensure(TrafficDelta(test,150*150,dt)==dt,"near update");
   int ticks=0;
   for(int j=0;j<60;j++)if(TrafficDelta(test,1350*1350,dt)>0)ticks++;
   Ensure(ticks==(quality==0?12:quality==1?20:60),"background frequency "+ticks);
   test.skipped=.031f;test.inEvent=true;
   Ensure(TrafficDelta(test,1350*1350,dt)==dt,"race always updates");test.inEvent=false;
#if RR_VERIFY
   eye.rotation=Q.LookRotation(V.left);test.skipped=.031f;
   Ensure(InTrafficView(test.position),"in camera");
   for(int j=0;j<60;j++)Ensure(TrafficDelta(test,1350*1350,dt)==dt,"on screen every frame");
#endif
   Debug.Log($"BOT_MOTION preset={quality} backgroundTicks={ticks}/60");
  }
  eye.SetPositionAndRotation(origin,orientation);quality=graphics;
  EmptyStreet();ResetAt(80);
 }
}
#endif
