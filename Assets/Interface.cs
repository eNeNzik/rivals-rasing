using UnityEngine;
using static UnityEngine.Mathf;
public partial class Rivals{
 AudioClip uiHover,uiTap;
 Rect hoverArea,hoverNext;
 float overSince,nextTone;
 int dragging=-1;
 bool population;
 void ButtonAudio(){
  uiHover=Resources.Load<AudioClip>("UiHover");
  uiTap=Resources.Load<AudioClip>("UiTap");
 }
 void ClickSound(){
  if(!testing&&uiSound&&uiTap){
   uiSound.pitch=1+.045f*Sin(Time.unscaledTime*8);
   uiSound.PlayOneShot(uiTap,.17f);nextTone=Time.unscaledTime+.095f;
  }
 }
 float Hover(Rect r){
  if(!draw||!r.Contains(pointer))return 0;
  hoverNext=r;
  return r!=hoverArea?0:SmoothStep(0,1,(Time.unscaledTime-overSince)*8);
 }
 void EndHover(){
  if(hoverNext==hoverArea)return;
  overSince=Time.unscaledTime;hoverArea=hoverNext;
  if(testing||!uiHover||!uiSound||overSince<nextTone||down||hoverArea.width==0||!Application.isFocused)return;
  uiSound.pitch=1+.05f*Sin(overSince*7);
  uiSound.PlayOneShot(uiHover,.023f);nextTone=overSince+.095f;
 }
 void KeyFace(float x,float y,float w,float h,float cut,Color top,Color bottom){
  Use(null);GL.Begin(GL.QUADS);
  GL.Color(top);GL.Vertex3(x+cut,y,0);GL.Vertex3(x+w,y,0);
  GL.Color(bottom);GL.Vertex3(x+w-cut,y+h,0);GL.Vertex3(x,y+h,0);GL.End();
 }
 void KeyCap(Rect r,string label,int glyph,bool primary,bool warn,bool enabledButton,string key){
  float x=r.x,y=r.y,w=r.width,h=r.height;
  bool hot=enabledButton&&r.Contains(pointer),held=hot&&down&&r.Contains(pressStart);
  float t=hot?Hover(r):0;
  float cut=Min(13,h*.18f);
  y+=held?2.2f:-1.6f*t;
  Color accent=warn?C(0xFF7852):primary?C(0xFFBE83):Ice;
  Color text=enabledButton?warn?C(0xFFAD91):White:Muted;
  Color top=primary?C(0xFF703D):C(0x263B52);
  Color low=primary?C(0xE7411E):C(0x101D30);
  top=Color.Lerp(top,primary?C(0xFF9560):C(0x275975),t);
  low=Color.Lerp(low,primary?C(0xFF4B25):C(0x163449),t);
  if(held){top*=.73f;top.a=1;}
  if(!enabledButton){top=Ink;low=Deep;}
  Slab(x,y+(held?2:4),w,h,Alpha(Deep,.62f),cut);
  Slab(x,y,w,h,enabledButton?Color.Lerp(primary?C(0xFF8654):C(0x435970),accent,t):Line,cut);
  KeyFace(x+1.5f,y+1.5f,w-3,h-3,cut,top,low);
  if(enabledButton){
   Slab(x+cut+1,y+1,w-cut-3,1.3f,Alpha(White,primary?.39f:.15f),1);
   Slab(x+1,y+h-3,Min(w-cut-2,(primary?.32f:.12f)*w+t*.60f*w),2.5f,Alpha(accent,.72f),1);
  }
  if(label.Length==0){Icon(glyph,x+w/2,y+h/2,Min(27,h*.55f)+2*t,hot?accent:text);return;}
  float box=Min(55,h*.84f),cx=x+cut*.5f+box*.5f+5;
  Slab(x+4,y+4,box+cut,h-8,Alpha(Deep,primary?.19f:.40f),Max(4,cut-1.3f));
  Icon(glyph,cx+t*2,y+h/2,Min(31,h*.451f),enabledButton&&!primary?accent:text);
  if(primary)for(int a=0;a<3;a++)Slab(x+w-24-a*12,y+3,cut+5,h-6,Alpha(White,.09f+.08f*t),cut);
  float keyWidth=w<258?Clamp((key?.Length??0)*10+16,38,60):74;
  float inset=w<258?16:27;
  float start=x+box+cut+12+t*3,space=x+w-start-(key!=null?keyWidth+inset+9:cut+8);
  if(primary)RaceText(start,y-1,space,h,label,25,text);
  else Label(start,y-1,space,h,label,20,text,true);
  if(key!=null)Pill(x+w-keyWidth-inset,y+h/2-15,keyWidth,30,key,Alpha(Deep,.79f),White);
 }
 int Amount(int row,float y,int value,int limit,string title,int glyph,bool percent=false){
  Icon(glyph,432,y+22,29,Ice);
  Label(466,y,504,45,title,23,White,true);
  Label(984,y,202,45,percent?value+"%":value+"  /  "+limit,25,Ice,true,Rt);
  if(ActionButton(409,y+59,71,50,Minus,"",false,null,false,value>0))value--;
  if(ActionButton(1121,y+59,71,50,Plus,"",false,null,false,value<limit))value++;
  Rect track=new Rect(493,y+57,614,53);
  Hover(track);
  if(!down)dragging=-1;
  if(down&&dragging<0&&track.Contains(pressStart))dragging=row;
  if(dragging==row||Hit(track))value=RoundToInt(limit*Clamp01((pointer.x-507)/586));
  float amount=value/(float)limit;
  Fill(507,y+80,586,7,Line);Fill(507,y+80,586*amount,7,Ice);
  for(int k=0;k<=10;k++)Fill(507+k*58.6f,y+94,2,5,Muted);
  Icon(Ball,507+amount*586,y+83,26,Deep);Icon(Ball,507+amount*586,y+83,18,White);
  return Clamp(value,0,limit);
 }
 void CameraSlider(){
  cameraFollow=Amount(2,585,cameraFollow,100,T("Чутливість камери в поворотах","Chase camera sensitivity"),Target,true);
  Label(507,687,277,30,T("Більше видно бік авто","Wider side view"),17,Muted,true);
  Label(816,687,277,30,T("Прямо за авто","Locked behind"),17,Muted,true,Rt);
 }
 void PopulationPanel(){
  RaceText(410,181,775,57,T("ТРАФІК І СУПЕРНИКИ","TRAFFIC & RIVALS"),34,White);
  civilLimit=Amount(0,271,civilLimit,200,T("Цивільні авто","Civilian vehicles"),Auto);
  freeLimit=Amount(1,431,freeLimit,100,T("Суперники у вільній їзді","Free roam rivals"),Person);
  Rule(410,571,784);
  Label(410,583,780,40,T("У гонках діє окремий склад учасників.","Race grids are independent of free roam."),20,White,true);
  Label(410,626,780,43,T("Високі значення можуть знизити FPS.","High traffic settings may reduce frame rate."),18,Muted);
  if(ActionButton(407,728,349,69,Back,T("Назад","Back"),true,"ESC")){population=false;Save();}
  if(ActionButton(785,728,405,69,Retry,T("Типові значення","Restore defaults"))){civilLimit=50;freeLimit=20;}
 }
}
