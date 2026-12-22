using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Rivals {
 // Static contacts use the existing 32 m world index. Block registers each
 // obstacle with 5 m of padding, more than the largest NPC half-diagonal.
 bool WorldContact(in TrafficBox box,bool civil,out V normal,V escaping=default,bool breakProps=false,bool ignoreLoose=false){
  normal=V.zero;
  V p=box.at;
  if(blocks.TryGetValue(Cell(Tile(p.x),Tile(p.z)),out var ids)){
   foreach(int id in ids){
    var o=barriers[id];
    if(o.level!=0&&RRGrade.Different(o.level,RRGrade.Floor(p.x,p.z,box.front.x,box.front.z)))continue;
    V d=p-o.p;
    float bound=3+o.w+o.h;
    if(Abs(d.x)>bound||Abs(d.z)>bound||broken.Count!=0&&broken.Contains(id))continue;
    if(o.h>0){
     var solid=new TrafficBox{at=o.p,front=o.forward,side=o.right,half=o.h,width=o.w};
     if(!TrafficOverlap(box,solid,false,out normal,out _))continue;
    }else{
     // Closest point on the chassis rectangle to a tree or a pole.
     float f=V.Dot(d,box.front),r=V.Dot(d,box.side);
     if(Abs(f)>=box.half+o.w||Abs(r)>=box.width+o.w)continue;
     V away=d-box.front*Clamp(f,-box.half,box.half)-box.side*Clamp(r,-box.width,box.width);
     if(away.sqrMagnitude>=o.w*o.w)continue;
     normal=away.sqrMagnitude>.000001f?away.normalized:
      box.half-Abs(f)<box.width-Abs(r)?box.front*Sign(f):box.side*Sign(r);
    }
    if(ignoreLoose&&loose.ContainsKey(id))continue;
    if(breakProps&&loose.ContainsKey(id)){
     V incoming=escaping.normalized*Max(1,box.car.roadSpeed);
     if(KnockDown(id,normal,incoming,box.car)){
      box.car.roadSpeed*=o.kind.EndsWith("lamp")?.85f:.96f;
      continue;
     }
    }
    // When rotating near a curb a corner can start inside an obstacle.
    // Permit motion out of that obstacle but check every other wall.
    if(V.Dot(escaping,normal)<=.00001f)return true;
   }
  }
  // Civilian traffic stops at a fallen prop. Racers can move it with the bumper.
  normal=V.zero;
  return civil&&FallenAt(p,box.front,box.half,box.width);
 }
 bool BlockedLane(V at,V f,float half,float width,bool civil){
  var box=new TrafficBox{at=Flat(at),front=f,side=V.Cross(V.up,f),half=half,width=width};
  return WorldContact(box,civil,out _);
 }
 // Find the last clear point along the actual requested movement. Unlike a
 // push-out, this cannot move a newly spawned car to the far side of a wall.
 bool ClipWorld(TrafficBox box,out V safe,out V normal,bool commit=false){
  V goal=box.at,move=goal-box.start;
  safe=box.start;normal=V.zero;
  int steps=Max(1,CeilToInt(move.magnitude/.4f));
  bool civil=box.car.civil;
  for(int i=1;i<=steps;i++){
   box.at=i==steps?goal:box.start+move*(i/(float)steps);
   if(!WorldContact(box,civil,out normal,move,commit&&Contesting(box.car))){
    if(commit&&!civil&&box.car.hp>0)
     PushDebris(box.car,safe,box.at,box.front,box.half,box.width,box.car.roadSpeed);
    safe=box.at;continue;
   }
   V blocked=box.at;
   for(int j=0;j<6;j++){
    box.at=(safe+blocked)*.5f;
    if(WorldContact(box,civil,out _,move))blocked=box.at;
    else safe=box.at;
   }
   return true;
  }
  return false;
 }
 // The last few centimetres at a blind corner cannot always be predicted
 // by lane planning. Stop an NPC that would move into a stationary player.
 // Keep the original collision when it is the player driving into the NPC.
 V YieldToDriver(Vehicle b,V next,ref Q pose,V f,float dt){
  if(Abs(next.y-loc.y)>4&&RRGrade.Near(loc.x,loc.z)>=0)return next;
  if((b.inEvent&&racing&&!b.done&&b.attack>0)||Flat(next-loc).sqrMagnitude>49)return next;
  var player=new TrafficBox{at=Flat(loc),start=Flat(loc)};
  player.Align(f,CarSpec);player.width+=.08f;player.half+=.08f;
  var npc=new TrafficBox{car=b,at=Flat(next),start=Flat(b.position)};
  npc.Align(Flat(pose*V.forward).normalized,Fleet[b.type]);
  if(!TrafficOverlap(npc,player,true,out V away,out float depth))return next;
  V step=npc.at-npc.start;
  if(V.Dot(vel,away)>.55f||V.Dot(step,away)>.0001f)return next;
  V correction=away*Min(depth+.008f,Max(0,-V.Dot(step,away)));
  if(depth>correction.magnitude+.001f)pose=b.body.rotation*Q.Inverse(b.correction);
  TrafficLoss(b,npc.front,correction,step+correction,dt);
  b.planTimer=0;
  return next+correction;
 }
 V WorldMove(Vehicle b,V next,Q pose,float dt){
  var box=new TrafficBox{car=b,start=Flat(b.position),at=Flat(next)};
  if((box.at-box.start).sqrMagnitude<.00000001f)return next;
  box.Align(Flat(pose*V.forward).normalized,Fleet[b.type]);
  if(!ClipWorld(box,out V safe,out V n,true))return next;
  V along=b.trackDir.sqrMagnitude>.5f?b.trackDir:box.front;
  V remaining=box.at-safe;
  // A glancing impact retains its tangent. For fallen objects only allow
  // lateral escape, and sweep the slide too so it cannot cross a second wall.
  if(n.sqrMagnitude==0)n=-along;
  V tangent=remaining-n*V.Dot(remaining,n);
  if(tangent.sqrMagnitude>.000001f&&V.Dot(tangent,remaining)>.01f*remaining.sqrMagnitude){
   var slide=box;slide.start=safe;slide.at=safe+tangent;
   if(!ClipWorld(slide,out safe,out _,true))safe=slide.at;
  }
  V correction=safe-box.at;
  TrafficLoss(b,box.front,correction,safe-box.start,dt);
  if(b.hp<=0){
   b.drift*=.57f;b.tumble*=.32f;
  }else{
   if(V.Dot(n,along)<-.55f)b.roadSpeed=0;
   b.push=0;b.planTimer=0;
  }
  safe.y=next.y;return new V(safe.x,SurfaceHeight(safe)+.02f,safe.z);
 }

#if RR_BOT || RR_VERIFY
 void CheckWorldMove(){
  int shapes=0,cases=0;
  foreach(string kind in new[]{"tree","house","rail","lamp","sign","rock"}){
   for(int id=0;id<barriers.Count;id++){
    var o=barriers[id];if(o.kind!=kind||broken.Contains(id))continue;
    V f=o.h>0?o.right:V.right;
    V from=o.p-f*(o.w+Fleet[0].half+1.1f);
    if(BlockedLane(from,f,Fleet[0].half+.2f,Fleet[0].width+.1f,true))continue;
    if(BlockedLane(from+f,f,Fleet[0].half+.07f,Fleet[0].width+.025f,true))continue;
    V target=from+f*8;
    for(int k=0;k<3;k++){
     var v=new Vehicle{type=0,trackDir=f,position=from,beforeMove=from,
      civil=k==0,inEvent=k==1,roam=k==0?1:-1,travel=50,roadSpeed=40,hp=k==2?0:1,drift=f*18};
     V p=WorldMove(v,target,Q.LookRotation(f),.05f);
     float travel=V.Dot(f,p-from);
     Ensure(travel>=-.001f&&travel<1.08f,"NPC obstacle "+kind);
     Ensure(!BlockedLane(p,f,Fleet[0].half+.07f,Fleet[0].width+.025f,v.civil),"NPC stopped short "+kind);
     Ensure(k==0?v.blockedStep>0&&v.blockedStep<=5:
      k==1?v.travel<50:v.drift.magnitude<18,"NPC cursor "+kind);
     v.position=v.beforeMove=p;
     V second=WorldMove(v,p+f*.45f,Q.LookRotation(f),.05f);
     Ensure(Flat(second-p).magnitude<.025f,"stationary queue "+kind);
     cases++;
    }
    shapes++;break;
   }
  }
  Ensure(shapes==6,"static obstacle coverage");
  bool debris=false;
  if(fallenBodies.Count==0){
   V center=XZ(512,0),from=center-V.right*5,to=center+V.right*5;
   try{
    FallenFixture(center,V.forward);
    var v=new Vehicle{position=from,beforeMove=from,trackDir=V.right,roam=1,roadSpeed=30,civil=true};
    var box=new TrafficBox{car=v,start=from,at=to};box.Align(V.right,Fleet[0]);
    Q pose=Q.LookRotation(V.right);
    V stopped=WorldMove(v,to,pose,.05f);
    Ensure(stopped.x<center.x-2.5f&&v.roadSpeed==0&&ClipWorld(box,out _,out _),"fallen sign blocks civilian and queue push");
    v.civil=false;
    Ensure(WorldMove(v,to,pose,.05f)==to&&!ClipWorld(box,out _,out _),"racers cross fallen sign");
    debris=true;
   }finally{ClearFallen();}
  }
  Debug.Log("WORLD_MOVE_PASS shapes="+shapes+" cases="+cases+" fallen="+debris);
  Record("world_move_pass","civilian, racer and wreck vs "+shapes+" prop types");
 }
#endif
}
