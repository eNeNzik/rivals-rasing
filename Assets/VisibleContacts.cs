using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 // During playback the body being drawn can be well behind its latest
 // packet. Use the SAME two poses for the tyre animation and the sweep.
 struct SeenBody {
  public RRCar source;
  public Vehicle vehicle;
  public V start,end,raw,velocity,forward;
 }
 readonly List<SeenBody> trafficInReach=new List<SeenBody>(12);
 int clientLayers;
 bool localGhost;
 float touchStart,touchEnd,nextImpactReport;
 int lastSoundId;
 float lastSoundAt=-1;
 V soundDirection;
 void SeeBody(RRCar c,Vehicle b,NetworkPose sample,V facing,ref V pt,float dt){
  if(clientLayers==0||c.ghost||netWaiting||pendingJump!=null||exitTimer>0||Flat(pt-loc).sqrMagnitude>49*49){
   b.predictShift=V.zero;b.seenWarp=-1;return;
  }
  V old=b.position,raw=pt;
  bool jumped=b.seenWarp!=c.warp||Flat(old-pt).sqrMagnitude>Pow(5+Max(36,sample.speed*1.5f)*dt,2);
  b.seenWarp=c.warp;
  if(jumped){old=pt;b.predictShift=V.zero;}
  else b.predictShift*=Exp(-Min(dt,.2f)*18);
  pt+=b.predictShift;
  V motion=facing*(sample.reverse?-sample.speed:sample.speed);
  if(!jumped&&dt>.0001f&&dt<.24f){
   V live=Flat(pt-old)/dt;
   if(c.hp<=0||Abs(sample.drift)>3||sample.speed<1)motion=V.ClampMagnitude(live,Max(17,sample.speed+6));
  }
  trafficInReach.Add(new SeenBody{source=c,vehicle=b,start=Flat(old),end=Flat(pt),raw=Flat(raw),velocity=motion,forward=facing});
 }
 RRPacket Movement(string action,V point,float speed){
  return new RRPacket{op=action,seq=++serialNet,x=point.x,z=point.z,yaw=Repeat(angle,360),speed=speed,
    hp=1-damage,nos=nitro,flag=!LooseRoad(point),steering=steer*24,boost=boost,braking=brakeLevel>.1f,
    reverse=V.Dot(vel,Q.Euler(0,angle,0)*V.forward)<-.1f,drift=Clamp(slide*1.7f,-32,32)};
 }
 bool AlreadyHeard(RRPacket hit,V normal){
  if(lastSoundAt+Max(.23f,Min(.63f,.165f+ping*.001f))<Time.realtimeSinceStartup||V.Dot(soundDirection,normal)<.53f)return false;
  if(hit.n!=0&&hit.n!=lastSoundId)return false;
  lastSoundAt=-1;return true;
 }
 void TouchFeedback(SeenBody body,V normal,float closing){
  var c=body.source;float now=Time.realtimeSinceStartup;
  if(closing<=1||now<body.vehicle.reportAt||now<nextImpactReport)return;
  body.vehicle.reportAt=now+.32f;nextImpactReport=now+.0625f;
  if(netPipe!=null){
   // Report a candidate and the last visible server time, not remote
   // health. The server accounts for the local displacement exactly once.
   var m=Movement("touch",loc,vel.magnitude);
   m.n=c.id;m.k=c.warp;m.contactX=body.raw.x;m.contactZ=body.raw.z;m.stamp=playback.cursor;
   SendNet(m);
  }
  if(closing<=2||now<body.vehicle.soundAt)return;
  body.vehicle.soundAt=now+.55f;
  shake=Max(shake,Clamp(closing*.006f,.04f,.2f));
  lastSoundAt=now;lastSoundId=c.id;soundDirection=normal;
  Cue(0,Clamp01(closing/22));
  Record("visible_contact",c.kind+" / "+RoundToInt(closing*3.6f)+" km/h");
 }
 void VisibleContacts(V previous,V f){
  if(clientLayers==0||localGhost||trafficInReach.Count==0||netWaiting||exitTimer>0||netPark||wrecked)return;
  int race=racing?active+1:0;
  var me=new TrafficBox{start=Flat(previous),front=f,side=V.Cross(V.up,f),half=CarSpec.half+.06f,width=CarSpec.width};
  int plane=PlaneId(loc,f);
  // A second pass keeps a multi-car pileup from undoing the first stop.
  for(int pass=0;pass<2;pass++){
   bool moved=false;
   for(int j=0;j<trafficInReach.Count;j++){
    var v=trafficInReach[j];var c=v.source;var other=v.vehicle;
    if((clientLayers&RRTouch.Layer(race,c.race,0,c.kind,c.hp<=0))==0||
       RRGrade.Different(plane,c.level)||Abs(loc.y-other.position.y)>4)continue;
    var spec=Fleet[other.type];
    V start=V.Lerp(v.start,v.end,touchStart),end=V.Lerp(v.start,v.end,touchEnd);
    var box=new TrafficBox{start=start,at=end,front=v.forward,side=V.Cross(V.up,v.forward),
     half=other.civil?other.halfBody:spec.half+.06f,width=other.civil?other.sideBody:spec.width};
    me.at=Flat(loc);
    if((end-me.at).sqrMagnitude>49&&(me.start-start).sqrMagnitude>49&&(me.at-me.start+start-end).sqrMagnitude<16)continue;
    if(!TrafficOverlap(me,box,pass==0,out V normal,out float depth))continue;
    float approach=Max(0,-V.Dot(vel,normal)),speed=Max(0,V.Dot(v.velocity-vel,normal));
    bool protectedOther=c.door>0||c.protectedGrid;
    bool head=V.Dot(f,v.forward)<-.68f&&-V.Dot(f,normal)>.43f&&V.Dot(v.forward,normal)>.43f;
    if(pass==0){
     TouchFeedback(v,normal,speed);
     float now=Time.realtimeSinceStartup;
     float kick=other.kickAt>now?Min(approach,speed):RRTouch.Kick(speed,approach,protectedOther,head);
     if(speed>1)other.kickAt=now+.24f;
     vel=V.ClampMagnitude(vel+normal*kick,Max(TopSpeed+9,actual));
    }
    float a=Max(0,V.Dot(me.start-me.at,normal)),b=Max(0,V.Dot(end-start,normal));
    float share=protectedOther?1:a+b>.0001f?a/(a+b):.5f;
    V before=loc;
    loc+=normal*((depth+.012f)*share);
    if((loc-before).sqrMagnitude>.000001f&&!ResolveBarriers(f,before))loc=before;
    // The local chassis must not be drawn on the far side of a freshly
    // separated bumper during reconciliation. Keep tangential easing.
    drawResidual-=normal*Min(0,V.Dot(drawResidual,normal));
    float rest=Max(0,depth+.012f-V.Dot(loc-before,normal));
    if(rest>0&&!protectedOther){
     V shift=V.ClampMagnitude(other.predictShift-normal*rest,4.5f)-other.predictShift;
     other.predictShift+=shift;
     v.start+=shift;v.end+=shift;trafficInReach[j]=v;
     other.position+=shift;other.body.position=other.position;
    }
    moved=true;
   }
   if(!moved)break;
  }
 }
}
