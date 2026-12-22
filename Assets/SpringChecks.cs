#if RR_BOT || RR_VERIFY
using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Rivals {
 void CheckSprings(){
  float smallest=10,largest=0;
  foreach(int hz in new[]{30,60,120,165}){
   var rig=new SpringRig();
   float dt=1f/hz;
   float height=0,strike=0;
   for(int n=-hz;n<=hz*2;n++){
    float z=n*dt*32;
    float y=Min(0,z)*.109f;
    V face=(V.forward+V.up*(z<0?.109f:0)).normalized;
    rig.Step(new V(0,y,z),face,32,dt,2.5f);
    height=Max(height,rig.rise);
    strike=Max(strike,rig.landing);
   }
   smallest=Min(smallest,height);largest=Max(largest,height);
   Ensure(strike>.15f&&rig.rise==0&&Abs(rig.bounce.value)<.0001f,"landing "+hz+" k="+strike+" peak="+height+" y="+rig.rise+" rebound="+rig.bounce.value);
   for(int j=0;j<hz;j++){
    float a=(float)j/hz;
    rig.Step(new V(0,0,64+a*(32-5*a)),new V(Sin(.53f*a),0,Cos(.53f*a)),32-10*a,dt,2.58f);
   }
   Ensure(rig.pitch.value>.47f&&rig.roll.value>1.03f,"pitch/roll sign "+hz);
   rig.Step(new V(-510,175,6183),V.back,0,dt,2.7f);
   Ensure(rig.rise==0&&rig.roll.value==0&&rig.pitch.value==0,"no teleport rebound");
   Debug.Log($"RR_RIDE rate={hz} air={height:F4} impact={strike:F3}");
  }
  Ensure(smallest>.43f&&largest<.88f&&largest-smallest<.103f,"takeoff variance "+smallest+"/"+largest);
 }
}
#endif
