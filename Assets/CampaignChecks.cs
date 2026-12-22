#if RR_BOT || RR_VERIFY
using UnityEngine;
using FormattableString=System.FormattableString;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Rivals {
 // The simulator and the filmed lap exercise identical inputs.
 void ChoosePace(ref int cursor,out float gas,out float turn,out float across){
  var road=Current;
  var path=road.path;
  while(cursor<path.Length-2&&Flat(loc-path[cursor+1]).sqrMagnitude<Flat(loc-path[cursor]).sqrMagnitude)cursor++;
  V f=Flat(path[cursor+1]-path[cursor]).normalized;
  float s=road.distance[cursor]+V.Dot(loc-path[cursor],f);
  across=V.Dot(loc-path[cursor],V.Cross(V.up,f));
  V nose=Quaternion.Euler(0,angle,0)*V.forward;
  float look=Clamp(3.9f+actual*.46f,5,19);
  var target=EventPoint(s+look,0,out _);
  if(s+look>road.Length)target+=f*(s+look-road.Length);
  float aim=V.SignedAngle(nose,Flat(target-loc),V.up);
  turn=Clamp((aim-spin*.098f)*.083f,-1,1);
  float v=Min(34.5f,road.CornerSpeed(s+2)*.89f);
  if(Abs(across)>3.9f)v=Min(v,12);
  if(Abs(aim)>35)v=Min(v,7.2f);
  gas=actual>v+.82f?-1:actual>v?0:1;
 }
#if RR_BOT
 // Only pedals and steering. No snapping to the course, setting velocity,
 // skipping rings or bypassing world contacts. Track the actual trace.
 bool FollowStage(int id){
  Begin(id);countdown=0;
  var road=Current;
  int cursor=0,gate=1;
  float err=0,still=0,maximum=0,speed=0;
  int steps=0;
  for(int tick=0;tick<Max(18000,road.Length*6)&&racing;tick++){
   ChoosePace(ref cursor,out float gas,out float turn,out float across);
   maximum=Max(maximum,Abs(across));
   Fall(.02f);Sim(.02f,gas,turn,false,false);
   speed+=actual;steps++;
   err=across;
   if(gate!=checkpoint){gate=checkpoint;still=0;}
   if((still+=.02f)>42)break;
  }
  bool ok=finished&&passed&&!wrecked;
  string report=FormattableString.Invariant($"DRIVEN {(ok?"ok":"FAILED")} model={selected} id={id} length={road.Length:F1} sec={elapsed:F2} target={road.seconds} checkpoints={gate-1}/{road.gates} max={maximum:F2} wear={damage:F2} mean={speed/Max(1,steps):F1} at={cursor} x={loc.x:F2} z={loc.z:F2} side={err:F1} name={road.name}");
  Debug.Log(report);Record(ok?"route_ok":"route_failed",report);
  if(racing)racing=false;
  return ok;
 }
 void TestCampaign(){
  string[] flags=System.Environment.GetCommandLineArgs();
  int Arg(string key,int otherwise){int at=System.Array.IndexOf(flags,key);
   return at>=0&&at+1<flags.Length?int.Parse(flags[at+1]):otherwise;}
  int model=Arg("-model",0),first=Arg("-first",LegacyEvents),last=Arg("-last",meets.Length-1),bad=0;
  owned=(1<<Fleet.Length)-1;traffic=bots=false;home=0;weather=Arg("-sky",0);
  SelectCar(model);Drive();
  CheckUnlocks();
  Ensure(completed==EventMask&&ReadProgress(unchecked((int)completed),(int)(completed>>32))==EventMask,"campaign mask");
  Ensure(ReadProgress(63,0)==63&&ReadProgress(unchecked((int)Bit(31)),0)==Bit(31),"legacy mask");
  Ensure(JsonUtility.FromJson<RRPacket>(JsonUtility.ToJson(new RRPacket{mask=EventMask})).mask==EventMask,"network mask");
  ToGarage();
  if(System.Array.IndexOf(flags,"-field")>=0){
   SoloField(first,last,Arg("-level",1),Arg("-hz",60),Arg("-post",0)!=0,Arg("-watch",-1));return;
  }
  for(int i=first;i<=last;i++){
   Drive();if(!DriveEvent(i))bad++;ToGarage();
  }
  Ensure(bad==0&&logErrors==0,$"campaign model {model} failures={bad} errors={logErrors}");
  Debug.Log($"CAMPAIGN_PASS model={model} first={first} last={last}");
  Application.Quit(0);
 }
#endif
}
#endif
