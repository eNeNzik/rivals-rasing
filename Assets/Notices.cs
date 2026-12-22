using UnityEngine;
using static UnityEngine.Mathf;
public partial class Rivals {
 float skillAt,inviteFrom,skidAt,skidEnd,queueAt,queueSpan;
 float tipDeadline;
 string tipCounter;
 bool EventNotice(RRPacket p){
  // Only localise system messages. Player text is displayed verbatim in chat.
  switch(p.text){
   case "EVENT BUSY":Notify(T("На трасі ще є учасники","Drivers are still on the course"),Flag,Gold);break;
   case "EVENT COOLDOWN":
    string msg=T("Повторний старт через ","Next start in ");
    Notify(msg,Watch,Gold);
    tipCounter=msg;tipDeadline=Time.unscaledTime+Clamp(float.IsFinite(p.sec)?p.sec:0,0,86400);
    break;
   case "EVENT DISABLED":Notify(T("Подію вимкнено на сервері","This event is disabled"),LockIcon,Muted);break;
   case "STOP AT START":Notify(T("Зупинися у зоні старту","Stop in the starting area"),Flag,Gold);break;
   case "EVENT LOCKED / STOP AT START":
   case "EVENT LOCKED":Notify(T("Спершу відкрий цю подію","Unlock this event first"),LockIcon,Gold);break;
   case "INVITATION CLOSED":Notify(T("Набір учасників завершено","Entries are closed"),Watch,Gold);break;
   case "GRID BLOCKED":Notify(T("На старті немає вільного місця","No space on the starting grid"),Warn,Fire);break;
   case "NO FREE ROAD":Notify(T("На дорозі немає вільного місця","No clear road nearby"),Warn,Fire);break;
   default:return false;
  }
  return true;
 }
 static float PanelAlpha(float age,float left)=>SmoothStep(0,1,Min(age*6.25f,left*5.85f));
 static float PanelEase(float age)=>1-Pow(1-Clamp01(age*4.8f),3);
 // Draw the outside bevel, recessed face and leading edge in one batch.
 void RailFrame(float x,float y,float w,float h,Color accent,float a=1,float cut=9){
  if(!draw||a<=.001f)return;
  Use(null);GL.Begin(GL.QUADS);
  void Rail(float left,float top,float width,float height,float step,Color c,Color d){
   GL.Color(Alpha(c,a*c.a));
   GL.Vertex3(left+step,top,0);GL.Vertex3(left+width,top,0);
   GL.Color(Alpha(d,a*d.a));
   GL.Vertex3(left+width-step,top+height,0);GL.Vertex3(left,top+height,0);
  }
  var rim=Color.Lerp(Line,accent,.55f);
  Rail(x-1,y+3,w+2,h+3,cut,Alpha(Deep,.57f),Alpha(Deep,.27f));
  Rail(x,y,w,h,cut,rim,Color.Lerp(Line,accent,.28f));
  Rail(x+1.55f,y+1.55f,w-3.1f,h-3.1f,cut,Alpha(C(0x1B2E41),.99f),Ink);
  Rail(x+2,y+1.5f,cut+4,h-3,cut,accent,Color.Lerp(accent,Deep,.38f));
  Rail(x+cut+4,y,Min(70,w*.18f),2,1,accent,accent);
  GL.End();
 }
 void SignalPanel(float cx,float cy,float width,float height,int glyph,Color color,string label,float age,float left,float life){
  if(!draw)return;
  float a=PanelAlpha(age,left),ease=PanelEase(age);
  if(a<=0)return;
  float w=width-48*(1-ease),x=cx-w*.5f,y=cy-height*.5f+17*(1-ease)+9*(1-SmoothStep(0,1,left*5));
  RailFrame(x,y,w,height,color,a);
  float k=Min(27,height*.50f);
  Icon(glyph,x+38,y+height*.5f,k,Alpha(color,a));
  Fill(x+61,y+10,1,height-20,Alpha(Muted,.36f*a));
  Label(x+68,y+1,w-89,height-3,label,height<48?18:21,Alpha(White,a),true,M);
  Fill(x+9,y+height-3,(w-21)*Clamp01(left/life),2.6f,Alpha(color,a));
 }
 void DriveNotice(){
  if(!draw)return;
  float now=Time.unscaledTime;
  if(tipTime>0){
   string msg=tip;
   if(tip==tipCounter){
    int remaining=CeilToInt(tipDeadline-now);
    msg=remaining>0?tip+remaining+T(" с"," s"):T("Можна стартувати","Ready to start");
   }
   SignalPanel(800,724,Clamp(155+msg.Length*12.3f,375,692),54,tipMark,tipColor,msg,now-tipStart,tipTime,3);
   return;
  }
  if(slip>.4f){if(skidEnd<now)skidAt=now;skidEnd=now+.21f;}
  if(skidEnd>now)SignalPanel(800,724,248,44,Wheel,Gold,T("ЗАНОС","SLIDING"),now-skidAt,skidEnd-now,.21f);
 }
 void InvitationCard(float now){
  var item=invitation;
  float left=Max(0,inviteEnd-now),age=Max(0,now-inviteFrom),a=PanelAlpha(age,left);
  float fold=1-PanelEase(age);
  // Move only the border and title. Button hit areas never follow a tween.
  float x=1092+36*fold;
  RailFrame(x,183,466,270,Ice,a,12);
  if(draw){
   Label(x+35,202,330,37,T("ЗАПРОШЕННЯ","RACE INVITE"),18,Alpha(Ice,a),true);
   Icon(Watch,x+282,220,20,Alpha(Gold,a));
   Label(x+302,202,62,36,CeilToInt(left)+T(" с"," s"),18,Alpha(Gold,a),true);
   Fill(x+31,249,398,1.5f,Alpha(Muted,.35f*a));
   RaceText(x+34,252,388,57,meets[item.n-1].name,30,Alpha(White,a));
   Icon(Person,x+47,328,24,Alpha(Ice,a));
   Label(x+69,310,347,37,item.name,19,Alpha(Muted,a),true);
   Fill(x+15,450,431*Clamp01(left/Max(.01f,inviteEnd-inviteFrom)),3,Alpha(Ice,a));
  }
  if(a<.24f)return;
  ActionButton(1126,372,210,52,Tick,T("Тримай","Hold"),true,BindName(KeyCode.F7));
  Fill(1134,425,194*inviteHold/3,5,Mint);
  if(ActionButton(1468,202,61,42,Cross,"")||ActionButton(1346,372,181,52,Cross,T("Ні","No"),false,BindName(KeyCode.F8)))DismissInvite();
 }
 void DismissInvite(){
  if(inviteHold>0)SendNet(new RRPacket{op="inviteAbort"});
  invitation=null;inviteHold=0;
 }
 void EntryCard(float now){
  float left=Max(.01f,netWait-RaceLag);
  float a=PanelAlpha(now-queueAt,left);
  float y=618+20*(1-PanelEase(now-queueAt));
  RailFrame(524,y,552,72,Ice,a,12);
  Icon(Person,569,y+35,28,Alpha(Ice,a));
  Label(600,y+1,270,69,T("На старті","On the grid")+"   "+Max(1,onlineCount),22,Alpha(White,a),true);
  Icon(Watch,938,y+35,24,Alpha(Gold,a));
  RaceText(959,y+1,81,69,CeilToInt(left)+T(" с"," s"),24,Alpha(Gold,a),Rt);
  Fill(538,y+69,520*Clamp01(left/Max(.001f,queueSpan)),3,Alpha(Ice,a));
 }
 void ChatStack(float now){
  var list=typing=="admin"?consoleMessages:messages;
  int count=Min(typing==""?3:7,list.Count);
  float a=typing==""?PanelAlpha(now-textUntil+6,textUntil-now):1;
  Color theme=typing=="admin"?Gold:typing=="team"?Mint:Ice;
  if(count>0){
   float y=444-32*count-12;
   RailFrame(41,y,746,32*count+12,theme,typing==""?Min(a+.38f,1)*SmoothStep(0,1,(textUntil-now)*5):1,10);
   for(int i=0;i<count;i++){
    float v=i==count-1?a:typing==""?SmoothStep(0,1,(textUntil-now)*5):1;
    Label(71-11*(1-v),y+6+i*32,688,31,list[list.Count-count+i],17,Alpha(White,v),true);
   }
  }
  if(typing!=""){
   RailFrame(41,452,746,50,theme);
   string channel=typing=="admin"?T("КОНСОЛЬ","CONSOLE"):typing=="team"?T("ЗАЇЗД","RACE"):T("ЧАТ","CHAT");
   Label(67,453,110,47,channel,16,theme,true);
   Label(180,453,577,47,inputText+"|",18,White,true);
  }
 }
}
