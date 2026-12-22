using UnityEngine;
using static UnityEngine.Mathf;
using Q=UnityEngine.Quaternion;
using V=UnityEngine.Vector3;
public partial class Rivals {
 double gridReachedAt;
 int stripeDecimetres;
 bool onlineApproach;
 void GridClock(RRPacket p){
  if(p.v!=stripeDecimetres&&p.v>0&&p.v*.1f<Current.distance[Current.Gate(1)]){
   stripeDecimetres=p.v;
   PositionStripe(p.v*.1f);
  }
  if(!netWaiting||p.cool<=0||p.amount>0||!float.IsFinite(p.cool)||!double.IsFinite(p.stamp)){
   if(onlineApproach){
    onlineApproach=false;arrivalTime=0;chaseReady=false;
    brakeLevel=actual=0;vel=V.zero;gridReachedAt=0;
   }
   return;
  }
  if(!onlineApproach){
   shootSide=OrbitSpace(1)>=OrbitSpace(-1)?1:-1;
   shake=jetLevel=0;spin=0;chaseReady=false;onlineApproach=true;
  }
  gridReachedAt=p.stamp+Min(p.cool,Arrival);
  countdown=0;
 }
 // Reuse the same server cursor for the local car and all other cars
 // until the light turns green. Inputs cannot move the field early.
 void FollowGrid(RRCar self,float dt){
  if(!netWaiting||pendingJump!=null||!racing||self.race!=active+1||
     !self.protectedGrid||!historyByCar.TryGetValue(userId,out var trail))return;
  if(onlineApproach)arrivalTime=Clamp((float)(gridReachedAt-playback.cursor),.0001f,Arrival);
  var pose=trail.Sample(playback.cursor);
  if(!float.IsFinite(pose.x+pose.z+pose.yaw+pose.speed+pose.steering)||Flat(pose.point-loc).sqrMagnitude>64*64)return;
  var prior=loc;
  angle=pose.yaw;V f=Q.Euler(0,angle,0)*V.forward;
  loc=DrivenPoint(pose.point,f,.04f,self.level);
  dt=Clamp(dt,.00001f,.15f);
  actual=Clamp(pose.speed,0,15);vel=f*actual;
  brakeLevel=pose.braking?1:0;
  SettleRide(f,dt);
  float wheelSpeed=Min(15,Flat(loc-prior).magnitude/dt);
  ShowOnWheels(wheelSpeed,Clamp(pose.steering,-32,32),dt);
 }
 void ResetApproach(){
  onlineApproach=false;gridReachedAt=0;arrivalTime=0;stripeDecimetres=0;
 }
 void LeaveGrid(RRPacket p){
  if(!p.listed||!float.IsFinite(p.x+p.z+p.yaw)||Flat(XZ(p.x,p.z)-loc).sqrMagnitude>64*64)return;
  var dir=Q.Euler(0,p.yaw,0)*V.forward;
  var pt=DrivenPoint(XZ(p.x,p.z),dir,.04f,p.tier);
  Reconcile(pt,p.yaw,true);
  actual=brakeLevel=0;vel=V.zero;
 }
}
