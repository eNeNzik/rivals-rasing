using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals{
 ParticleSystem flame,ash,exhaustGlow;
 void CreateFire(){
  flame=Emitter("Flame",Color.white,.56f,.64f,0,630);
  var size=flame.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,.15f));
  var fade=flame.colorOverLifetime;
  Gradient fiery=new Gradient();
  fiery.SetKeys(new[]{new GradientColorKey(C(0xFFFBAD),0),new GradientColorKey(C(0xFF9714),.28f),new GradientColorKey(C(0xF23809),.65f),new GradientColorKey(C(0x690B03),1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.89f,.47f),new GradientAlphaKey(0,1)});
  fade.color=fiery;
  ash=Emitter("Soot",C(0x262120),2.31f,.84f,-.05f,330);
  var grow=ash.sizeOverLifetime;grow.enabled=true;grow.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.46f,1,3.1f));
  exhaustGlow=Emitter("Nitrous",Color.white,.145f,.29f,0,250);
 }
 void Burn(Vehicle b,float dt){
  if(b.burn<=0)return;
  b.burn=Max(0,b.burn-dt);
  if(b.rig!=null){
   float soot=1-SmoothStep(0,1,Clamp01(b.burn/19.98f));
   if(Abs(soot-b.rig.burn)>.039f||b.burn<=0){
    b.rig.burn=soot;b.rig.Sync();
    foreach(var mr in b.rig.finishes)mr.SetPropertyBlock(b.rig.tint);
   }
   b.rig.VisibleDriver(false,false);
  }
  if(b.burn<=0){
   b.charred=true;Record("burn_out",b.civil?b.body.name:Fleet[b.type].model);return;
  }
  if(!flame||(b.body.position-loc).sqrMagnitude>195*195)return;
  float intensity=Clamp01(b.burn/3.45f)*Lerp(1,.78f,weather==3?1:0);
  V dir=Flat(b.body.rotation*V.forward).normalized;
  V p=b.body.position+V.up*.633f+dir*Fleet[b.type].axle*.68f;
  b.flare+=Min(.125f,dt)*(quality==0?56:quality==1?106:156)*intensity;
  while(b.flare>=1){
   b.flare--;
   float side=Fx(-.647f,.647f);
   V basePt=p+dir*Fx(-1.226f,.63f)+V.Cross(V.up,dir)*side;
   V airflow=new V(-.564f,0,.237f)+b.drift*.26f;
   float gust=.75f+.387f*Sin(Time.time*11.7f+side*2.77f);
   V rise=V.up*Fx(1.746f,3.165f)*gust+airflow;
   Dust(flame,basePt,rise*intensity,Fx(.439f,.927f)*gust,Color.white);
   if(Fx(0,1)<.198f)Dust(ash,basePt+V.up*.613f,V.up*Fx(1.276f,3.027f)+airflow*1.46f,Fx(.91f,1.72f),C(0x322F2B,.875f));
   if(sparks&&Fx(0,1)<.106f)Dust(sparks,basePt+V.up*.51f,rise+V.up*Fx(1,4),.027f,C(0xFF972C,.933f));
  }
 }
 float BoostAI(Vehicle b,float dt,float corner,float speed){
  bool aligned=b.attack<=0&&!b.passing&&b.escapeTime<=0&&b.mergeTime<=0&&Abs(b.laneAngle)<.055f;
  if(TrafficPhysics.Expert(dt,speed,corner,b.type,elapsed,Current.Length-b.travel,aligned,b.stagger>0,true,
    ref b.driftYaw,ref b.fuel,ref b.burst,ref b.nosDelay,ref b.extraSpeed))
   Record("bot_nitro",Fleet[b.type].model);
  if(Abs(b.driftYaw)>4){
   if(!b.sliding)Record("bot_drift",Fleet[b.type].model);
   b.sliding=true;
   if(smoke&&Random.value<dt*32&&(loc-b.body.position).sqrMagnitude<110*110){
    var tail=b.body.rotation*Q.Inverse(b.correction);
    for(int s=-1;s<=1;s+=2)Dust(smoke,b.body.position+tail*new V(.8f*s,.18f,-1.26f),V.up*.46f,.56f,C(0xAEB4BD,.39f));
   }
  }else b.sliding=false;
  if(b.burst>0){
   if(exhaustGlow&&(loc-b.body.position).sqrMagnitude<160*160)
    for(int s=-1;s<=1;s+=2){
     Q q=b.body.rotation*Q.Inverse(b.correction);
     Dust(exhaustGlow,b.body.position+q*new V(.64f*s,.27f,-Fleet[b.type].half),q*V.back*3,.32f,C(0x61D4FF,.83f));
    }
  }
  return speed+b.extraSpeed;
 }
 void NitroInput(bool held,float gas,float forward,float dt){
  if(!held)nitroLock=false;
  if(held&&nitro<=.004f)nitroLock=true;
  boost=held&&!nitroLock&&gas>0&&forward>6;
  if(boost){
   nitro=Max(0,nitro-dt/NitroTime);
   if(nitro<=.004f){nitro=0;nitroLock=true;}
  }
 }
}
