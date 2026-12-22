using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using U=UnityEngine.Vector2;
public partial class Rivals {
 ParticleSystem mud,rain,smoke;
 AudioSource brakes;
 Material plume;
 int streakCount,uploadedStreaks;
 float brakeLevel;
 bool lastDirt,tracking;
 V lastAxle,lastRight;
 float trailPower;V lastFront;const int Segments=1536;
 Mesh streaks;
 V[] trace=new V[Segments*4];U[] tread=new U[Segments*4];Color32[] tint=new Color32[Segments*4];
 ParticleSystem Emitter(string name,Color color,float age,float size,float gravity,int cap){
  var g=new GameObject(name);g.transform.SetParent(world);
  var sys=g.AddComponent<ParticleSystem>();sys.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
  var main=sys.main;main.startColor=color;main.startLifetime=age;main.startSize=size;main.gravityModifier=gravity;main.startSpeed=0;
  main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=cap;main.playOnAwake=false;main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
  var shape=sys.shape;shape.enabled=false;
  var em=sys.emission;em.enabled=false;
  var fade=sys.colorOverLifetime;fade.enabled=true;
  Gradient ramp=new Gradient();
  ramp.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});
  fade.color=ramp;
  var render=sys.GetComponent<ParticleSystemRenderer>();render.sharedMaterial=plume;
  int kind=name switch{"Flame"=>1,"Soot"=>2,"Steam"=>3,"Road spray"=>4,"Rain"=>5,"Glass powder"=>4,"Water spray"=>7,"Tyre dust"=>3,"Road grit"=>6,"Droplets"=>5,_=>0};
  if(kind>0){var mat=new Material(plume);mat.SetFloat("_Kind",kind);render.sharedMaterial=mat;}
  render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;render.receiveShadows=false;
  sys.Play();return sys;
 }
 void CreateEffects(){
  plume=new Material(Resources.Load<Shader>("Plume"));
  CreateFire();SetupShards();TyreClouds();
  mud=Emitter("Road spray",C(0x724A2B),.64f,.17f,1.26f,470);
  smoke=Emitter("Steam",C(0x9FA4A5,.34f),1.4f,1,0,74);
  var grow=smoke.sizeOverLifetime;grow.enabled=true;grow.size=new ParticleSystem.MinMaxCurve(1.9f,AnimationCurve.Linear(0,.15f,1,1));
  rain=Emitter("Rain",C(0xDBF0FF,.43f),.78f,.024f,0,2400);
  var rr=rain.GetComponent<ParticleSystemRenderer>();rr.renderMode=ParticleSystemRenderMode.Stretch;rr.velocityScale=.022f;rr.lengthScale=2;
  var obj=new GameObject("Tire tracks",typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(world);
  streaks=new Mesh();streaks.MarkDynamic();obj.GetComponent<MeshFilter>().sharedMesh=streaks;
  var mat=new Material(plume);mat.SetFloat("_Streak",1);
  var mr=obj.GetComponent<MeshRenderer>();mr.sharedMaterial=mat;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  int[] indices=new int[Segments*6];
  for(int k=0;k<Segments;k++){
   int j=k*4;for(int m=0;m<6;m++)indices[6*k+m]=j+(m==0?0:m==1||m==4?1:m==5?3:2);
  }
  streaks.vertices=trace;streaks.triangles=indices;
  brakes=gameObject.AddComponent<AudioSource>();brakes.loop=true;brakes.volume=0;
  var data=new float[44100];var gen=new System.Random(67);
  float phase=0,last=0;
  for(int i=0;i<data.Length;i++){
   float t=i/44100f;
   phase+=2*PI*(930+48*Sin(t*37.6991f)+31*Sin(t*62.83f))/44100;
   float hiss=(float)gen.NextDouble()-.5f;
   data[i]=(.25f*Sin(phase)+.095f*Sin(phase*2.17f)+.13f*Sin(phase*1.49f)+.58f*(hiss-last))*(.8f+.2f*Sin(t*69.115f))*Clamp01(Min(t,1-t)*60);
   last=hiss;
  }
  brakes.clip=Clip("Brake",data);if(!testing)brakes.Play();
 }
 void Dust(ParticleSystem system,V pos,V speed,float size,Color c){
  system.Emit(new ParticleSystem.EmitParams{position=pos,velocity=speed,startSize=size,startColor=c},1);
 }
 V TrackPoint(V point,bool dirt)=>new V(point.x,SurfaceHeight(point)+.026f,point.z);
 void Stripe(V a,V b,V ar,V br,bool dirt,float start,float end){
  int j=(streakCount++%Segments)*4;
  float half=dirt?.155f:.12f;
  var rut=SurfaceRut(a,dirt);
  float run=V.Distance(a,b)*(dirt?2.772f:.534f);
  trace[j]=TrackPoint(a-ar*half,dirt);trace[j+1]=TrackPoint(a+ar*half,dirt);
  trace[j+2]=TrackPoint(b-br*half,dirt);trace[j+3]=TrackPoint(b+br*half,dirt);
  for(int m=0;m<4;m++){
   tread[j+m]=new U(m%2,m/2*run);
   float alpha=m<2?start:end;tint[j+m]=SkidColor(rut,alpha);
  }
 }
 void TireEffects(float dt,bool hand,float gas,bool dirt,V f,V r){
  if(!brakes)return;
  float speed=vel.magnitude;bool braking=(gas<0&&V.Dot(vel,f)>3)||hand;
  brakeLevel=braking?InverseLerp(3,22,speed)*(hand?.31f:.17f):0;
  V rear=loc-f*CarSpec.axle;
  float power=Max(hand?InverseLerp(7,14,speed):0,Max(slip,InverseLerp(2,6,Abs(slide)))*InverseLerp(4,10,speed));
  if(car.rig.dynamics.rise>.092f){tracking=false;trailPower=0;return;}
  Wake(car,dt,SurfaceRut(loc,dirt),speed,power,f,r);
  power=Max(power,trailPower-dt*1.65f);
  if((power<=0&&trailPower<=0)||speed<.5f){tracking=false;trailPower=0;return;}
  V front=loc+f*CarSpec.axle;
  float len=V.Distance(rear,lastAxle);
  if(tracking&&dirt==lastDirt&&len<5){
   if(len<.015f)return;
   for(int s=-1;s<=1;s+=2){
    float off=s*trackHalf;
    Stripe(lastAxle+lastRight*off,rear+r*off,lastRight,r,dirt,trailPower,power);
    Stripe(lastFront+lastRight*off,front+r*off,lastRight,r,dirt,trailPower,power);
   }
  }
  trailPower=power;tracking=true;lastFront=front;lastDirt=dirt;lastRight=r;lastAxle=rear;
 }
 void Effects(){
  if(!brakes)return;
  MoveFragments(Time.deltaTime);
  float step=ChaseStep(Time.deltaTime,Time.unscaledDeltaTime);
  if(driving&&step>0){
   foreach(var b in rivals)FleetWake(b,step);
   foreach(var b in commuters)FleetWake(b,step);
  }
  // One upload per rendered frame, even if several cars slid in this tick.
  if(streakCount!=uploadedStreaks){
   streaks.vertices=trace;streaks.uv=tread;streaks.colors32=tint;streaks.RecalculateBounds();
   uploadedStreaks=streakCount;
  }
  bool live=driving&&(online||!paused&&!mapOpen&&!settings)&&!wrecked;
  if(jet&&!live)jet.volume=0;
  if(ignition){ignition.volume=live&&!testing?FX*.127f*(1-revs):0;ignition.pitch=.78f+selected*.028f+revs*.54f;}
  brakes.volume=testing||!live?0:MoveTowards(brakes.volume,brakeLevel*FX,Time.deltaTime*2.6f);
  brakes.pitch=.72f+Clamp01(actual/52)*.43f;
  if(!driving||!online&&(paused||settings||mapOpen))return;
  if(RRWeather.Wet(weather)&&insidePass<.61f){
   V p=cam.transform.position+cam.transform.forward*8+V.up*8;
   for(int i=0;i<Min(160,CeilToInt(step*(quality==0?1260:quality==1?2530:3710)));i++){
    V q=p+new V(Fx(-15,15),Fx(-3f,5f),Fx(-15,15))+vel*.29f;
    if(InShelter(q))continue;
    Dust(rain,q,new V(-2,-22,1),.025f,C(0xD8EBFF,.51f));
   }
  }else if(rain.particleCount>0)rain.Clear();
  if(damage>.54f&&Fx(0,1)<step*28)
   Dust(smoke,loc+Quaternion.Euler(0,angle,0)*V.forward*CarSpec.axle+V.up*.92f,V.up*1.8f+Vector3.left*.38f,.95f,damage>.83f?C(0x363339,.68f):C(0xBCB9B4,.44f));
 }
}
