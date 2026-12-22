#if RR_VERIFY
using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections;
using V=UnityEngine.Vector3;
public partial class Rivals{
 IEnumerator ReviewFields(){
  BeginFrameSet("Farms",1600,900,2);
  SelectCar(1);Drive();EmptyStreet();
  int samples=0;
  foreach(var f in rows){
   for(float x=-f.half;x<=f.half;x+=3)for(float z=-f.length;z<=f.length;z+=3){
    V p=f.At(x,z);samples++;
    Ensure(Clearance(p)>1.1f&&!WaterMargin(p,.41f)&&Ploughed(p),"crop separation "+p);
   }
  }
  Debug.Log("CROP_SAMPLES "+samples);
  for(int i=0;i<6;i++){
   var f=rows.Find(p=>p.crop==i&&p.half>36);
   if(f.half<1)f=rows.Find(p=>p.crop==i);
   Ensure(f.half>0,"field missing "+i);
   V mid=f.At(0,0);
   V pt=f.At(-7,-f.length-8);
   yield return SetScene(pt,f.across,0,40);
   FrameAt(AtPaving(f.At(-5.13f,-f.length+3),1.731f),AtPaving(f.At(6,13),.81f),51);
   ReviewCapture("near"+i);
   FrameAt(AtPaving(f.At(-f.half,-f.length-23),21.857f),AtPaving(mid,1),63);
   ReviewCapture("mid"+i);
   FrameAt(AtPaving(f.At(f.half+99,-f.length-129),115),AtPaving(mid),49);
   ReviewCapture("far"+i);
   yield return SetScene(f.At(1,-f.length-5),f.axis,1,36);
   FrameAt(AtPaving(f.At(-6,-f.length+1),3.47f),AtPaving(f.At(10,3),.58f),41);
   ReviewCapture("sunset"+i);
  }
  Ensure(dairy.Count>7&&silos>=5&&orchardCount>345&&bales>40&&mills.Count>16,"farming coverage");
  V top=mills[3];
  yield return SetScene(top-V.up*36,V.forward,0);
  FrameAt(top+new V(-49,6,28),top-V.up*5,51);
  ReviewCapture("mill0");
  scenicClock+=.66;
  ReviewCapture("mill1");
  foreach(V p in dairy){
   yield return SetScene(p,V.right,0,14);
   FrameAt(AtPaving(p+XZ(26,-37),17),p+V.up*3,54);
   ReviewCapture("dairy"+dairy.IndexOf(p));
  }
  Debug.Log($"AGRICULTURE_PASS {rows.Count}");
 }
}
#endif
