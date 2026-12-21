#if RR_VERIFY
using UnityEngine;
public partial class Rivals {
 void TestLap(){
  Race();countdown=0;
  for(int j=0;j<15000&&!finished;j++){
   var point=Along(dist[index]+22,1,out _);
   float err=Vector3.SignedAngle(Quaternion.Euler(0,angle,0)*Vector3.forward,point-loc,Vector3.up);
   Sim(.02f,actual<32?1:0,Mathf.Clamp(err*.084f,-1,1),false,false);
  }
  if(!finished)throw new System.Exception("Lap incomplete"); Debug.Log("SIM_LAP finished="+finished+" time="+elapsed+" checkpoint="+checkpoint+" roadindex="+index);
 }
}


#endif
