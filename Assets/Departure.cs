using UnityEngine;
using U=UnityEngine.Vector2;
using static UnityEngine.Mathf;
public partial class Rivals {
 bool pickingGarage,mapAll,showDistricts;
 int departure;
 void SelectDeparture(){
  departure=HomeChoice(home);
  showDistricts=departure>=4||Accessible(1);
 }
 void LeaveFrom(int i){
  if(!pickingGarage||!DepotUnlocked(i)||!Owned(selected))return;
  if(online){SendNet(new RRPacket{op="drive",n=selected,home=i,level=Level(2),v=livery[selected]});return;}
  pickingGarage=false;home=i;Save();Drive();
 }
 void CancelDeparture(){
  if(RoadOnly)Disconnect();
  else pickingGarage=false;
 }
 void DepartureInput(){
  if(Tap(KeyCode.Escape)){CancelDeparture();return;}
  bool next=Tap(KeyCode.DownArrow)||Tap(KeyCode.RightArrow);
  bool prev=Tap(KeyCode.UpArrow)||Tap(KeyCode.LeftArrow);
  if(next||prev){
   for(int i=0;i<GarageCount;i++){
    departure=(departure+(next?1:GarageCount-1))%GarageCount;
    if(DepotUnlocked(departure))break;
   }
   if(departure>=4)showDistricts=true;
  }
  if(Tap(KeyCode.Return))LeaveFrom(departure);
 }
 static readonly U[] starterSlots={new U(-114,18),new U(52,16),new U(-11,-64),new U(-51,59)};
 static readonly U[] outerSlots={new U(-114,0),new U(-19,0),new U(-24,0),new U(18,0),new U(18,0),
  new U(35,0),new U(0,0),new U(7,0),new U(-87,-29)};
 U RealPin(int i){
  var p=doors[i];
  return showDistricts?new U(518+(p.x-5000)*.0341f,482-p.z*.0341f):
    new U(518+(p.x-1040)*.1984f,482-(p.z+210)*.1984f);
 }
 U GaragePin(int i)=>RealPin(i)+(showDistricts?(i<4?starterSlots[i]:outerSlots[i-4]):U.zero);
 Rect GarageLabel(int i){
  U at=GaragePin(i);float width=Max(120,depots[i].Length*10+48);
  bool left=showDistricts?(i==0||i==4||i==12||i==2||i==3||i==5||i==10):i==2;
  return new Rect(at.x-(left?width-19:19),at.y-18,width,36);
 }
 Rect GarageRow(int i)=>new Rect(1032,193+42*i,513,39);
 void Departure(){
  Fill(-2000,-2000,6000,6000,Deep);
  Logo(48,51);RaceText(121,23,619,76,T("ЗВІДКИ ВИЇХАТИ?","CHOOSE A GARAGE"),40,White);
  if(ActionButton(761,32,215,53,Peak,showDistricts?T("Місто","City"):T("Уся карта","Full map")))showDistricts=!showDistricts;
  if(ActionButton(1318,32,233,53,RoadOnly?Power:Back,RoadOnly?T("Від’єднатися","Disconnect"):T("Назад","Back"))){CancelDeparture();return;}
  Fill(51,108,934,748,Line);Fill(53,110,930,744,White,showDistricts?region:chart);
  Slab(76,130,224,43,Ink);Icon(Depot,103,151,23,Mint);
  Label(127,130,153,43,showDistricts?"VALDORIA":"PORTO LUME",18,White,true);
  Compass(new U(907,186),51,51,0);
  Label(1032,99,485,33,T("ВИБРАНЕ АВТО","SELECTED CAR"),16,Ice,true);
  RaceText(1031,129,520,49,Fleet[selected].model,30,White);
  Fill(1032,180,513,2,Line);
  int over=-1;
  for(int i=0;i<GarageCount;i++){
   if(GarageRow(i).Contains(pointer)||((showDistricts||i<4)&&GarageLabel(i).Contains(pointer)))over=i;
  }
  if(showDistricts)for(int i=0;i<GarageCount;i++){
   var a=RealPin(i);var b=GaragePin(i);Color c=DepotUnlocked(i)?Mint:Gold;
   if(a!=b){Stroke(a,b,2,c);Icon(Ball,a.x,a.y,7,c);}
  }
  for(int i=0;i<GarageCount;i++){
   bool available=DepotUnlocked(i),visible=showDistricts||i<4;
   U p=GaragePin(i);Rect pin=GarageLabel(i);
   Rect row=GarageRow(i);float y=row.y;
   bool hot=over==i;
   bool on=hot||departure==i;
   if(hot&&draw)Hover(row.Contains(pointer)?row:pin);
   Color c=!available?Muted:on?Mint:White;
   Fill(row.x,y,row.width,row.height,on?C(0x183948):C(0x132233));
   if(on)Fill(row.x,y,5,row.height,available?Mint:Gold);
   Label(1047,y,47,39,(i+1).ToString("00"),16,on?c:Muted,true,M);
   Label(1106,y,204,39,depots[i],21,c,true);
   string district=i<4?T("Місто","City"):Zone(doors[i])==2?T("Схід","East"):
    Abs(doors[i].z)<2100?T("Центр","Central"):doors[i].z>0?T("Північ","North"):T("Південь","South");
   Label(1327,y,149,39,district,16,Muted,true,Rt);
   Icon(available?Next:LockIcon,1515,y+19,20,!available?Gold:c);
   if(visible){
    bool left=p.x-pin.x>35;
    Slab(pin.x,pin.y,pin.width,pin.height,on&&available?C(0x174638):Ink,5);
    Label(pin.x+(left?8:41),pin.y,pin.width-50,36,depots[i],17,c,true,M);
    Icon(Ball,p.x,p.y,41,Deep);Icon(Ball,p.x,p.y,35,available?(on?Mint:White):C(0x43505F));
    Icon(available?Depot:LockIcon,p.x,p.y,available?22:18,available?Deep:Gold);
    if(on)Icon(Hoop,p.x,p.y,48,available?Mint:Gold);
   }
   if(hot&&available&&clicking&&(row.Contains(pressStart)||visible&&pin.Contains(pressStart))){
    clicking=false;ClickSound();LeaveFrom(i);return;
   }
  }
  if(over>=0&&!DepotUnlocked(over)){
   Label(1033,739,513,42,RegionLock(meets.Length+over),18,Gold,true);
  }else if(hints)Label(1031,739,520,42,T("Стрілки    Вибрати       Enter    Виїхати","Arrows    Select       Enter    Drive"),17,Muted,true);
  if(ActionButton(1033,787,513,67,Sprint,T("Виїхати","Drive")+"   /   "+depots[departure],true,null,false,DepotUnlocked(departure)))LeaveFrom(departure);
 }
}
