#if RR_VERIFY || RR_BOT
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 void VExam(){
  var f=Flat(Forward(80)).normalized;
  for(int j=0;j<3;j++){
   var p=Ground(road[Mod(80+3+j*3)]+Right(80+3+j*3)*(j==1?-3:3),.04f);
   commuters[j].Show(p,Incline(p,j==1?-f:f),0,0);
  }
 }
 void CheckNewSystems(){
  bool saved=bots; long prior=completed;
  bots=false;ClearRivals();racing=finished=false;completed=0;
  Ensure(!Accessible(1),"first zone");completed=1;Ensure(Accessible(1)&&!Accessible(2),"north unlocked");
  completed=7;Ensure(Accessible(2),"east unlocked");
  nitro=.001f;NitroInput(true,1,20,.02f);
  Reward(1,.2f);float earned=nitro;
  for(int j=0;j<240;j++)NitroInput(true,1,20,.02f);
  Ensure(!boost&&nitro==earned,"empty tank latch");
  NitroInput(false,1,20,.02f);NitroInput(true,1,20,.02f);
  Ensure(boost&&nitro<earned,"boost on new press");
  NitroInput(false,1,20,.02f);
  ResetAt(80); V f=Flat(Forward(80)).normalized,r=V.Cross(V.up,f);
  nitro=.25f;boost=false;vel=f*24;ChargeBySkill(.1f,0,0,false,false,f,0,24);
  Ensure(nitro==.25f,"no passive boost");
  ChargeBySkill(.1f,0,0,false,true,f,7,24);Ensure(nitro==.25f,"dirt");
  ChargeBySkill(.1f,0,0,false,false,f,7,24);Ensure(nitro>.25f&&skill==1,"drift");
  ResetAt(80,-3);vel=f*24;ChargeBySkill(.1f,0,0,false,false,f,0,24);Ensure(skill==2,"oncoming");
  ResetAt(80);ClearTraffic();spawnIndex=0;
  for(int i=0;i<12;i++)SpawnTraffic();
  Ensure(commuters.Count>=3,"traffic spawning");
  foreach(var v in commuters)Ensure(v.rig.panels.transform.GetComponent<MeshFilter>().sharedMesh.isReadable&&v.civil&&v.hp<1&&v.wheels.Count==4,"civilian model");
  var b=commuters[0]; actual=25;vel=f*25;
  foreach(int gap in new int[]{5,-1,-6}){
   b.Show(loc+f*gap+r*(gap==-6?1:3),Q.LookRotation(f),0,0);NearPass(b,.1f,f);
  }
  Ensure(skill==3&&b.passTime>0,"cut-in");
  HitBot(b,f,f,8);Ensure(b.hp>0&&b.hp<.3f,"civil damage");
  b.cool=0;HitBot(b,f,f,8);Ensure(b.hp==0,"civil wreck");
  ClearTraffic();spawnIndex=0;traffic=false;completed=prior;bots=saved;Repair();skillTime=0;
  Debug.Log("CHECK_TRAFFIC NITRO DISTRICTS PASS");
 }
}
#endif
