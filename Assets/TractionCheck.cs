#if RR_VERIFY || RR_BOT
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 void CheckTyres(){
  int prior=weather;weather=0;
  void Step(float dt,bool dirt,float throttle,float hand,bool brake){
   Q q=Q.Euler(0,angle,0);
   V f=q*V.forward,r=q*V.right;
   float forward=V.Dot(vel,f),side=V.Dot(vel,r);
   Tyres(dt,throttle,hand,brake,dirt,0,f,r,ref forward,ref side);
   actual=vel.magnitude;
  }
  void StartRun(float speed,float degrees){
   angle=slip=slide=steer=spin=spinOut=breakaway=0;
   actual=speed;vel=Q.Euler(0,degrees,0)*V.forward*speed;
  }
  V reference=V.zero;
  foreach(int hz in new[]{60,15,30,120,144}){
   StartRun(8,0);
   float frameTime=1f/hz;
   V travel=V.zero;
   int n=TireMotion.Substeps(frameTime);
   for(int i=0;i<6*hz;i++)for(int step=0;step<n;step++){
    Step(frameTime/n,i>=3*hz,i<5*hz?1:-1,i<hz?0:i<2*hz?.31f:i<3*hz?-.31f:0,false);
    travel+=vel*(frameTime/n);
   }
   if(hz==60)reference=travel;
   float error=(travel-reference).magnitude;
   Ensure(error<.8f&&n>=1&&frameTime/n<=.01667f,"frame-rate travel "+hz+" "+error);
   Debug.Log($"STEP_PASS rate={hz} maxStepMs={frameTime/n*1000:F2} travelError={error:F4}");
  }
  foreach(int hz in new[]{30,60,120}){
   float dt=1f/hz;
   StartRun(TopSpeed,0);
   Step(dt,true,1,0,false);
   Ensure(actual>TopSpeed-1,"soft entry");
   for(int i=0;i<6*hz;i++)Step(dt,true,1,0,false);
   float limit=actual;
   Ensure(Abs(limit-TopSpeed*LooseLimit)<.06f,"dirt cap");
   StartRun(28,0);
   for(int i=0;i<hz/2;i++)Step(dt,false,0,0,false);
   float roadCoast=actual;
   StartRun(28,0);
   for(int i=0;i<hz/2;i++)Step(dt,true,0,0,false);
   Ensure(actual<roadCoast-1,"dirt coasting");
   float[] results=new float[2];
   for(int j=0;j<2;j++){
    bool dirt=j==1;
    StartRun(28,35);
    for(int i=0;i<hz/2;i++)Step(dt,dirt,0,0,false);
    results[j]=actual;
    Ensure(Abs(slide)<4&&actual<21.5f,"lateral grip");
    StartRun(30,0);
    for(int i=0;i<hz;i++)Step(dt,dirt,1,.4f,false);
    Ensure(spinOut==0&&actual>20,"gentle bend");
    StartRun(28,-51);spin=58;steer=1;
    for(int i=0;i<hz/4;i++)Step(dt,dirt,0,-1,false);
    Ensure(spinOut==0&&spin<0,"catch oversteer");
    StartRun(30,-51);spin=58;steer=1;
    bool rotated=false;
    for(int i=0;i<hz;i++){Step(dt,dirt,0,1,true);rotated|=spinOut!=0;}
    Ensure(rotated&&angle>50&&actual<14,"spin and scrub");
   }
   Ensure(results[1]<results[0],"loose ground drag");
   Debug.Log($"GRIP_PASS hz={hz} dirtLimit={limit*3.6f:F1} from=100.8 roadAfterHalf={results[0]*3.6f:F1} dirtAfterHalf={results[1]*3.6f:F1} spin and catch");
  }
  actual=25;spin=-56;float left=CornerOffset();spin=56;float right=CornerOffset();spin=18;
  Ensure(Abs(left+right)<.001f&&right<CornerOffset()&&CornerOffset()<0,"proportional orbit");
  weather=prior;ResetAt(80);
  Record("traction_pass","30 60 120 | dirt cap, slide, spin, recovery, camera");
 }
}
#endif
