#if RR_VERIFY
using UnityEngine;
using System.Collections;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 void CheckPools(Vehicle subject,int tier){
  Ensure(roadGlow&&roadGlow.width==(tier==2?768:tier==1?512:256),"lighting resolution");
  var saved=RenderTexture.active;
  var sample=new Texture2D(roadGlow.width,roadGlow.height,TextureFormat.RGBA32,false,true);
  try{
   var field=Shader.GetGlobalVector("_RRCover");
   RenderTexture.active=roadGlow;
   sample.ReadPixels(new Rect(0,0,sample.width,sample.height),0,0);
   sample.Apply(false);
   V f=subject.body.forward;
   V front=subject.rig.frame.TransformPoint(subject.rig.bulb[0])+f*6.57f;
   V back=subject.rig.frame.TransformPoint(subject.rig.bulb[2])-f*1.5f;
   Color Read(V at)=>sample.GetPixelBilinear((at.x-field.x)*field.z,(at.z-field.y)*field.z);
   var h=Read(front);var t=Read(back);
   float projected=(h.a-.5f)*112+field.w;
   Debug.Log($"LIGHT_GRADE q={tier} head={h} tail={t} floor={front.y} height={projected}");
   Ensure(h.b>.215f&&h.g>.18f&&t.r>.21f&&t.r>t.g*4,"head and tail projected");
   Ensure(Abs(projected-front.y)<.65f&&Abs(projected-front.y-4.35f)>3.07f,"deck height");
  }finally{RenderTexture.active=saved;Destroy(sample);}
 }
 IEnumerator ReviewLamps(){
  BeginFrameSet("Lamps",1600,900,4);
  SelectCar(0);Drive();EmptyStreet();
  Ensure(lightPairs.Length==Fleet.Length+civilianNames.Length,"lamp catalogue");
  for(int k=0;k<lightPairs.Length;k++){
   var v=k<Fleet.Length?Make(k,k%4):Make(civilTypes[k-Fleet.Length],k%4,civilianNames[k-Fleet.Length]);
   var g=v.rig;
   v.Show(Ground(XZ(430,-3)),Q.identity,0,0,0);
   Ensure(v.forwardZ&&g.coachId==k,"lamp handedness "+k);
   for(int i=0;i<4;i++)Ensure(g.filaments[i]==1&&V.Dot(g.frame.TransformPoint(g.bulb[i])-v.position,v.body.forward)*(i<2?1:-1)>1.29f,"lamp fit "+k);
   v.body.gameObject.SetActive(false);Destroy(v.body.gameObject);
  }
  yield return null;
  Vehicle Place(int id,bool rival,V p,V f,bool braking){
   var b=rival?Make(id,2):Make(civilTypes[id],id%5,civilianNames[id]);
   (rival?rivals:commuters).Add(b);
   b.rig.remotePedals=true;b.rig.brakeSignal=braking;
   p.y=SurfaceHeight(p)+.025f;
   var q=Incline(p,f);
   b.Show(p,q,15,0,0);
   for(int j=0;j<55;j++)b.Show(p,q,15,0,1/420f);
   Ensure(Abs(b.rig.stop-(braking?1:0))<.003f&&b.rig.litStop==b.rig.stop,"network brake state");
   return b;
  }
  for(int tier=0;tier<3;tier++){
   quality=range=tier;ApplyGraphics();
   yield return SetScene(XZ(372,-3.1f),V.right,4);
   var passing=Place(5,false,XZ(393,3.4f),V.left,true);
   for(int j=0;j<3;j++)yield return null;
   Headlamps();Ensure(headlights.Count==6&&runningBulbs.Count==8,"paired sources");
   CheckPools(passing,tier);
   ReviewCapture("passing"+tier);
   passing.hp=0;Headlamps();
   Ensure(headlights.Count==2&&runningBulbs.Count==4,"wrecked traffic");
   EmptyStreet();
  }
  foreach(int mode in new[]{4,2,3,1,0}){
   yield return SetScene(XZ(368,95.49f),V.right,mode,7);
   var queue=Place(10,true,XZ(380,95.49f),V.right,true);
   Place(9,false,XZ(389,95.49f),V.right,false);
   Place(1,false,XZ(394,100.61f),V.left,false);
   Place(5,true,XZ(407,100.61f),V.left,false);
   Place(17,false,XZ(421,100.61f),V.left,false);
   for(int j=0;j<8;j++)yield return null;
   ReviewCapture("street"+mode);
   if(mode==0)Ensure(!roadGlow,"day release");
   FrameAt(Ground(XZ(374.6f,97.72f),1.16f),Ground(XZ(386,98.5f),.76f),40);
   ReviewCapture("brakes"+mode);
   FrameAt(Ground(XZ(389,94),18.21f),Ground(XZ(392.4f,98)),82);
   ReviewCapture("fromAbove"+mode);
   queue.rig.brakeSignal=false;
   for(int i=0;i<20;i++)queue.rig.Motion(queue,12,0,1/130f);
   Ensure(queue.rig.stop==0,"pedal off");
   FrameAt(Ground(XZ(374.6f,97.72f),1.16f),Ground(XZ(386,98.5f),.76f),40);
   ReviewCapture("release"+mode);
   EmptyStreet();
  }
  yield return SetScene(road[1],Forward(1),4);
  for(int i=0;i<12;i++)yield return null;
  var f=Flat(Forward(1)).normalized;
  var g0=car.rig;
  var lamp=g0.bulb[0];
  FrameAt(loc+V.up*1.36f+f*9.7f+V.Cross(V.up,f)*1.67f,loc+V.up*.59f,25);
  ReviewCapture("whole");
  Dent(car,ref panel,ref undamaged,-f,f,CarSpec.axle,.992f,.68f,false);
  Debug.Log("LAMP_HIT "+g0.filaments+" "+(g0.bulb[0]-lamp).magnitude);
  Ensure(V.Distance(g0.bulb[0],lamp)>.051f&&g0.filaments.x<.88f,"bulb follows crushed panel");
  ReviewCapture("broken");
  Repair();
  Ensure(V.Distance(g0.bulb[0],lamp)<.0001f&&g0.filaments.x==1,"lamp repair");
  ReviewCapture("restored");
  FixColour(g0.tint,"_LED","7BC0FF");g0.Sync();
  ReviewCapture("colour");
  yield return SetScene(routes[40].path[3568],routes[40].path[3569]-routes[40].path[3568],0);
  yield return null;
  ReviewCapture("gallery");
  Ensure(insidePass>.2f&&roadGlow,"daytime gallery");
  Debug.Log("LAMPS_PASS 32 sockets; high fps, signal, depth, breakage, repair, presets");
 }
}
#endif
