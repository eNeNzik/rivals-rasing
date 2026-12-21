#if RR_VERIFY
using UnityEngine;
using System.Collections;
public partial class Rivals {
 IEnumerator OnlineProbe(){
  var args=System.Environment.GetCommandLineArgs();
  int ix=System.Array.IndexOf(args,"-rrnet");if(ix<0)yield break;
  holding=true;
  float before=bank;int solo=completed;
  hostAddress="127.0.0.1:"+int.Parse(args[ix+1]);netPage=2;LaunchLink("connect");
  float end=Time.realtimeSinceStartup+15;
  while(!online&&netPipe!=null&&Time.realtimeSinceStartup<end){
   NetTick();
   if(netPage==3){SendNet(new RRPacket{op="accept",pin=netPin});netPage=2;}
   yield return null;
  }
  Ensure(online,"connect "+netStatus);
  bool hybrid=localGarage;
  Ensure(hybrid==pickingGarage,"initial garage mode");
  Debug.Log("NET_UI_JOIN "+(hybrid?"hybrid":"dedicated"));
  pickingGarage=true;LeaveFrom(0);
  float start=Time.realtimeSinceStartup;
  do{
   NetTick();
   if(exitTimer>0)AnimateExit(Mathf.Min(.08f,Time.unscaledDeltaTime));
   yield return null;
  }while(online&&Time.realtimeSinceStartup<start+9&&(!driving||exitTimer>0||Time.realtimeSinceStartup<start+4));
  Ensure(online&&driving&&exitTimer==0,"drive "+netStatus);
  int prior=epoch;end=Time.realtimeSinceStartup+6;
  while(online&&epoch==prior&&Time.realtimeSinceStartup<end){
   OnlineReset(Time.unscaledDeltaTime,true);NetTick();yield return null;
  }
  Ensure(epoch>prior&&resetCool>0,"R cooldown "+epoch+" "+resetCool);
  Debug.Log("NET_UI_RESPAWN "+Vector3.Distance(loc,doors[0]));
  RequestGarage(true);end=Time.realtimeSinceStartup+4;
  while(online&&netPark&&Time.realtimeSinceStartup<end){NetTick();yield return null;}
  Ensure(!driving&&!netPark&&online!=hybrid&&netStatus=="","bank and park "+netStatus);
  if(online)Disconnect();
  Ensure(completed==solo&&bank==before,"solo save isolation");
  Debug.Log("NET_UI_PASS");
 }
}
#endif
