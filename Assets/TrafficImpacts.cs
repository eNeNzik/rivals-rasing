using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Rivals{
 // Use motion before the solver separates the two cars. Positional corrections
 // and the next iterations of a queue never generate additional damage.
 void ResolveTrafficImpact(in TrafficBox a,in TrafficBox b,V n,float dt){
  if(dt<=0||a.car.hp<=0&&b.car.hp<=0||a.car.cool>0||b.car.cool>0)return;
  V va=Flat(a.car.position-a.start)/Max(dt,a.car.moveSeconds);
  V vb=Flat(b.car.position-b.start)/Max(dt,b.car.moveSeconds);
  float closing=V.Dot(vb-va,n);
  if(closing<3.8f)return;
  bool civil=a.car.civil||b.car.civil;
  float noseA=-V.Dot(a.front,n),noseB=V.Dot(b.front,n);
  bool head=V.Dot(a.front,b.front)<-.68f&&noseA>.43f&&noseB>.43f;
  bool hitA=true,hitB=true;
  // Nose and lateral rams only apply to two live racing cars.
  if(!civil&&!head&&a.car.hp>0&&b.car.hp>0){
   bool strikeA=noseA>.56f&&V.Dot(va,a.front)>2.4f;
   bool strikeB=noseB>.56f&&V.Dot(vb,b.front)>2.4f;
   if(strikeA!=strikeB){hitA=strikeB;hitB=strikeA;}
   else if(!strikeA){
    float sideA=-V.Dot(va,n),sideB=V.Dot(vb,n);
    if(sideA>sideB+1.1f&&Abs(noseA)<.71f)hitA=false;
    else if(sideB>sideA+1.1f&&Abs(noseB)<.71f)hitB=false;
   }
  }
  float loss=CrashLoss(closing)+(head?InverseLerp(34,70,closing)*.64f:0);
  bool aliveA=a.car.hp>0,aliveB=b.car.hp>0;
  if(hitA)ImpactBody(a,n,va,closing,loss,civil);
  if(hitB)ImpactBody(b,-n,vb,closing,loss,civil);
  bool destroyed=aliveA&&a.car.hp<=0||aliveB&&b.car.hp<=0;
  float distance=Flat(loc-a.car.position).magnitude;
  if(distance<45)Cue(destroyed?1:0,InverseLerp(45,4,distance)*Clamp01(closing/26)*.46f);
  Record("npc_impact",(a.car.civil?"civil":"rival")+"/"+(b.car.civil?"civil":"rival")+" kmh="+RoundToInt(closing*3.6f)+" hp="+CeilToInt(100*a.car.hp)+"/"+CeilToInt(100*b.car.hp));
 }
 void ImpactBody(in TrafficBox box,V normal,V velocity,float speed,float loss,bool civil){
  var b=box.car;
  bool wreck=b.hp<=0;
  if(!wreck){
   HitBot(b,normal,box.front,speed,true,b.civil||!civil?-1:loss);
   b.roadSpeed=Max(0,b.roadSpeed-Min(speed*.42f,24));
   b.planTimer=0;
  }
  if(b.hp>0)return;
  if(wreck)b.cool=.6f;
  V start=wreck?b.drift:velocity*(b.civil?.52f:.82f);
  b.drift=V.ClampMagnitude(start+normal*(speed*(b.civil?.28f:.51f)),b.civil?15.5f:39);
  b.tumble=Clamp(b.tumble+V.Cross(box.front,normal).y*speed*2.2f,-70,70);
 }
}
