using UnityEngine;
using U=UnityEngine.Vector2;
using static UnityEngine.Mathf;
public partial class Rivals {
 bool pickingGarage,mapAll;
 int departure;
 void LeaveFrom(int i){
  if(!pickingGarage||i<0||i>=doors.Length||!Owned(selected))return;
  if(online){SendNet(new RRPacket{op="drive",n=selected,home=i,level=Level(2),v=livery[selected]});return;}
  pickingGarage=false;home=i;Save();Drive();
 }
 void CancelDeparture(){
  if(RoadOnly)Disconnect();
  else pickingGarage=false;
 }
 void DepartureInput(){
  if(Tap(KeyCode.Escape)){CancelDeparture();return;}
  if(Tap(KeyCode.DownArrow)||Tap(KeyCode.RightArrow))departure=(departure+1)%doors.Length;
  if(Tap(KeyCode.UpArrow)||Tap(KeyCode.LeftArrow))departure=(departure+doors.Length-1)%doors.Length;
  if(Tap(KeyCode.Return))LeaveFrom(departure);
 }
 U GaragePin(int i){
  var p=doors[i];
  return new U(518+(p.x-1040)*.1984f,482-(p.z+210)*.1984f);
 }
 void Departure(){
  Fill(-2000,-2000,6000,6000,Deep);
  Logo(48,51);RaceText(121,23,858,76,T("ЗВІДКИ ВИЇХАТИ?","CHOOSE A GARAGE"),45,White);
  if(ActionButton(1318,32,233,53,RoadOnly?Power:Back,RoadOnly?T("Від’єднатися","Disconnect"):T("Назад","Back"))){CancelDeparture();return;}
  Fill(51,108,934,748,Line);Fill(53,110,930,744,White,chart);
  Slab(76,130,242,43,Ink);Icon(Depot,103,151,23,Mint);
  Label(127,130,180,43,"VALDORIA",18,White,true);
  Compass(new U(907,186),51,51,0);
  Label(1032,113,485,35,T("ВИБРАНЕ АВТО","SELECTED CAR"),16,Ice,true);
  RaceText(1031,145,520,63,Fleet[selected].model,33,White);
  Fill(1033,223,512,2,Line);
  Label(1032,250,500,37,T("ВИБЕРІТЬ ГАРАЖ","DEPARTURE GARAGE"),18,Muted,true);
  for(int i=0;i<doors.Length;i++){
   U p=GaragePin(i);float y=305+i*102;
   Rect row=new Rect(1033,y,513,88),pin=new Rect(p.x-27,p.y-26,140,52);
   bool hot=row.Contains(pointer)||pin.Contains(pointer);
   bool on=hot||departure==i;
   if(hot&&draw)Hover(row);
   Color c=on?Mint:White;
   Fill(row.x,y,row.width,row.height,on?C(0x183948):C(0x132233));
   if(on)Slab(row.x,y,8,row.height,Mint,3);
   Label(1053,y,65,88,"0"+(i+1),20,on?Mint:Muted,true,M);
   Label(1138,y,305,88,depots[i],28,c,true);
   Icon(Next,1502,y+44,26,on?Mint:Muted);
   Slab(p.x-7,p.y-18,116,36,Ink,5);
   Label(p.x+22,p.y-19,82,38,depots[i],17,c,true,M);
   Icon(Ball,p.x,p.y,47,Deep);Icon(Ball,p.x,p.y,41,c);Icon(Depot,p.x,p.y,26,Deep);
   if(on)Icon(Hoop,p.x,p.y,53,Mint);
   if(hot&&clicking&&(row.Contains(pressStart)||pin.Contains(pressStart))){
    clicking=false;ClickSound();LeaveFrom(i);return;
   }
  }
  if(hints)Label(1031,731,520,43,T("Стрілки    Вибрати       Enter    Виїхати","Arrows    Select       Enter    Drive"),17,Muted,true);
  if(ActionButton(1033,787,513,67,Sprint,T("Виїхати","Drive")+"   /   "+depots[departure],true))LeaveFrom(departure);
 }
}
