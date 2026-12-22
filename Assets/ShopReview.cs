#if RR_VERIFY
using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Rivals {
 int framedViews;
 void CheckStudioLayout(){
  float saved=cam.aspect;
  foreach(float shape in new[]{4/3f,16/9f,21/9f}){
   cam.aspect=shape;
   float units=450/Min(1,shape*9/16);
   for(int j=0;j<18;j++)foreach(float far in new[]{5.95f,8.55f,10.2f})foreach(float height in new[]{1.03f,2.04f,3.62f}){
    workshop=j%2==1;previewAngle=20*j;viewDistance=far;viewHeight=height;
    FrameGarage(cam.transform);
    for(int k=0;k<8;k++){
     V local=new V(CarSpec.width*((k&1)==0?-1:1),(k&2)==0?.05f:1.5f,CarSpec.half*((k&4)==0?-1:1));
     V v=cam.WorldToViewportPoint(local);
     float x=800+(v.x-.5f)*units*2*cam.aspect;
     float y=450+(.5f-v.y)*units*2;
     Ensure(v.z>0&&v.y>.006f&&v.y<.994f&&(workshop||x>897||y<674)&&x>(workshop?626:559)&&x<1572,
      $"garage fit {selected} aspect={shape} camera={cam.transform.position} label={x} y={y}");
    }
    framedViews++;
   }
  }
  workshop=false;cam.aspect=saved;cam.ResetAspect();
  viewDistance=8.55f;
 }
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
   SelectCar(i);CheckStudioLayout();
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
  int initial=livery[selected],funds=RoundToInt(bank),prior=extras[selected];
  options[0]=6;options[1]=2;options[2]=1;options[3]=1;options[4]=3;
  FitPreview();
  var live=car.body;
  int simulated=DraftCoat();
  Ensure(shownCoat==simulated&&simulated!=initial&&livery[selected]==initial&&bank==funds&&prior==extras[selected],"preview has no cost");
  yield return null;yield return null;ReviewCapture("draft",false,true);
  appearance=false;yield return null;yield return null;
  Ensure(shownCoat==initial&&livery[selected]==initial&&bank==funds,"return to installed kit");
  appearance=true;
  Ensure(StyleCar(0,6)&&StyleCar(1,2)&&bank==funds-costs[1]&&Price(1,2)==0&&Price(4,3)>0&&live==car.body,"purchase visible colours");
  int confirmed=livery[selected];
  Ensure(confirmed!=simulated&&confirmed!=initial,"commit per category");
  workshop=false;
  yield return null;yield return null;
  Ensure(shownCoat==confirmed,"display only fitted slots");
  ReviewCapture("confirm",false,true);
  viewHeight=1.425f;viewDistance=7.951f;previewAngle=142;
  Time.captureFramerate=60;
  for(int i=0;i<3;i++)yield return null;
  ReviewCapture("before");
  Browse(1);
  Ensure(grading.Mix>0,"apply transition");
  for(int i=0;i<21;i++){
   yield return null;
   ReviewCapture("sweep"+i,true);
  }
  Ensure(grading.Mix==0&&selected==0,"browse wrap");
  Time.captureFramerate=0;
  foreach(int a in new[]{0,90,180,270}){
   previewAngle=a;viewDistance=5.95f;viewHeight=1.6f;
   yield return null;yield return null;ReviewCapture("close"+a,false,true);
  }
  workshop=true;appearance=false;ReviewCapture("hardware",false,true);
  workshop=false;
  Drive();yield return null;yield return null;Ensure(!floorTexture,"release mirror on departure");
  Debug.Log($"OFFICINA_PASS fans floor paint steps={studioDraws} compositions={framedViews}");
 }
}
#endif
