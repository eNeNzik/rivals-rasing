using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using System.Collections.Generic;
public partial class Rivals{
 struct DirectionBoard{
  public V center,dir;
  public int road,exit,turn;
  public float distance;
  public string caption;
 }
 readonly List<DirectionBoard> guideBoards=new List<DirectionBoard>();
 // Pick actual outbound arms of the surveyed road graph. A sign only points
 // to a turn on the near carriageway and states the measured road distance.
 void Directions(){
  foreach(int id in new[]{126,147,184,40,41,42,43,44,45,46,47,48,148,160,260,265,255,262,264,257,177,194}){
   var road=routes[id];
   float length=Extent(road);
   for(int step=-1;step<=1;step+=2){
    float placed=-999;
    var list=road.choices;
    for(int index=0;index<list.Count;index++){
     var t=list[step>0?index:list.Count-index-1];
     float travel=step==1?t.enter:length-t.enter;
     if(travel<109||travel-placed<873||t.route<126||t.route>=220&&t.route<252)continue;
     var link=routes[t.route];
     if(string.IsNullOrEmpty(link.title)||link.gravel)continue;
     StreetAt(road,t.enter,step,out var tangent,out _);
     int turning=Extent(link)-t.exit>t.exit?1:-1;
     StreetAt(link,t.exit,turning,out V aim,out _);
     float side=V.Dot(aim,V.Cross(V.up,tangent));
     if(Abs(side)<.568f)continue;
     float back=Min(200,travel-29);
     V center=StreetAt(road,t.enter-back*step,step,out var f,out _);
     if(ServiceEdge(center)||Clearance(center,id)<17||WaterMargin(center,6))continue;
     V across=V.Cross(V.up,f);
     var foot=AtPaving(center+across*(road.width+2.576f));
     if(!Vacant(foot,1.04f)||Decked(foot,1.411f))continue;
     int target=t.route;
     string text=target>=149&&target<=152?"AURELIA":target>=186&&target<=189?"GALLERIA":link.title.ToUpperInvariant();
     if(text.StartsWith("VIA "))text=text.Substring(4);
     if(text.Length>14)text=text.Substring(text.LastIndexOf(' ')+1);
     if(text.Length>14)continue;
     var board=new DirectionBoard{road=id,exit=target,center=AtPaving(center),dir=f,turn=side>0?1:-1,caption=text,distance=back};
     guideBoards.Add(board);
     BuildGuide(board,foot,across,road.width);
     placed=travel;
    }
   }
  }
  Debug.Log("DIRECTIONS boards="+guideBoards.Count);
 }
 void BuildGuide(DirectionBoard item,V foot,V across,float width){
  Block(foot,"gantry",.426f);
#if !RR_BOT
  var m=Blocks(foot);var d=Trimwork(foot);
  var front=-item.dir;
  var q=Q.LookRotation(front);
  int zincTone=0xA7B1B4,ink=0xF0F6EC;
  bool highway=width>=6.81f;
  V sign=item.center+across*(width*.514f)+V.up*6.85f;
  V top=foot;top.y=sign.y+.748f;
  m.Tube(trackSlab,0x777B72,foot-V.up*.338f,foot+V.up*.464f,.487f,.472f,12);
  m.Tube(49,zincTone,foot,top,.235f,.184f,11);
  m.Box(0,0x313C43,sign,new V(6.94f,2.219f,.156f),q);
  m.Box(49,zincTone,sign+front*.082f,new V(6.866f,2.15f,.026f),q);
  m.Box(0,highway?0x13563E:0x205681,sign+front*.114f,new V(6.722f,2.036f,.049f),q);
  V display=sign+front*.159f;
  float scale=Min(.533f,4.986f/(item.caption.Length*1.06f));
  Lettering(m,display+V.up*.39f-across*.59f,front,item.caption,scale,50,ink,.156f);
  Lettering(m,display-V.up*.42f-across*.59f,front,RoundToInt(item.distance/10)*10+" M",.366f,50,ink,.137f);
  V arrow=display+across*2.601f;
  V tip=arrow+V.up*.502f+across*.411f*item.turn;
  V stem=arrow-across*(.389f*item.turn)-V.up*.519f;
  m.Beam(50,ink,stem,tip,.147f,.027f);
  m.Beam(50,ink,tip,tip-across*.611f*item.turn-V.up*.113f,.136f,.031f);
  m.Beam(50,ink,tip,tip+across*.041f*item.turn-V.up*.651f,.136f,.043f);
  for(int s=-1;s<=1;s+=2){
   V offset=V.up*(s*.561f);
   V end=sign+offset-across*3.211f-front*.176f;
   V post=foot;post.y=end.y;
   m.Beam(49,zincTone,post,end,.231f,.167f);
   for(float k=0;k<(post-end).magnitude-1.231f;k+=1.1f){
    V a=end+across*k;
    d.Beam(49,zincTone,a,a-offset*2+across*1.126f,.075f,.081f);
   }
   V bracket=sign+across*s*1.737f+V.up*.996f;
   d.Beam(49,zincTone,bracket-front*.211f,bracket+front*.715f,.079f,.072f);
   d.Box(neon,0xFAEFCC,bracket+front*.65f-V.up*.068f,new V(1.016f,.077f,.21f),q);
  }
#endif
 }
}
