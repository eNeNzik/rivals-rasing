using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public partial class Rivals {
 [Serializable] class ServerEntry {public string host,title;public bool fav;public int ping;}
 [Serializable] class ServerList {public List<ServerEntry> entries=new List<ServerEntry>();}
 ServerList history=new ServerList();
 int rosterOffset,historyOffset;
 float textUntil,quickRetry;
 string HistoryPath=>Path.Combine(NetPath,testing?"qa-servers.json":"servers.json");
 string ServerTitle(string raw){
  var text=(raw??"").Trim().Replace("\r"," ").Replace("\n"," ").Replace("<","").Replace(">","");
  if(text.Length==0)return T("Сервер Valdoria","Valdoria server");
  return text.Substring(0,Min(36,text.Length));
 }
 void ReadHistory(){
  if(testing&&!netHistoryTest)return;
  try{
   if(File.Exists(HistoryPath))history=JsonUtility.FromJson<ServerList>(File.ReadAllText(HistoryPath));
   if(history?.entries==null)history=new ServerList();
   history.entries.RemoveAll(x=>x==null||string.IsNullOrWhiteSpace(x.host));
  }catch{history=new ServerList();}
 }
 bool netHistoryTest;
 void WriteHistory(){
  if(testing&&!netHistoryTest)return;
  try{
   Directory.CreateDirectory(NetPath);
   File.WriteAllText(HistoryPath+".tmp",JsonUtility.ToJson(history));
   if(File.Exists(HistoryPath))File.Replace(HistoryPath+".tmp",HistoryPath,null);
   else File.Move(HistoryPath+".tmp",HistoryPath);
  }catch{netStatus="I/O";}
 }
 void PromoteServer(ServerEntry item){
  var items=history.entries;
  items.Remove(item);
  int slot=0;
  if(!item.fav)while(slot<items.Count&&items[slot].fav)slot++;
  items.Insert(slot,item);
  historyOffset=0;WriteHistory();
 }
 void RememberServer(){
  hostAddress=hostAddress.Trim();
  var item=history.entries.Find(x=>string.Equals(x.host,hostAddress,StringComparison.OrdinalIgnoreCase))??new ServerEntry{host=hostAddress};
  item.title=netTitle;PromoteServer(item);
 }
 void ChooseServer(ServerEntry item){
  hostAddress=item.host;netPage=2;netField=1;netPassword=recovery=netStatus="";
 }
 void AddMessage(bool admin,string line){
  var list=admin?consoleMessages:messages;
  if(string.IsNullOrEmpty(line))return;
  list.Add(line.Substring(0,Min(180,line.Length)));if(list.Count>40)list.RemoveAt(0);
  textUntil=Time.realtimeSinceStartup+6;
 }
 Color NetTint(RRCar c)=>c.hp<=0?Fire:c.friend?Mint:c.race==0?C(0x54AFFF):racing&&c.race==active+1?Gold:Lilac;
 void CoastOnline(){
  if(!online||!driving||netWaiting||wrecked||exitTimer>0||netPark)return;
  OnlineReset(0,false);
  float dt=Min(.2f,Time.unscaledDeltaTime);AdvanceLoose(dt);DriveFrame(dt,0,0,false,false);
 }
 void EditInput(ref string value,int max){
  if(Input.GetKey(KeyCode.LeftControl)&&Input.GetKeyDown(KeyCode.V)){
   foreach(char c in GUIUtility.systemCopyBuffer)if(!char.IsControl(c)&&value.Length<max)value+=c;
   return;
  }
  foreach(char c in Input.inputString){
   if(c=='\b'){if(value.Length>0)value=value.Substring(0,value.Length-1);}
   else if(!char.IsControl(c)&&value.Length<max)value+=c;
  }
 }
 Rect InviteButton=>new Rect(1126,372,210,52);
 bool NetworkInput(){
  float now=Time.realtimeSinceStartup;
  if(netPage!=0){
   Clicks();
   if(Input.GetKeyDown(KeyCode.Escape)){BackNetwork();return true;}
   if(netPage==1)historyOffset=Clamp(historyOffset-RoundToInt(Input.mouseScrollDelta.y),0,Max(0,history.entries.Count-4));
   if(netPage==2||netPage==4){
    if(netPage==2&&Input.GetKeyDown(KeyCode.Tab))netField=(netField+1)%3;
    if(netField==0)EditInput(ref hostAddress,96);else if(netField==1)EditInput(ref netPassword,96);else EditInput(ref recovery,96);
    if(netPage==2&&Input.GetKeyDown(KeyCode.Return))LaunchLink("connect");
   }
   return true;
  }
  if(!online)return false;
  if(netPark&&now-netLast>12){Disconnect(T("Сервер не підтвердив заїзд","Garage confirmation timed out"));return true;}
  if(wrecked)return false;
  if(typing!=""){
   EditInput(ref inputText,148);
   if(Tap(KeyCode.Escape)){typing=inputText="";}
   else if(Input.GetKeyDown(KeyCode.Return)){
    if(inputText.Length>0)SendNet(new RRPacket{op=typing,text=inputText});
    inputText=typing="";
   }
   CoastOnline();return true;
  }
  if(paused)rosterOffset=Max(0,rosterOffset-RoundToInt(Input.mouseScrollDelta.y));
  if(!paused&&!settings&&!mapOpen&&!pickingGarage&&!workshop&&!wrecked){
   if(Tap(KeyCode.T))typing="chat";
   else if(racing&&Tap(KeyCode.Y))typing="team";
   else if(netAdmin&&Tap(KeyCode.F9))typing="admin";
   if(typing!=""){CoastOnline();return true;}
  }
  if(invitation!=null&&driving&&!racing){
   if(Tap(KeyCode.F8)){invitation=null;inviteHold=0;return true;}
   bool held=!paused&&!mapOpen&&!settings&&(Key(KeyCode.F7)||down&&InviteButton.Contains(pressStart)&&InviteButton.Contains(pointer));
   if(held){
    if(inviteHold==0)SendNet(new RRPacket{op="inviteStart",n=invitation.n});
    inviteHold=Min(3,inviteHold+Time.unscaledDeltaTime);
    if(inviteHold>=3&&now>quickRetry){SendNet(new RRPacket{op="join",n=invitation.n});quickRetry=now+.25f;}
   }else if(inviteHold>0){inviteHold=0;SendNet(new RRPacket{op="inviteAbort"});}
  }
  return false;
 }
 void BackNetwork(){
  int old=netPage;CloseLink();netPin=netPassword=recovery=netStatus="";netField=0;
  netPage=old==2?1:old==3?2:0;
 }
 void NetField(float y,int field,string caption,string value,bool secret=false){
  Label(474,y,654,30,caption,17,Muted,true);
  Rect hit=new Rect(474,y+32,652,53);bool focus=field==netField;
  Fill(hit.x,hit.y,hit.width,hit.height,focus?C(0x203848):Slate);
  Fill(hit.x,hit.y+50,hit.width,3,focus?Ice:Line);
  string shown=secret?new string('•',Min(40,value.Length)):value;
  Label(492,y+32,620,53,shown+(focus&&Repeat(Time.unscaledTime,1)<.6f?"|":""),22,White,true);
  if(Hit(hit))netField=field;
 }
 void OnlinePanel(){
  Fill(-1800,-1800,5400,5400,Alpha(Deep,.73f));Window(410,72,780,756);
  Logo(466,124);
  RaceText(543,91,552,64,netPage==4?T("МІЙ ПРОФІЛЬ","MY PROFILE"):T("МЕРЕЖЕВА ГРА","ONLINE"),38,White);
  if(ActionButton(1073,106,60,47,Cross,"")){BackNetwork();return;}
  Rule(472,175,654);
  if(netPage==1){
   ActionButton(478,205,642,67,LockIcon,T("До Steam-друга      ·      Незабаром","Steam friend      ·      Coming soon"),false,null,false,false);
   if(ActionButton(478,285,642,74,Globe,T("За IP-адресою","Connect by IP"),true)){netPage=2;netField=0;return;}
   ActionButton(478,373,642,65,LockIcon,T("Загальний сервер      ·      Незабаром","Global server      ·      Coming soon"),false,null,false,false);
   Label(476,457,650,42,T("ОБРАНІ ТА НЕЩОДАВНІ","FAVOURITES AND RECENT"),16,Ice,true);
   if(history.entries.Count==0)Label(476,510,650,53,T("Після першого входу тут з’явиться сервер.","Connect once to save a server here."),20,Muted);
   for(int k=0;k<4&&k+historyOffset<history.entries.Count;k++){
    var item=history.entries[historyOffset+k];float y=502+61*k;
    if(ActionButton(478,y,547,55,-1,"")){ChooseServer(item);return;}
    Icon(Globe,508,y+27,23,item.fav?Gold:Ice);
    Label(536,y+2,430,28,ServerTitle(item.title),20,White,true);
    Label(536,y+28,430,22,item.host,15,Muted);
    Icon(Next,993,y+27,19,Ice);
    if(ActionButton(1044,y,73,55,item.fav?Tick:Plus,"",item.fav)){item.fav=!item.fav;PromoteServer(item);return;}
   }
  }else if(netPage==2){
   var saved=history.entries.Find(x=>x.host==hostAddress);
   if(saved!=null)Label(476,178,651,36,ServerTitle(saved.title),21,Ice,true);
   NetField(218,0,T("АДРЕСА ТА ПОРТ","ADDRESS AND PORT"),hostAddress);
   NetField(336,1,T("ПАРОЛЬ СЕРВЕРА   ·   НЕОБОВ’ЯЗКОВО","SERVER PASSWORD   ·   OPTIONAL"),netPassword,true);
   NetField(455,2,T("КОД ВІДНОВЛЕННЯ   ·   НЕОБОВ’ЯЗКОВО","RECOVERY CODE   ·   OPTIONAL"),recovery,true);
   Label(478,564,650,43,T("Стандартний порт 7777    /    Tab перемикає поля","Default port 7777    /    Tab switches fields"),18,Muted);
   if(ActionButton(478,641,640,72,Go,T("Приєднатися","Join"),true,"ENTER",false,netPipe==null))LaunchLink("connect");
  }else if(netPage==3){
   Label(478,205,640,45,T("ПЕРШЕ ПІДКЛЮЧЕННЯ","FIRST CONNECTION"),20,Gold,true);
   RaceText(478,250,642,71,netTitle,33,White);
   Label(478,342,640,37,T("Звір відбиток із власником сервера","Verify the fingerprint with the server owner"),20,White,true);
   for(int i=0;i<2;i++)Label(478,408+i*43,648,43,netPin.Substring(i*32,32),25,Ice,true);
   if(ActionButton(478,631,644,69,Tick,T("Довіряти серверу","Trust server"),true)){
    SendNet(new RRPacket{op="accept",pin=netPin});netPage=2;netStatus="…";
   }
  }else{
   Label(478,193,645,65,T("Папка містить приватні ключі. Не передавай її іншим.","This folder contains private keys. Keep it private."),18,Gold,true);
   if(ActionButton(478,274,641,62,Fold,T("Відкрити папку профілю","Open profile folder"))){
    Directory.CreateDirectory(NetPath);Application.OpenURL(new Uri(NetPath).AbsoluteUri);
   }
   NetField(374,1,T("ПАРОЛЬ КОПІЇ   ·   ВІД 10 СИМВОЛІВ","BACKUP PASSWORD   ·   10+ CHARACTERS"),netPassword,true);
   Label(478,484,640,42,"Backup.rrprofile   /   "+T("Ключі, гараж, прогрес, налаштування","Keys, garage, progress, settings"),18,White,true);
   bool ok=netPipe==null&&netPassword.Length>=10;
   if(ActionButton(478,568,311,68,Next,T("Експорт","Export"),true,null,false,ok))LaunchLink("export");
   if(ActionButton(804,568,311,68,Retry,T("Імпорт","Import"),false,null,true,ok))LaunchLink("import");
   Label(478,648,645,48,T("Імпорт замінить поточний локальний прогрес.","Import replaces local progress."),17,Muted);
  }
  Label(479,750,640,42,netStatus,18,Gold,true);
 }
 void OnlinePause(){
  Window(174,121,540,662);Window(743,121,691,662);
  RaceText(222,155,436,69,T("ОНЛАЙН","ONLINE"),39,Ice);
  Label(226,222,439,40,netTitle+"   ·   "+ping+" ms",20,Muted,true);
  Label(226,259,442,40,T("Гра триває","Still driving")+"   /   "+RoundToInt(unbanked)+" CR",19,Gold,true);
  if(ActionButton(224,318,431,63,Play,T("Продовжити","Resume"),true,"ESC"))paused=false;
  if(ActionButton(224,393,431,59,Pin,T("Карта","Map"))){paused=false;mapOpen=true;wide=mapAll;}
  if(ActionButton(224,466,431,59,Gear,T("Налаштування","Settings")))settings=true;
  if(racing){
   if(ActionButton(224,542,431,58,Cross,T("Скасувати гонку","Cancel race")))CancelRace();
  }else if(!RoadOnly&&ActionButton(224,542,431,58,Depot,AtStart?T("Зберегти в гаражі","Bank in garage"):T("У гараж без CR","Garage without CR")))EnterDepot(AtStart);
  if(ActionButton(224,RoadOnly&&!racing?542:663,431,63,Power,T("Від’єднатися","Disconnect"),false,null,true)){Disconnect();return;}
  int total=0;foreach(var c in netCars)if(c.kind==0)total++;
  rosterOffset=Clamp(rosterOffset,0,Max(0,total-9));
  RaceText(787,153,586,63,T("ГРАВЦІ   ","DRIVERS   ")+total+" / "+(netCapacity==0?"∞":netCapacity.ToString()),32,White);
  int row=-rosterOffset;
  foreach(var c in netCars){
   if(c.kind!=0||row>=9)continue;
   if(row++<0)continue;
   float y=231+(row-1)*54;
   Fill(784,y,598,49,Slate);Fill(784,y,5,49,NetTint(c));
   Label(799,y,300,49,"#"+c.id+"   "+c.name,18,c.id==userId?Mint:White,true);
   Label(1096,y,95,49,c.ms+" ms",17,Muted,true);
   if(c.id==userId)continue;
   if(netFriends&&ActionButton(1213,y+4,57,41,c.friend?Tick:Plus,"",c.friend))SendNet(new RRPacket{op="friend",n=c.id});
   if(ActionButton(1288,y+4,70,41,AudioIcon,"",false,null,mutedIds.Contains(c.id)))if(!mutedIds.Add(c.id))mutedIds.Remove(c.id);
  }
  Label(786,725,583,37,T("Плюс — дружба     /     Динамік — чат","Plus for friends     /     Speaker for chat"),17,Muted);
 }
 void NetOverlay(){
  float now=Time.realtimeSinceStartup;
  if(!paused&&!settings&&!mapOpen&&!pickingGarage&&!workshop){
   if(!driving)Label(562,604,543,47,netTitle+"   /   #"+userId,22,Ice,true);
   if(typing!=""||now<textUntil){
    var list=typing=="admin"?consoleMessages:messages;
    int n=Min(typing==""?3:7,list.Count);
    for(int i=0;i<n;i++){
     float y=445-31*(n-i);Fill(45,y,728,30,Alpha(Ink,.85f));Label(55,y,706,30,list[list.Count-n+i],16,White,true);
    }
    if(typing!=""){Slab(46,453,734,49,Deep);Label(62,454,690,46,typing.ToUpperInvariant()+"   /   "+inputText+"|",18,Ice,true);}
   }
   if(invitation!=null&&!racing){
    Slab(1094,186,466,264,Ink);Slab(1094,186,9,264,Ice,4);
    Label(1125,205,347,36,T("ЗАПРОШЕННЯ","INVITATION")+"   ·   "+CeilToInt(inviteEnd-now)+" s",18,Ice,true);
    RaceText(1126,249,385,56,meets[invitation.n-1].name,30,White);
    Label(1128,311,391,36,invitation.name,18,Muted,true);
    ActionButton(1126,372,210,52,Tick,T("Тримай","Hold"),true,BindName(KeyCode.F7));
    Fill(1126,425,210*inviteHold/3,5,Mint);
    if(ActionButton(1468,205,61,42,Cross,"")||ActionButton(1346,372,181,52,Cross,T("Ні","No"),false,BindName(KeyCode.F8)))invitation=null;
   }
   if(netWaiting&&netWait>0){
    Slab(535,640,530,64,Ink);Label(544,641,512,63,T("Очікування   ","Waiting   ")+onlineCount+"    /    "+CeilToInt(netWait)+" s",24,White,true,M);
   }
  }
  float opacity=pendingJump!=null?1-Clamp01((netFade-now)/.4f):Clamp01((netFadeIn-now)/.5f);
  if(opacity>0)Fill(-1800,-1800,5400,5400,new Color(0,0,0,opacity));
 }
}
