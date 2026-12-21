using UnityEngine;
using static UnityEngine.Mathf;
using U=UnityEngine.Vector2;
public partial class Rivals{
 const int Flag=0,Sprint=1,Watch=2,Depot=3,LockIcon=4,Tick=5,Heading=6,Pin=7,Gear=8,Auto=9,AudioIcon=10,Globe=11,RoadIcon=12,Person=13,Peak=14,Fold=15,Prev=16,Next=17,Cross=18,Go=19,Plus=20,Minus=21,Power=22,Play=23,Retry=24,Arrow=25,Bolt=26,Gauge=27,Slashes=28,Tiles=29,Hoop=30,Ball=31,Cash=32,Target=33,Wheel=34,Back=35,Gate=36,PauseIcon=37,Warn=38;
 const TextAnchor L=TextAnchor.MiddleLeft,M=TextAnchor.MiddleCenter,Rt=TextAnchor.MiddleRight;
 static Color C(int hex,float a=1)=>new Color((hex>>16&255)/255f,(hex>>8&255)/255f,(hex&255)/255f,a);
 static Color Alpha(Color c,float a)=>new Color(c.r,c.g,c.b,a);
 static Color Deep=C(0x09101C),Ink=C(0x0D1726,.96f),Slate=C(0x1B293D),Line=C(0x35465A),Muted=C(0xACBDD0),White=C(0xF5F9FF),Fire=C(0xFF5E32),Ice=C(0x51E3FF),Mint=C(0x4FF4B4),Gold=C(0xFFC64F),Lilac=C(0xC7A1FF);
 Font face,heavy;Texture2D symbols,fade,chart;Vector2 pressStart;bool down;
 void Fill(float x,float y,float w,float h,Color color,Texture tex=null){if(w>0&&h>0)Quad(x,y,w,h,color,tex);}
 void Label(float x,float y,float w,float h,string s,int size,Color color,bool bold=false,TextAnchor align=L){
  TextLine(x,y,w,h,s,size,color,bold,align);
 }
 void RaceText(float x,float y,float w,float h,string s,int size,Color color,TextAnchor align=L){
  TextLine(x,y,w,h,s,size,color,false,align,true);
 }
 void Use(Texture texture){dials.mainTexture=texture?texture:Texture2D.whiteTexture;dials.SetFloat("_Font",0);dials.SetPass(0);}
 void Slab(float x,float y,float w,float h,Color c,float cut=10){
  if(!draw||w<=0)return;
  Use(null);GL.Begin(GL.QUADS);GL.Color(c);
  GL.Vertex3(x+cut,y,0);GL.Vertex3(x+w,y,0);GL.Vertex3(x+w-cut,y+h,0);GL.Vertex3(x,y+h,0);GL.End();
 }
 void Stroke(U a,U b,float thickness,Color c){
  if(!draw)return;Use(null);GL.Begin(GL.QUADS);Segment(a,b,thickness,c);GL.End();
 }
 void Segment(U a,U b,float width,Color c){
  U n=new U(b.y-a.y,a.x-b.x).normalized*(width*.5f);GL.Color(c);
  GL.Vertex(a-n);GL.Vertex(b-n);GL.Vertex(b+n);GL.Vertex(a+n);
 }
 void Crop(Texture t,float x,float y,float w,float h,float u,float v,float uw,float vh,Color c){
  if(!draw)return;Use(t);GL.Begin(GL.QUADS);GL.Color(c);
  Vertex(new U(u,v+vh),x,y);Vertex(new U(u+uw,v+vh),x+w,y);
  Vertex(new U(u+uw,v),x+w,y+h);Vertex(new U(u,v),x,y+h);GL.End();
 }
 void Icon(int glyph,float x,float y,float size,Color c,float degrees=0){
  if(!draw||glyph<0)return;
  float u=(glyph%8)/8f,v=1-(glyph/8+1)/8f;
  float co=Cos(degrees*Deg2Rad)*size*.5f,si=Sin(degrees*Deg2Rad)*size*.5f;
  Use(symbols);GL.Begin(GL.QUADS);GL.Color(c);
  Vertex(new U(u,v+.125f),x-co+si,y-co-si);Vertex(new U(u+.125f,v+.125f),x+co+si,y+si-co);
  Vertex(new U(u+.125f,v),x+co-si,y+co+si);Vertex(new U(u,v),x-co-si,y+co-si);GL.End();
 }
 void Pill(float x,float y,float w,float h,string key,Color c,Color text){
  Slab(x,y,w,h,c,4);Label(x+3,y-1,w-6,h,key,16,text,true,M);
 }
 bool Hit(Rect r){
  if(!clicking||!r.Contains(pointer)||!r.Contains(pressStart))return false;
  clicking=false;ClickSound();return true;
 }
 bool ActionButton(float x,float y,float w,float h,int glyph,string label,bool primary=false,string key=null,bool warn=false,bool enabledButton=true){
  if(key!=null)key=!hints?null:key switch {"ESC"=>BindName(KeyCode.Escape),"ENTER"=>BindName(KeyCode.Return),"F5"=>BindName(KeyCode.F5),"F6"=>BindName(KeyCode.F6),_=>key};
  var r=new Rect(x,y,w,h);
  if(draw)KeyCap(r,label,glyph,primary,warn,enabledButton,key);
  return enabledButton&&Hit(r);
 }
 void Logo(float x,float y){
  Slab(x,y,23,24,Fire,13);Slab(x+15,y,23,24,Fire,13);Slab(x+30,y,23,24,White,13);
 }
 void Rule(float x,float y,float w){Fill(x,y,w,1,Line);}
 void Window(float x,float y,float w,float h){
  Fill(-1700,-1500,5000,4000,C(0x020813,.72f));
  Fill(x+8,y+12,w,h,C(0x02050A,.49f));Fill(x,y,w,h,Ink);Rule(x,y,w);
  Slab(x,y,138,5,Fire,4);Slab(x+143,y,18,5,Fire,4);Slab(x+166,y,9,5,Fire,4);
 }
}
