using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Rivals {
 Material vehicleFinish,vehicleGlass;
 // Indices are the centre of each UV band in Tools/cars.py. The artist file
 // keeps named slots, the player needs just one opaque pass plus the glass.
 void PrepareCoatings(){
  if(vehicleFinish)return;
  Color[] swatches={
   C(0xB02924,0.861f), // Paint
   C(0x222936,0.52f), // Aero
   C(0xCED4DA,0.907f), // Bright
   C(0x9098A4,0.751f), // Alloy
   C(0x202228,0.287f), // Sidewall
   C(0x283440,0.78f), // Glass
   C(0x1B1D22,0.201f), // Cabin
   C(0xF5F9FF,0.746f), // Road lamp
   C(0xFF152A,0.751f), // Tail
   C(0x7E101B,0.674f), // Lens
   C(0x11151B,0.081f), // Grille
   C(0xB0B8C0,0.889f), // Chrome
   C(0x373C42,0.372f), // Edge
   C(0x191B1F,0.156f), // Tread
   C(0x232629,0.528f), // Carbon
   C(0x7C7977,0.437f), // Ceramic
   C(0xF13B0F,0.643f), // Caliper
   C(0x3A3B40,0.284f), // Hide
   C(0x090C10,0.041f), // Seam
   C(0x636D72,0.472f), // Steel
   C(0x727886,0.556f), // Satin
   C(0x95B1CD,0.91f), // Mirror
   C(0xFE8C1A,0.65f), // Amber
   C(0xD7FCFF,0.597f), // Dial
   C(0xE1DDC7,0.443f), // Linen
   C(0x794A34,0.263f), // Defroster
   C(0xFCD043,0.684f), // Signal
   C(0xDEEAF0,0.666f), // Reverse
   C(0x12171F,0.89f), // Glass edge
   C(0xF7EEE7,0.548f), // Aux lamp
   C(0xFB0924,0.674f), // Stop
   C(0x2B91A0,0.534f), // Coolant
   C(0x873029,0.284f), // Insert
   C(0x2C2F32,0.185f), // Alcantara
   C(0x171A21,0.156f), // Ceramic vents
   C(0x405E77,0.788f), // Crystal
   C(0x162837,.861f),C(0x0A2030,.478f),C(0x111622,.488f),
   C(0x935C40,.251f),C(0x374560,.264f),C(0xBD2634,.311f),C(0x163D50,.927f),C(0x252B35,.308f),
   C(0xE4E1DC,.658f),C(0x1B1A1E,.329f),C(0xB5BEC9,.191f),C(0xE03022,.459f),
   C(0x382319,.268f),C(0x815234,.241f),C(0xB97C58,.249f),C(0xDEAA86,.249f),C(0x714238,.249f),
  };
  var colors=new Color[64];
  swatches.CopyTo(colors,0);
  var table=new Texture2D(64,1,TextureFormat.RGBA32,false,true){name="Coachwork finishes",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
  table.SetPixels(colors);table.Apply(false,true);
  vehicleFinish=new Material(Resources.Load<Shader>("Coachwork")){name="Valdoria • panels",enableInstancing=true};
  vehicleFinish.SetTexture("_Finishes",table);
  vehicleGlass=new Material(Resources.Load<Shader>("Windshield")){name="Valdoria • safety glass"};
 }
 sealed class Rig {
  public Transform frame;
  public readonly V[] rest=new V[4];
  public SpringRig dynamics;
  public float thrust,surfaceTimer,spray,visibleSoil;
  public bool looseGround;
  public int nozzle;
  public V lastWake;
  public bool networkBoost,remotePedals,brakeSignal;
  public int coachId;
  public Vector4 filaments;
  public readonly V[] bulb=new V[4];
  public float litStop;
  public void Wire(){
   var sockets=lightPairs[coachId];
   for(int k=0;k<4;k++){
    V seat=k<2?sockets.head:sockets.tail;
    if((k&1)!=0)seat.x=-seat.x;
    bulb[k]=seat;
   }
   filaments=Vector4.one;
  }
  public readonly V[] shift=new V[4];
  public bool raised;
  public Fit fit;
  public bool local;
  public MeshRenderer panels,street,far;
  public MeshRenderer[] finishes;
  public Transform steering,left,right;
  public Arms[] hands;
  public Transform driver;
  public Transform helmet;
  public float glance,nod,lean;
  // Input is steering rack angle, not the many turns of the steering wheel.
  // The driver looks through the turn slightly ahead of the chassis.
  public void Helm(float steer,float speed,float dt){
   if(!helmet||!helmet.gameObject.activeInHierarchy||!panels.enabled)return;
   float pace=InverseLerp(.55f,8,Abs(speed));
   float blend=dt<=0||dt>.25f?1:1-Exp(-Min(.12f,dt)*7.2f);
   glance=Lerp(glance,pace*Clamp(.73f*steer,-19,19),blend);
   nod=Lerp(nod,Clamp(1.44f*dynamics.pitch.value+dynamics.landing*5.5f,-3,7),blend);
   lean=Lerp(lean,Clamp(-dynamics.roll.value*1.71f-.093f*glance,-5,5),blend);
   helmet.localRotation=Q.Euler(nod,glance,lean);
  }
  public float gripAngle,driveSpeed;
  public void VisibleDriver(bool seated,bool throughEyes){
   if(driver&&driver.gameObject.activeSelf!=(seated&&!throughEyes))driver.gameObject.SetActive(seated&&!throughEyes);
   if(hands!=null)foreach(var arm in hands)arm.Visible(seated);
  }
  public Transform[] brakes=new Transform[4];
  public readonly MaterialPropertyBlock tint=new MaterialPropertyBlock();
  public float soil,stop,wear,burn,lastSpeed,phase,blade,previous;
  public Vector4 hit,hit1,hit2;
  public V[] distorted;
  public readonly Attachment[] mounts=new Attachment[3];
  public Q axis;
  public void Sync(){
   litStop=stop;
   tint.SetVector("_Condition",new Vector4(soil,stop,wear,burn));
   tint.SetVector("_Filaments",filaments);
   tint.SetVector("_Hit",hit);tint.SetVector("_Prior",hit1);tint.SetVector("_Old",hit2);
   panels.SetPropertyBlock(tint);
   if(!local){street.SetPropertyBlock(tint);far.SetPropertyBlock(tint);}
  }
  public void Motion(Vehicle car,float speed,float steer,float dt){
   #if !RR_BOT
   RideArt(car,local?driveSpeed:speed,dt);
   Helm(steer,local?driveSpeed:speed,dt);
   #endif
   Q direction=Q.AngleAxis(steer,V.up);
   float turn=Clamp(-steer*4.32f,-103,103);
   if(steering&&Mathf.Abs(gripAngle-turn)>.025f){
    gripAngle=turn;
    steering.localRotation=Q.AngleAxis(turn,new V(0,.301f,.954f));
    if(hands!=null)foreach(var arm in hands)arm.Follow(steering);
   }
   for(int j=0;j<4;j++){
    var caliper=brakes[j];
    if(!caliper)continue;
    caliper.localPosition=car.wheels[j].localPosition;
    if((car.frontMask&(1<<j))!=0)caliper.localRotation=direction;
   }
   if(dt>0&&!local&&burn==0){
    bool pedal=remotePedals?brakeSignal:Abs(lastSpeed)-Abs(speed)>dt*1.74f;
    stop=MoveTowards(stop,car.hp>0&&pedal?1:0,dt*9);
    if(Abs(stop-litStop)>.034f||litStop!=stop&&(stop==1||stop==0))Sync();
   }
   lastSpeed=speed;
  }
  public void Wipe(bool wet,float dt,float speed){
   if(wet||phase>.001f){
    phase+=dt*(.87f+.42f*InverseLerp(0,46,speed));
    if(phase>=1)phase=wet?Repeat(phase,1):0;
    blade=Sin(phase*PI);blade*=blade;
    if(local&&left){
     V a=left.localPosition;
     tint.SetVector("_Blade",new Vector4(blade,a.x,a.y,a.z));panels.SetPropertyBlock(tint);
    }
    if(left)left.localRotation=Q.AngleAxis(-blade*61,axis*V.up);
    if(right)right.localRotation=Q.AngleAxis(-blade*60,axis*V.up);
   }
  }
 }
 static void FixColour(MaterialPropertyBlock tint,string key,string hex){
  ColorUtility.TryParseHtmlString("#"+hex,out Color c);tint.SetColor(key,c);
 }
 void Coach(Vehicle v,int color,string commuter,int networkPaint){
  bool local=color<0,special=local||networkPaint>=0;
  string Coat(int slot,string stock){
   if(!special)return stock;
   if(networkPaint<0)return Finish(v.type,slot,stock);
   int shade=(networkPaint>>(slot*4))&15;
   return shade>0&&shade<shades[slot].Length?shades[slot][shade]:stock;
  }
  int model=commuter==null?v.type:Fleet.Length+System.Array.IndexOf(civilianNames,commuter);
  var fit=coachFit[model];v.radius=fit.radius;
  var g=v.rig=new Rig{local=local,fit=fit,coachId=model,axis=Q.Euler(-fit.windshield,0,0)};
  g.Wire();
#if !RR_BOT
  PrepareCoatings();
  FixColour(g.tint,"_Basecoat",special?Coat(0,Fleet[v.type].color):v.civil?fleetColors[color]:paints[color]);
  FixColour(g.tint,"_Alloy",Coat(1,v.civil?"9FA7AE":"9EA6AE"));
  FixColour(g.tint,"_Rubber",Coat(2,"212328"));
  FixColour(g.tint,"_LED",Coat(3,"ECF6FF"));
  FixColour(g.tint,"_Bodykit",Coat(4,"232833"));
#endif
  g.finishes=v.body.GetComponentsInChildren<MeshRenderer>();
  foreach(var mr in g.finishes){
   mr.gameObject.layer=local?11:10;
   string id=mr.name;
   if(id=="Shell"){
    g.panels=mr;v.halfBody=mr.bounds.extents.z;v.sideBody=mr.bounds.extents.x;
    v.roofHeight=Clamp(mr.bounds.max.y-v.body.position.y,1.04f,2.2f);
   }else if(id.StartsWith("Wheel")){
    if(id.StartsWith("WheelF")){v.frontMask|=1<<v.wheels.Count;v.forwardZ=mr.bounds.center.z>0;}
    v.wheels.Add(mr.transform);
   }else if(id=="Street")g.street=mr;
   else if(id=="Horizon")g.far=mr;
   else if(id=="WiperL")g.left=mr.transform;
   else if(id=="WiperR")g.right=mr.transform;
   else if(id=="Handwheel")g.steering=mr.transform;
   else if(id=="MirrorL")g.mounts[0]=new Attachment(mr.transform);
   else if(id=="MirrorR")g.mounts[1]=new Attachment(mr.transform);
   else if(id=="Airfoil")g.mounts[2]=new Attachment(mr.transform);
#if !RR_BOT
   var ms=mr.sharedMaterials;
   for(int k=0;k<ms.Length;k++)ms[k]=ms[k]&&ms[k].name.StartsWith("Glazing")?vehicleGlass:vehicleFinish;
   mr.sharedMaterials=ms;mr.SetPropertyBlock(g.tint);
   mr.lightProbeUsage=LightProbeUsage.Off;
   mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
   if(id=="Horizon")mr.shadowCastingMode=ShadowCastingMode.Off;
#endif
  }
  for(int j=0;j<4;j++)g.brakes[j]=v.body.Find("Brake"+v.wheels[j].name.Substring(5));
  g.driver=v.body.Find("Occupant");
#if !RR_BOT
  if(!v.civil)g.hands=new[]{new Arms(v.body,"L",-1),new Arms(v.body,"R",1)};
#endif
  MountChassis(v);
  g.helmet=g.frame.Find("Helmet");
  if(g.helmet)g.helmet.SetParent(g.driver,true);
  if(local){g.VisibleDriver(false,false);g.street.enabled=false;g.far.enabled=false;}
 }
 void RigTick(){
#if !RR_BOT
  if(car==null||car.rig==null)return;
  jetLevel=MoveTowards(jetLevel,driving&&boost&&!wrecked?1:0,ChaseStep(Time.deltaTime,Time.unscaledDeltaTime)*(boost?6.2f:3.95f));
  bool first=driving&&cameraMode==1&&exitTimer<=0&&arrivalTime<=0;
  car.rig.VisibleDriver(driving,first);
  CabinTick(first);
  if(!driving){FitPreview();return;}
  float dt=Min(.075f,Time.deltaTime);
  var g=car.rig;
  float lit=MoveTowards(g.stop,brakeLevel>.001f?1:0,dt*12);
  if(lit!=g.stop){g.stop=lit;g.Sync();}
  g.Wipe(RRWeather.Wet(weather)&&insidePass<.82f,dt,actual);
  foreach(var b in commuters)Sweep(b,dt);
  foreach(var b in rivals)Sweep(b,dt);
  void Sweep(Vehicle b,float t){
   if(b.rig!=null&&b.hp>0&&(b.position-loc).sqrMagnitude<45*45)b.rig.Wipe(RRWeather.Wet(weather)&&!InShelter(b.position),t,b.rig.lastSpeed);
  }
#endif
 }
 static void Polish(Vehicle v){
  if(v.rig==null)return;
  var g=v.rig;g.soil=g.visibleSoil=g.wear=g.burn=g.spray=0;g.hit=g.hit1=g.hit2=Vector4.zero;
  g.Wire();foreach(var joint in g.mounts)joint?.Reset();
  System.Array.Clear(g.shift,0,g.shift.Length);g.distorted=null;g.Sync();
  foreach(var r in g.finishes)if(r)r.SetPropertyBlock(g.tint);
 }
}
