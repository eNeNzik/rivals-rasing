#if RR_VERIFY
using UnityEngine;
using System.Collections;
public partial class Rivals {
 IEnumerator OnlineProbe(){
  var args=System.Environment.GetCommandLineArgs();
  int ix=System.Array.IndexOf(args,"-rrnet");if(ix<0)yield break;
  holding=true;
  float before=bank;int solo=completed;
  netHistoryTest=true;history=new ServerList();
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
  // Drive out and back along the lane to earn CR through the normal protocol.
  Vector3 origin=loc,forward=Quaternion.Euler(0,angle,0)*Vector3.forward;
  float travel=0;
  while(online&&travel<26){
   float step=Mathf.Min(26-travel,Mathf.Min(.05f,Time.unscaledDeltaTime)*12);
   travel+=step;actual=12;loc=origin+forward*Mathf.Min(travel,26-travel);
   validCash+=step*.053f;NetTick();yield return null;
  }
  actual=0;end=Time.realtimeSinceStartup+.5f;
  while(online&&Time.realtimeSinceStartup<end){NetTick();yield return null;}
  float earned=Mathf.Round(unbanked);float startBank=bank;
  Ensure(earned>0,"CR from driving");
  EnterDepot(true);end=Time.realtimeSinceStartup+4;
  while(online&&netPark&&Time.realtimeSinceStartup<end){NetTick();yield return null;}
  Ensure(!driving&&!netPark&&online!=hybrid&&netStatus=="","bank and park "+netStatus);
  Ensure(bank==startBank+earned,"exact deposit "+earned+" CR");
  Debug.Log("NET_UI_BANK "+earned+" CR connected="+online);
  if(online)Disconnect();
  Ensure(completed==solo&&bank==before+(hybrid?earned:0),"solo save isolation");
  string address=hostAddress,title=netTitle;
  history=new ServerList();hostAddress="";ReadHistory();
  Ensure(history.entries.Count==1&&history.entries[0].title==title,"server name saved");
  netPage=1;pressStart=pointer=new Vector2(1073,532);clicking=true;DrawUI();clicking=false;
  history=new ServerList();ReadHistory();
  Ensure(history.entries.Count==1&&history.entries[0].fav,"favourite stored");
  pressStart=pointer=new Vector2(682,532);clicking=true;DrawUI();clicking=false;pointer=Vector2.zero;
  Ensure(netPage==2&&hostAddress==address,"select by display name");
  Debug.Log("NET_UI_HISTORY "+title);
  netPage=0;netHistoryTest=false;
  Debug.Log("NET_UI_PASS");
 }
}
#endif
