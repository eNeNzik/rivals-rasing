#if RR_VERIFY
using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Rivals {
 IEnumerator ReviewShop(){
  BeginFrameSet("Officina",1600,900,4);
  owned=(1<<Fleet.Length)-1;bank=58300;
  SelectCar(0);
  Ensure(fanL&&fanR&&paving&&studio.childCount>1&&V.Distance(fanL.position,fanR.position)>14,"paddock import");
  float y=fanL.eulerAngles.y;
  for(int j=0;j<7;j++)yield return null;
  for(int step=0;step<3;step++){
   quality=step;ApplyGraphics();previewAngle=39;viewHeight=2.04f;viewDistance=8.55f;
   for(int j=0;j<3;j++)yield return null;
   Ensure(step==0?!floorTexture:floorTexture&&floorTexture.width==(step==1?448:864),"studio floor tier");
   ReviewCapture("home"+step,false,true);ReviewCapture("finish"+step);
  }
  Ensure(Abs(DeltaAngle(y,fanL.eulerAngles.y))>.1f,"fan speed");
  for(int i=0;i<12;i++){
   SelectCar(i);
   previewAngle=27+i*30;viewHeight=i%4==1?1.25f:2.016f;
   yield return null;yield return null;
   ReviewCapture("rotate"+i,false,true);
  }
  foreach(int j in new[]{0,2,4,6}){
   previewAngle=45*j;viewHeight=1.813f;viewDistance=10.2f;
   yield return null;yield return null;
   ReviewCapture("bay"+j);
   V dir=Quaternion.Euler(0,45*j,0)*V.forward;
   FrameAt(dir*1.4f+V.up*1.414f,dir*13+V.up*2.316f,29);
   StudioLights();ReviewCapture("tool"+j);
  }
  viewDistance=8.55f;previewAngle=137;viewHeight=1.68f;
  workshop=true;appearance=true;
  for(int k=0;k<5;k++)options[k]=Variant(selected,k);
  yield return null;yield return null;
  ReviewCapture("livery",false,true);
  appearance=false;ReviewCapture("hardware",false,true);
  workshop=false;
  Drive();yield return null;yield return null;Ensure(!floorTexture,"release mirror on departure");
  Debug.Log($"OFFICINA_PASS fans floor paint steps={studioDraws}");
 }
}
#endif
