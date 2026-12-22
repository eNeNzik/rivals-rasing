using UnityEngine;
using static UnityEngine.Mathf;
public partial class Rivals{
 const float ReturnDelay=4.5f;
 bool wrecked,drowned;float returnRemaining;int lost;
 bool CheckWreck(){
  if(wrecked)return true;
  if(damage<1)return false;
  if(!racing)checkpoint=0;
  if(online){typing=inputText="";netPark=banking=false;pendingJump=null;SendNet(new RRPacket{op="wreck"});netWaiting=noBoost=false;invitation=null;validCash=0;remote.Clear();}
  wrecked=true;returnRemaining=ReturnDelay;
  lost=RoundToInt(unbanked);unbanked=0;multi=1;award=0;
  Cue(drowned?2:1);Cue(4,.66f,.64f);resetHold=0;
  Record("wreck","lost="+lost);
  racing=finished=passed=boost=settings=paused=mapOpen=false;
  motor.volume=0;vel=Vector3.zero;actual=spin=spinOut=breakaway=0;cameraMode=0;
  ClearStart();shake=0;checkpointArch.SetActive(false);
  return true;
 }
 void FinishWreck(){
  if(RoadOnly)Disconnect();
  else ToGarage();
 }
 void WreckTimer(float dt){
  returnRemaining=Max(0,returnRemaining-dt);
  if(returnRemaining<=0||(!testing&&Tap(KeyCode.Return)))FinishWreck();
 }
 void WreckScreen(){
  Fill(-1600,-1500,4800,3900,C(0x170709,.71f));
  Window(420,188,760,526);
  Icon(Warn,506,281,66,Fire);
  RaceText(571,233,554,85,drowned?T("АВТО ЗАТОНУЛО","SUBMERGED"):wentOut?T("ЗА МЕЖАМИ КАРТИ","OUT OF BOUNDS"):T("АВАРІЯ","WRECKED"),58,White);
  Label(483,335,625,48,drowned&&landform.Level(loc.x,loc.z)> -10?T("Авто під водою. Заробіток за виїзд втрачено.","Car underwater. This run’s earnings are lost."):drowned?T("Авто впало в море. Заробіток за виїзд втрачено.","Car lost at sea. This run’s earnings are lost."):T("Машина розбита. Заробіток за виїзд втрачено.","Car wrecked. This run’s earnings are lost."),22,Muted,true);
  Rule(483,400,634);
  Label(483,411,340,48,T("Втрачено","Lost"),20,White);
  Label(849,410,267,48,"−"+lost+" CR",24,Fire,true,Rt);
  Label(483,461,340,48,T("Залишилось у гаражі","Banked balance"),20,White);
  Label(849,460,267,48,RoundToInt(bank)+" CR",24,Mint,true,Rt);
  Label(483,522,633,40,(RoadOnly?T("Від’єднання від сервера","Disconnecting"):T("Повернення в гараж","Returning to garage")+"   /   "+depots[home])+"   ·   "+CeilToInt(returnRemaining)+T(" с"," s"),18,Muted,true);
  Fill(483,570,633,5,Line);Fill(483,570,633*(1-returnRemaining/ReturnDelay),5,Fire);
  if(ActionButton(482,603,638,67,RoadOnly?Power:Depot,RoadOnly?T("ВІД’ЄДНАТИСЯ","DISCONNECT"):T("У ГАРАЖ","RETURN TO GARAGE"),true,"ENTER"))FinishWreck();
 }
}
