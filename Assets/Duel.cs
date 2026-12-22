using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals{
 float frontWear,rearWear,leftWear,rightWear;
 bool wentOut;
 void Incident(float axle,V normal,V forward,float force){
  var side=V.Dot(normal,V.Cross(V.up,forward));
  if(Abs(side)>.65f){
   if(side>0)leftWear=Clamp01(leftWear+.35f*force);
   else rightWear=Clamp01(rightWear+.35f*force);
  }else if(axle>0)frontWear=Clamp01(frontWear+force*.55f);
  else rearWear=Clamp01(rearWear+force*.5f);
 }
 readonly System.Collections.Generic.List<Vehicle> salvage=new System.Collections.Generic.List<Vehicle>();
 void MoveWreck(Vehicle b,float dt,V f,V r){
  b.cool=Max(0,b.cool-dt);
  b.moveSeconds=dt;Burn(b,dt);V p=b.body.position;
  bool pushed=b.bumperPressure>0;
  b.bumperPressure=Max(0,b.bumperPressure-dt);
  if(b.drift.sqrMagnitude>.001f||Abs(b.tumble)>.05f||pushed){
   float slideBefore=WreckSkid(b);
   b.heading=Q.Euler(0,b.tumble*dt,0)*b.heading;
   b.tumble=MoveTowards(b.tumble,0,dt*104);
   // At walking speed, let the engine push against rolling resistance.
   // Using the full skid drag here cancelled each frame's small impulse.
   float drag=pushed?Lerp(1.1f,10.8f,InverseLerp(2,5,b.drift.magnitude)):10.8f;
   b.drift=V.MoveTowards(b.drift,V.zero,dt*drag);
   V to=p+b.drift*dt;

   p=b.civil?new V(to.x,SurfaceHeight(to)+.02f,to.z):Ground(to,.034f);
   Q pose=Incline(p,b.heading);
   p=WorldMove(b,p,pose,dt);
   CivilSkid(b,p,pose,slideBefore,WreckSkid(b));
   b.Show(p,pose,0,0);
  }
  V delta=Flat(loc-p);
  if(delta.sqrMagnitude<40)ContactBot(b,delta,f,r,b.heading,b.drift);
 }
 void ClearRivals(){
  if(!driving){foreach(var w in salvage){if(w.bent)Destroy(w.bent);Destroy(w.body.gameObject);}salvage.Clear();}

  foreach(var b in rivals){if(driving&&b.hp<=0){salvage.Add(b);continue;}if(b.bent)Destroy(b.bent);Destroy(b.body.gameObject);}
  rivals.Clear();
 }
 void HitBot(Vehicle b,V normal,V dir,float speed,bool remote=false,float loss=-1){
  if(b.cool>0||speed<2.5f||b.hp<=0)return;
  b.cool=.72f;b.attack=0;
  float amount=loss>=0?Clamp01(loss):Clamp01(.1f+speed*.022f);
  b.hp=Max(0,b.hp-amount*(b.civil?1.28f:1));b.stagger=.6f+amount;
  b.push=Clamp(V.Dot(normal,V.Cross(V.up,dir))*2.8f,-2.5f,2.5f)*(b.civil?.5f:.68f);
  b.heading=dir;
  var nose=V.Dot(dir,normal);
  Dent(b,ref b.bent,ref b.original,normal,dir,Abs(nose)>.5f?-Sign(nose)*Fleet[b.type].axle:0,Clamp01(speed/19),1-b.hp);
  if(b.hp<=0)b.burn=20;
  if(remote)return;
  Record(b.civil?"traffic_hit":"ram",b.civil?("civil "+b.type):Fleet[b.type].model+" hp="+CeilToInt(b.hp*100));
  if(b.hp<=0){Cue(1,.72f);Notify(b.civil?T("Ви розбили цивільного","You wrecked a civilian"):T("Ви розбили гонщика","You wrecked a racer"),Warn,Fire);}
  else if(!b.civil)Notify(T("ТАРАН   /   ","RAM   /   ")+CeilToInt(b.hp*100)+"%");
 }
 void Opponent(Vehicle b,float dt,V f,V r,float progress){
  if(b.hp<=0){MoveWreck(b,dt,f,r);return;}
  b.moveSeconds=dt;
  b.cool=Max(0,b.cool-dt);b.stagger=Max(0,b.stagger-dt);b.think-=dt;b.attack=Max(0,b.attack-dt);
  V delta=Flat(loc-b.body.position);
  V dir=Flat(b.body.rotation*Q.Inverse(b.correction)*V.forward).normalized,across=V.Cross(V.up,dir);
  float ahead=V.Dot(delta,dir),side=V.Dot(delta,across);
  bool competing=racing&&Contesting(b);
  if(!competing||actual<5)b.attack=0;
  b.huntDelay=Max(0,b.huntDelay-dt);
  if(difficulty==2&&competing&&b.stagger<=0&&b.cool<=0&&b.huntDelay<=0&&actual>6&&elapsed>2.6f&&ahead> -4.4f&&ahead<15&&Abs(side)<8.5f&&V.Dot(f,dir)>.67f){
   // Match speed while moving across, then close the last car length.
   b.attack=1.32f;b.huntDelay=3.3f;b.think=3.3f;b.opponent=null;
   Record("bot_attack",Fleet[b.type].model);
  }
  if(competing&&b.think<=0&&!b.leaving){
   b.think=difficulty==2?.56f+Random.value*.94f:1.3f+Random.value*1.7f;
   if(difficulty==1&&b.cool<=0&&b.stagger<=0&&actual>6&&elapsed>4&&delta.sqrMagnitude<13*13&&ahead> -1.5f&&ahead<12&&V.Dot(f,dir)>.5f&&Random.value<.30f){
    b.attack=1.16f;b.think=difficulty==1?6.5f:2.55f;Record("bot_attack",Fleet[b.type].model);
   }
  }
  if(delta.sqrMagnitude>22*22)b.attack=0;
  bool competition=Contesting(b);
  float v=b.pace*(racing&&competition?Clamp01(elapsed/6.7f):1);
  bool expert=difficulty==2&&competition&&racing;
  if(!expert){b.burst=b.driftYaw=b.extraSpeed=0;b.sliding=false;}
  if(b.roam<0){
   EventPoint(b.travel+36,0,out var nextHeading,competition);
   float corner=V.SignedAngle(dir,nextHeading*V.forward,V.up);
   if(expert){
    EventPoint(b.travel,0,out var tangent,true);
    corner=V.SignedAngle(tangent*V.forward,nextHeading*V.forward,V.up);
    v=BoostAI(b,dt,corner,v);
   }
   v*=Lerp(1,.69f,InverseLerp(9,36,Abs(corner)));
  }else v=b.leaving?32:Min(v,23+difficulty*4);
  if(b.attack>0){
   if(expert){
    float closing=ahead>4.1f?Clamp((ahead-3.1f)/Max(.24f,(Abs(side)-1.45f)/7.7f),4,13):ahead< -2?-3.2f:2.7f;
    v=Clamp(V.Dot(vel,dir)+closing,Max(8,v*.69f),b.pace+12);
   }else v=Min(b.pace+15,Max(v,actual+8));
  }
  float duelOffset=0;
  if(expert&&b.attack<=0&&b.stagger<=0&&b.cool<=0&&elapsed>8&&delta.sqrMagnitude>17*17){
   if(b.opponent==null&&elapsed>b.nextDuel){
    b.nextDuel=elapsed+1.5f;
    foreach(var other in rivals){
     float lead=other.travel-b.travel;
     if(other==b||other.hp<=0||other.done||other.cool>0||other.stagger>0||other.opponent!=null||other.attack>0||lead<-.75f||lead>8.5f||other.pace>=b.pace)continue;
     if(Abs(other.offset-b.offset)>6)continue;
     b.opponent=other;b.nextDuel=elapsed+18;break;
    }
   }
   var foe=b.opponent;
   if(foe!=null){
    V gap=Flat(foe.body.position-b.body.position);
    float lead=V.Dot(gap,dir),flank=V.Dot(gap,across);
    if(foe.hp<=0||foe.cool>0||foe.done||elapsed>b.nextDuel-16.35f||lead< -1.5f||gap.sqrMagnitude>14*14)b.opponent=null;
    else if(Abs(lead)<4.25f&&Abs(flank)<Fleet[b.type].width+Fleet[foe.type].width+.16f){
     V normal=lead>2.5f?dir:across*(flank<0?-1:1);
     float strike=Clamp(v-foe.pace+5.2f,5.2f,9.7f);
     HitBot(foe,normal,dir,strike,true);
     if(foe.hp<=0)foe.drift=V.ClampMagnitude(dir*v*.52f+normal*3,15.5f);
     b.push=-Sign(flank)*.85f;b.cool=.84f;b.opponent=null;
     Record("ai_duel",Fleet[b.type].model+" / "+Fleet[foe.type].model);
    }else{
     duelOffset=Clamp(foe.offset-b.offset,-6,6);
     v=Min(v+2,foe.pace+6);
    }
   }
  }else b.opponent=null;
  v*=Lerp(.54f,1,b.hp)*(1-.58f*Clamp01(b.stagger));
  float roadWidth=b.roam>=0?routes[b.roam].width:Current.WidthAt(b.travel);
  float limit=b.roam>=0||competition&&active!=0?roadWidth-1.35f:6.3f;
  float predict=difficulty==2?Clamp(V.Dot(vel,across)*.24f,-1.7f,1.7f):0;
  float target=b.attack>0?b.offset+side+predict:b.opponent!=null?b.offset+duelOffset:b.lane+Sin(b.travel*.012f)*.45f-b.driftYaw*.083f;
  if(competition&&Current.pace!=null)v=Min(v,Current.CornerSpeed(b.travel));
  PlanTraffic(b,dt,roadWidth,ref target,ref v,competition);
  if(b.escapeTime>0||b.roam>=0&&target>limit)limit=Max(limit,Abs(target));
  if(competition)limit=Max(roadWidth-Fleet[b.type].width-.09f,Abs(target));
  float goal=Clamp(target+b.push,-limit,limit);
  if(competition){
   int node=Current.Gate(b.nextRing);
   float reach=Current.distance[node]-b.travel;
   if(reach<Clamp(v*.82f,14,31)){
    float width=Current.width[node]+(b.passing?.39f:-.1f);
    goal=Clamp(goal,-width,width);
   }
  }
  bool dirt=competition&&LooseRoad(b.position);
  float travel=dirt?DirtDrive(b,goal,ref v,dt):SteerLane(b,goal,v,dt);
  b.onDirt=dirt;
  b.push=MoveTowards(b.push,0,dt*1.65f);
  V p;Q rot;
  if(b.roam>=0){
   p=Cruise(b,travel,out rot);
  }else{
   b.travel+=travel;
   if(competition)b.travel=Min(b.travel,Current.distance[Current.Gate(b.nextRing)]);
   p=EventPoint(b.travel,b.offset,out rot,competition);
   b.trackDir=Flat(rot*V.forward).normalized;
  }
  p=v<=.001f?b.position:V.MoveTowards(b.position,p,dt*(v+3));
  Q smooth=SteeringPose(b,p,rot,dt);
  p=YieldToDriver(b,p,ref smooth,f,dt);
  p=WorldMove(b,p,smooth,dt);
  V moved=Flat(p-b.position)/Max(dt,.001f);
  if(b.stagger>.12f)CivilSkid(b,p,smooth,InverseLerp(.12f,.72f,b.stagger+dt),InverseLerp(.12f,.72f,b.stagger));
  b.Show(p,smooth,moved.magnitude,b.wheelSteer,dt);
  delta=Flat(loc-p);
  if(delta.sqrMagnitude<40)ContactBot(b,delta,f,r,Flat(smooth*V.forward).normalized,moved);
 }
 void ContactBot(Vehicle b,V delta,V f,V r,V dir,V velocity){
  if(RRGrade.Near(loc.x,loc.z)>=0&&Abs(loc.y-b.position.y)>4)return;
  // Minimum overlap on both cars' local axes.
  V across=V.Cross(V.up,dir),normal=V.zero;
  float depth=100;
  bool Axis(V a){
   float reach=(CarSpec.half+.06f)*Abs(V.Dot(a,f))+CarSpec.width*Abs(V.Dot(a,r))
     +(Fleet[b.type].half+.06f)*Abs(V.Dot(a,dir))+Fleet[b.type].width*Abs(V.Dot(a,across));
   float gap=V.Dot(a,delta),d=reach-Abs(gap);
   if(d<depth){depth=d;normal=a*Sign(gap);}
   return d>0;
  }
  if(!Axis(f)||!Axis(r)||!Axis(dir)||!Axis(across))return;
  float closing=V.Dot(velocity-vel,normal);
  bool dead=b.hp<=0;
  float front=-V.Dot(f,normal),theirFront=V.Dot(dir,normal);
  bool nose=front>.56f&&V.Dot(vel,f)>2.4f;
  bool counter=(theirFront>.56f||V.Dot(delta,dir)>Fleet[b.type].axle*.9f&&theirFront>-.1f)&&V.Dot(velocity,dir)>2;
  bool head=V.Dot(dir,f)<-.68f&&front>.43f&&theirFront>.43f;
  float shove=-V.Dot(vel,normal);
  bool side=!counter&&Abs(front)<.71f&&shove>1.05f&&shove>V.Dot(velocity,normal);
  // The pair cooldown prevents a sustained shove from counting every
  // frame. A prior scrape against a different object cannot cancel this hit.
  if(!dead&&b.civil){
   if(closing>=3.8f&&b.cool<=0){
    Impact(closing,normal,f,Clamp(-V.Dot(delta,f),-CarSpec.axle,CarSpec.axle),head?"head_on":"traffic",true);
    HitBot(b,-normal,dir,closing);
    if(head&&closing>34)damage=Clamp01(damage+InverseLerp(34,70,closing)*.64f);
    if(b.hp<=0)b.drift=Flat(velocity)*.52f;
   }
  }else if(closing>(side?1.15f:2.5f)&&b.cool<=0){
   bool strike=!dead&&(head||!counter&&(nose||side));
   if(strike){HitBot(b,-normal,dir,side?Max(4,closing*1.6f):closing);Cue(0,Clamp01(closing/17));}
   if(head||!strike){
    bool aggressive=b.attack>0&&!dead;
    Impact(aggressive?Max(10,closing*1.4f):side||counter?Max(5,closing):closing,normal,f,Clamp(-V.Dot(delta,f),-CarSpec.axle,CarSpec.axle),dead?"wreck":head?"head_on":"opponent");
    b.cool=.81f;b.attack=0;
    if(aggressive)Record("bot_ram",Fleet[b.type].model);
   }
   if(head&&!dead&&closing>34)damage=Clamp01(damage+InverseLerp(34,70,closing)*.64f);
   if(!dead&&b.hp<=0){
    b.drift=Flat(velocity)*.52f;
    if(head)Notify(T("Ви розбили гонщика","You wrecked a racer"),Warn,Fire);
   }
  }
  if(closing>0){
   bool pushing=dead&&shove>0&&closing<2.5f;
   float impulse=closing*(pushing?.5f:head?.63f:dead?.52f:counter?.84f:.56f);
   vel+=normal*impulse;
   if(b.hp<=0){
    // Wrecks scrub speed on locked wheels. A single free slide
    // from the cap covers at most 11.2 m, even after a motorway impact.
    float spinKick=V.Cross(delta,normal).y*impulse;
    if(pushing)b.bumperPressure=.09f;
    b.drift=V.ClampMagnitude(b.drift-normal*(pushing?impulse:impulse*.5f),15.5f);
    b.tumble=Clamp(b.tumble+spinKick*2.5f,-72,72);
   }
  }
  var option=loc+normal*(depth+.002f);
  if(!Penetration(option,f,out _,out _,out _))loc=option;
 }
 readonly Rect[] shownBars=new Rect[110];
 readonly Vehicle[] nameOrder=new Vehicle[110];
 readonly float[] nameDepth=new float[110];
 // Only request a scene depth texture when the driving HUD may need it.
 void TagDepth(){
  bool needed=false;
  if(driving&&!paused&&!settings&&!mapOpen&&!wrecked){
   foreach(var b in rivals){
    if(b.hp>0&&b.body.gameObject.activeSelf&&(b.position-cam.transform.position).sqrMagnitude<138*138){
     needed=true;break;
    }
   }
  }
  var mode=needed?DepthTextureMode.Depth:DepthTextureMode.None;
  if(cam.depthTextureMode!=mode)cam.depthTextureMode=mode;
 }
 void HealthBars(){
  if(!draw)return;
  int n=0,count=0;
  float scale=Min(cam.pixelWidth/1600f,cam.pixelHeight/900f);
  foreach(var b in rivals){
   if(!b.body.gameObject.activeSelf||b.hp<=0||n>=nameOrder.Length)continue;
   V v=cam.WorldToViewportPoint(b.position+b.body.up*b.roofHeight*.74f);
   if(v.z<.12f||v.z>114||v.x<-.035f||v.x>1.035f||v.y<-.07f||v.y>1.08f)continue;
   int j=n++;
   while(j>0&&v.z<nameDepth[j-1]){nameDepth[j]=nameDepth[j-1];nameOrder[j]=nameOrder[j-1];j--;}
   nameOrder[j]=b;nameDepth[j]=v.z;
  }
  if(n==0)return;
  dials.EnableKeyword("RR_TAG");
  for(int i=0;i<n;i++){
   var b=nameOrder[i];nameOrder[i]=null;
   V roof=b.position+b.body.up*b.roofHeight;
   V v=cam.WorldToViewportPoint(roof);
   float depth=nameDepth[i],s=Lerp(1,.57f,InverseLerp(5,66,depth));
   float w=Max(83,b.tag.width*1.09f+5)*s,h=(b.tag.Two?50:32)*s;
   float x=800+(v.x-.5f)*cam.pixelWidth/scale,y=450+(.5f-v.y)*cam.pixelHeight/scale;
   float left=800-cam.pixelWidth*.5f/scale,top=450-cam.pixelHeight*.5f/scale;
   if(depth>12&&(x<left||x>1600-left||y<top||y>900-top))continue;
   x=Clamp(x,left+3+w*.5f,1597-left-w*.5f);
   y=Clamp(y-1.5f*s,top+h+3,897-top);
   Rect box=new Rect(x-w*.5f,y-h,w,h);
   // Never stack a tag on top of an unrelated car. At a crowded merge
   // only the closest tag in the same screen space gets the slot.
   bool overlaps=false;
   for(int k=0;k<count;k++)if(shownBars[k].Overlaps(box)){overlaps=true;break;}
   if(overlaps)continue;
   shownBars[count++]=box;
   V aim=roof-b.body.up*(b.roofHeight*.26f);
   V uv=cam.WorldToViewportPoint(aim);
   V eye=cam.transform.forward;
   float hull=Abs(V.Dot(b.body.forward,eye))*Fleet[b.type].half+
      Abs(V.Dot(b.body.right,eye))*Fleet[b.type].width+Abs(V.Dot(b.body.up,eye))*.67f;
   float radius=cam.WorldToViewportPoint(aim+cam.transform.right*.44f).x-uv.x;
   dials.SetVector("_TagProbe",new Vector4(Clamp01(uv.x),Clamp01(uv.y),Max(.01f,uv.z-hull-.15f),radius));
   Color c=b.attack>0||b.hp<.3f?Fire:b.hp<.6f?Gold:Mint;
   void Print(string text,float cx,float top,float width,int font,Color tint){
    int size=RoundToInt(font*s);
    Label(cx-width*.5f+1,top+1.5f,width,23*s,text,size,Deep,true,M);
    Label(cx-width*.5f,top,width,23*s,text,size,tint,true,M);
   }
   Print(b.tag.first,x,box.y-2*s,w,18,White);
   if(b.tag.Two)Print(b.tag.second,x,box.y+16*s,w,18,White);
   float line=box.yMax-6*s;
   Fill(x-40*s,line,45*s,3.4f*s,Alpha(Deep,.78f));Fill(x-40*s,line,45*b.hp*s,2.8f*s,c);
   Print(CeilToInt(b.hp*100)+"%",x+24*s,line-10*s,34*s,12,c);
   if(b.attack>0)Icon(Warn,x,box.y-12*s,20*s,Fire);
  }
  dials.DisableKeyword("RR_TAG");
 }
}
