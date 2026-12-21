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
  if(b.burn<=0){
   foreach(var mr in b.body.GetComponentsInChildren<MeshRenderer>()){
    var list=mr.sharedMaterials;
    for(int j=0;j<list.Length;j++)list[j]=Mat(j%3==0?"1B1918/Stone":j%3==1?"0C0D0E":"24201E/Concrete");
    mr.SetPropertyBlock(null);mr.sharedMaterials=list;
   }
   b.charred=true;Record("burn_out",b.civil?b.body.name:Fleet[b.type].model);return;
  }
  if(!flame||(b.body.position-loc).sqrMagnitude>195*195)return;
  float intensity=Clamp01(b.burn/2.7f);
  var p=b.body.position+V.up*.78f;
  var dir=b.heading;
  b.flare+=dt*144*intensity;
  while(b.flare>=1){
   b.flare--;
   float a=Random.Range(-.7f,.7f);
   V basePt=p+dir*Random.Range(-.61f,1.67f)+V.Cross(V.up,dir)*a;
   V velocity=V.up*Random.Range(1.9f,4.23f)+b.drift*.28f+new V(a,.1f,.21f);
   Dust(flame,basePt,velocity*intensity,Random.Range(.5f,1.09f)*intensity,Color.white);
   if(Random.value<.137f)Dust(ash,basePt+V.up*.63f,V.up*2.35f+V.left*.49f,1.17f,C(0x252224,.84f));
  }
 }
 float BoostAI(Vehicle b,float dt,float corner,float speed){
  b.nosDelay=Max(0,b.nosDelay-dt);
  float turn=speed>16&&b.stagger<=0&&b.attack<=0&&!b.passing&&b.escapeTime<=0&&b.mergeTime<=0&&Abs(b.laneAngle)<.055f?Sign(corner)*InverseLerp(6,24,Abs(corner)):0;
  b.driftYaw=MoveTowards(b.driftYaw,turn*17,dt*41);
  if(Abs(b.driftYaw)>4){
   if(!b.sliding)Record("bot_drift",Fleet[b.type].model);
   b.sliding=true;b.fuel=Min(1,b.fuel+.11f*dt);
   if(smoke&&Random.value<dt*32&&(loc-b.body.position).sqrMagnitude<110*110){
    var tail=b.body.rotation*Q.Inverse(b.correction);
    for(int s=-1;s<=1;s+=2)Dust(smoke,b.body.position+tail*new V(.8f*s,.18f,-1.26f),V.up*.46f,.56f,C(0xAEB4BD,.39f));
   }
  }else b.sliding=false;
  if(speed<20||Abs(corner)>8||b.stagger>0)b.burst=0;
  else if(b.fuel>.21f&&b.burst<=0&&b.nosDelay<=0&&elapsed>6+2*b.type%7&&Current.Length-b.travel>50){
   b.burst=1.36f;b.nosDelay=9.8f+.62f*b.type;Record("bot_nitro",Fleet[b.type].model);
  }
  if(b.burst>0){
   b.burst=Max(0,b.burst-dt);b.fuel=Max(0,b.fuel-dt*.15f);
   if(exhaustGlow&&(loc-b.body.position).sqrMagnitude<160*160)
    for(int s=-1;s<=1;s+=2){
     Q q=b.body.rotation*Q.Inverse(b.correction);
     Dust(exhaustGlow,b.body.position+q*new V(.64f*s,.27f,-Fleet[b.type].half),q*V.back*3,.32f,C(0x61D4FF,.83f));
    }
  }
  b.extraSpeed=MoveTowards(b.extraSpeed,b.burst>0?6.9f:0,dt*12);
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
