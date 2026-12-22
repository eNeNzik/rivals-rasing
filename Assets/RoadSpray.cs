using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Rivals {
 enum Rut { Rubber,Water,Dirt,Mud,Sand,Snow }
 Rut SurfaceRut(V pt,bool loose){
  if(!loose)return RRWeather.Wet(weather)&&!InShelter(pt)?Rut.Water:Rut.Rubber;
  float alpine=SmoothStep(0,1,(pt.z-4190)/1810)*SmoothStep(0,1,(pt.x-2300)/2640);
  if(pt.y>333-alpine*46)return Rut.Snow;
  if(pt.x<-1135||pt.x>7400&&pt.z< -1580&&pt.z> -4710)return Rut.Sand;
  return RRWeather.Wet(weather)?Rut.Mud:Rut.Dirt;
 }
 static Color SkidColor(Rut rut,float a){
  switch(rut){
   case Rut.Snow:return C(0x607C96,.55f*a);
   case Rut.Sand:return C(0x936A42,.64f*a);
   case Rut.Mud:return C(0x291D13,.92f*a);
   case Rut.Dirt:return C(0x5D3E24,.84f*a);
   case Rut.Water:return C(0x273342,.79f*a);
   default:return C(0x0F1113,.82f*a);
  }
 }
 ParticleSystem vapour,chips,splash,wash;
 void TyreClouds(){
  vapour=Emitter("Tyre dust",Color.white,1.31f,.812f,-.043f,375);
  var size=vapour.sizeOverLifetime;size.enabled=true;
  size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.357f,1,2.17f));
  wash=Emitter("Water spray",Color.white,.65f,.55f,.15f,860);
  var trail=wash.GetComponent<ParticleSystemRenderer>();
  trail.renderMode=ParticleSystemRenderMode.Stretch;
  trail.velocityScale=.139f;trail.lengthScale=1.28f;
  trail.freeformStretching=true;
  trail.rotateWithStretchDirection=true;
  var bloom=wash.sizeOverLifetime;bloom.enabled=true;
  bloom.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.246f,1,1.81f));
  splash=Emitter("Droplets",Color.white,.384f,.024f,.965f,788);
  var sp=splash.GetComponent<ParticleSystemRenderer>();sp.renderMode=ParticleSystemRenderMode.Stretch;
  sp.velocityScale=.021f;sp.lengthScale=1.1f;
  chips=Emitter("Road grit",Color.white,.504f,.073f,1.47f,288);
  var m=chips.GetComponent<ParticleSystemRenderer>();
  m.renderMode=ParticleSystemRenderMode.Mesh;m.mesh=sliver;
  var twist=chips.rotationOverLifetime;twist.enabled=true;
  twist.z=new ParticleSystem.MinMaxCurve(-13f,17f);
 }
 static void Soil(Rig g,Rut rut,float distance){
  bool road=rut==Rut.Water||rut==Rut.Rubber;
  float rate=road?(rut==Rut.Water?-.000591f:.0000023f):rut==Rut.Mud?.00315f:rut==Rut.Snow?.00054f:.00136f;
  g.soil=Clamp01(g.soil+rate*distance);
  if(Abs(g.soil-g.visibleSoil)<.017f&&!(g.soil==0&&g.visibleSoil!=0))return;
  g.visibleSoil=g.soil;
  g.Sync();
  // Oil and wet road dust affect the rocker panels, wheels and fittings too.
  foreach(var r in g.finishes)
   if(r&&r!=g.panels&&r!=g.street&&r!=g.far)r.SetPropertyBlock(g.tint);
 }
 void Wake(Vehicle v,float dt,Rut surface,float speed,float power,V f,V r,float distanceScale=1){
#if !RR_BOT
  var g=v.rig;
  if(!vapour||dt<=0||g==null||speed<.38f||g.dynamics.rise>.085f)return;
  dt=Min(.093f,dt);
  Soil(g,surface,speed*dt);
  float landing=g.dynamics.landing;
  float rolling=InverseLerp(2.2f,28,speed);
  bool water=surface==Rut.Water,road=surface==Rut.Rubber||water;
  if(road&&!water&&power<.062f&&landing<=.036f)return;
  float haze=Clamp01(power*.88f+landing);
  float slip=road&&!water?haze:Max(haze,rolling);
  float tier=quality==0?.358f:quality==1?.664f:1;
  g.spray+=dt*distanceScale*tier*slip*(water?320:road?123:193);
  int count=Min(24,FloorToInt(g.spray));g.spray-=count;
  float width=Abs(g.rest[0].x),ax=Abs(g.rest[0].z);
  for(int j=0;j<count;j++){
   int turn=g.nozzle++&7;
   int sign=turn%2==0?-1:1;
   bool front=turn==3||turn==6;
   V p=v.position+r*(sign*width)+f*(ax*(front?1:-1));
   p.y+=.105f;
   // The game frame samples the position before the integration step.
   // Spread the wake across the whole wheel stroke to avoid bands at low FPS.
   p+=f*(speed*dt*Fx(-.35f,.55f));
   p+=r*Fx(-.086f,.086f);
   V sweep=-f*(1+rolling*4)+r*sign*Fx(.672f,2.254f);
   float lift=Fx(.579f,1.386f)+slip*.667f;
   if(water){
    V wake=-f*Fx(4.915f,7.17f)+r*sign*Fx(.53f,1.62f)+V.up*lift*.863f;
    Dust(wash,p+f*.056f,wake,Fx(.661f,1.374f),C(0xC1CED3,.094f+.073f*slip));
    V burst=sweep*Fx(.66f,1.535f)+V.up*Fx(.59f,3.21f)+r*Fx(-.718f,.771f);
    Dust(splash,p,burst,Fx(.014f,.037f),C(0xDBE4ED,.547f*slip));
   }else if(road){
    float opacity=(.127f+.385f*haze)*(front?.63f:1);
    Dust(vapour,p+f*Fx(-.18f,.18f),sweep*.174f+V.up*Fx(.378f,1.041f),Fx(.418f,1.107f),C(0xC5CBCE,opacity));
   }else{
    bool snow=surface==Rut.Snow,dune=surface==Rut.Sand,wet=surface==Rut.Mud;
    int rgb=snow?0xE2EBF8:dune?0xE1BF89:wet?0x714526:0xAC9166;
    float cloud=.118f+slip*.382f;
    if(turn%3!=2)Dust(vapour,p,sweep*.31f+V.up*(lift*.93f),Fx(.825f,1.55f),C(rgb,wet?cloud*.547f:cloud));
    V splat=sweep*Fx(.575f,1.136f)+V.up*(lift*Fx(1.134f,1.922f));
    Dust(mud,p,splat,Fx(.026f,snow?.135f:wet?.127f:.083f),C(rgb,snow?.725f:.88f));
    if(quality>0&&!snow&&!dune&&turn%3==0){
     Dust(chips,p,splat+V.up*.426f,Fx(.023f,.072f),C(wet?0x3F3227:0x5F5950,.95f));
    }
   }
  }
#endif
 }
 void FleetWake(Vehicle b,float dt){
#if !RR_BOT
  if(!b.body||b.hp<=0||!b.body.gameObject.activeInHierarchy||b.rig==null)return;
  float limit=quality==0?30:quality==1?67:90;
  float d=(b.position-loc).sqrMagnitude;
  if(d>limit*limit)return;
  var g=b.rig;
  float k=InverseLerp(limit*limit,30,d);
  float speed=Abs(g.lastSpeed);
  if(speed<.47f)return;
  if((g.surfaceTimer-=dt)<=0){
   g.surfaceTimer=.112f;
   g.looseGround=b.onDirt||LooseRoad(b.position);
  }
  V f=b.body.forward;
  float slide=Max(InverseLerp(2,16,Abs(b.driftYaw)),InverseLerp(1,8,b.drift.magnitude));
  if(slide>.1f&&g.dynamics.rise<.085f&&g.lastWake.sqrMagnitude>0&&!online){
   float delta=Flat(b.position-g.lastWake).sqrMagnitude;
   if(delta>.004f&&delta<6){
    var side=V.Cross(V.up,f);
    foreach(var mount in g.rest){
     V point=b.position+b.body.rotation*Flat(mount);
     Stripe(point+g.lastWake-b.position,point,side,side,g.looseGround,slide,slide);
    }
   }
  }
  g.lastWake=b.position;
  Wake(b,dt,SurfaceRut(b.position,g.looseGround),speed,slide,f,b.body.right,.43f*k);
#endif
 }
}
