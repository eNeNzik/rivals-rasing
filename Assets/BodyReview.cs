#if RR_VERIFY
using UnityEngine;
using System.Collections;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 IEnumerator ReviewCrash(){
  BeginFrameSet("Crash",1600,900,4);
  owned=(1<<Fleet.Length)-1;
  float DistanceFromStock(Mesh shell,V[] stock,bool requireFinite=true){
   V[] data=shell.vertices;float max=0;
   for(int i=0;i<stock.Length;i++){
    float d=(data[i]-stock[i]).magnitude;
    if(requireFinite)Ensure(float.IsFinite(d),"non-finite dent");
    max=Max(max,d);
   }
   return max;
  }
  for(int i=0;i<Fleet.Length;i++){
   SelectCar(i);yield return null;
   string id=Fleet[i].asset;
   var skin=car.rig.panels;
   Ensure(skin.transform.localPosition.sqrMagnitude<1e-10f&&
    (skin.transform.localScale-V.one).sqrMagnitude<1e-8f&&Q.Angle(skin.transform.localRotation,Q.identity)<.05f,"shell frame "+id);
   CheckPlateMount();
   Dent(car,ref panel,ref undamaged,V.back,V.forward,CarSpec.axle,.175f,.11f);
   float soft=DistanceFromStock(panel,undamaged);
   if(i==0){FrameAt(new V(-4.15f,1.46f,5.35f),V.up*.56f,31);ReviewCapture(id+"-tap");}
   Repair();
   Dent(car,ref panel,ref undamaged,V.back,V.forward,CarSpec.axle,.97f,.78f);
   float hard=DistanceFromStock(panel,undamaged);
   Ensure(hard>=soft*1.91f&&soft>.02f&&hard<.625f,"force response "+id+" "+soft+"/"+hard);
   int untouched=0;
   V[] data=panel.vertices;
   for(int j=0;j<data.Length;j++)if(undamaged[j].z<-CarSpec.axle){
    Ensure((data[j]-undamaged[j]).sqrMagnitude<1e-8f,"opposite end "+id);untouched++;
   }
   Ensure(untouched>270,"tail sample size");
   if(i==0||i==11||i==10){
    FrameAt(new V(-4.15f,1.46f,5.35f),V.up*.56f,31);ReviewCapture(id+"-hard");
   }
   Repair();
   var mirror=car.rig.mounts[0];
   Dent(car,ref panel,ref undamaged,V.right,V.forward,mirror.seat.z,1,.835f);
   Ensure(mirror.loose&&!mirror.part.gameObject.activeSelf,"side release "+id);
   Repair();
   Ensure(!mirror.loose&&mirror.part.gameObject.activeSelf&&DistanceFromStock(panel,undamaged)<1e-5f,"fitments repair "+id);
   Debug.Log($"RR_CRUSH {id} mild={soft:F4} strong={hard:F4} rigidSamples={untouched}");
  }
  SelectCar(3);Drive();EmptyStreet();
  yield return SetScene(road[1],Forward(1),1);
  Q look=rideRotation;
  V f=look*V.forward;
  V point=loc+look*V.up*.671f;
  car.rig.VisibleDriver(true,false);
  Dent(car,ref panel,ref undamaged,f,f,-CarSpec.axle,.996f,.8f);
  Ensure(car.rig.mounts[2].loose,"wing release "+car.rig.mounts[2].seat+" strain="+car.rig.mounts[2].strain);
  Ensure(fragmentHead>3,"rear debris "+fragmentHead);
  for(int j=0;j<5;j++){
   yield return null;
   if(j==3){
    FrameAt(loc+look*new V(-4.07f,1.8f,-5.61f),point,28);
    ReviewCapture("Civic-break");
   }
  }
  Repair();
  var b=Make(0,2);
  V at=loc+f*10;
  at=Ground(at,.028f);
  b.Show(at,look,0,0);b.detail.ForceLOD(0);b.heading=f;
  b.hp=.15f;HitBot(b,-f,f,23,true);
  Ensure(b.hp<=0&&b.burn==20,"racer ignition");
  for(int t=0;t<=100;t++){
   float dt=t<29?.021f:.306f;
   Burn(b,dt);
   // Advance fast-forwarded emitters by the same accelerated clock during QA.
   foreach(var sys in new[]{flame,ash,sparks}){
    sys.Simulate(dt,false,false,false);
   }
   yield return null;
   if(t==28||t==59||t==100){
    FrameAt(at+look*new V(-4.97f,1.43f,6.41f),at+V.up*1.04f,32);
    ReviewCapture("fire"+t);
   }
  }
  Ensure(b.charred&&b.rig.burn==1&&b.body.gameObject.activeSelf,"ash persistence");
  var replica=Make(11,1);
  replica.Show(at,look,0,0);
  int start=fragmentHead;
  string mark=System.Convert.ToBase64String(new byte[]{255,218,219,122,127,37,190,201});
  RestoreDents(replica,mark);RestoreDents(replica,mark);
  Ensure(fragmentHead==start&&DistanceFromStock(replica.bent,replica.original)>.11f,"replayed crash");
  RestoreDents(replica,null);Ensure(DistanceFromStock(replica.bent,replica.original)<1e-5f,"remote reset");
  foreach(var v in new[]{b,replica}){v.body.gameObject.SetActive(false);Destroy(v.bent);Destroy(v.body.gameObject);}
  Debug.Log("RR_CRASH_PASS plate=24 force=12 panels=12 mirror=12 ignition debris reconnect");
 }
}
#endif