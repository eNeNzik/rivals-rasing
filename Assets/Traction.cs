using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Rivals {
 // Velocity stays in world space. Work on its tyre-frame components, then
 // integrate yaw separately so turning the wheels cannot rotate momentum.
 const float LooseLimit=TireMotion.LooseLimit;
 float breakaway,spinOut,spinStart;
 void Tyres(float dt,float gas,float turn,bool brake,bool dirt,float grade,V f,V r,ref float longitudinal,ref float lateral){
  var state=new TireMotion{vel=vel,angle=angle,spin=spin,steer=steer,slip=slip,
   spinStart=spinStart,spinOut=spinOut,breakaway=breakaway};
  state.Step(dt,gas,turn,brake,dirt,grade,f,r,ref longitudinal,ref lateral,
   Acceleration,Braking,TopSpeed,Handling,damage,frontWear,rearWear,boost,weather);
  vel=state.vel;angle=state.angle;spin=state.spin;steer=state.steer;slip=state.slip;
  spinStart=state.spinStart;spinOut=state.spinOut;breakaway=state.breakaway;slide=lateral;
 }
}
