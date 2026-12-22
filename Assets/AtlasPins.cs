using UnityEngine;
using U=UnityEngine.Vector2;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

public partial class Rivals {
 U[] pinAt;
 float[] pinRadius;
 bool[] pinVisible;
 Rect[] pinCaption;
 U lastAnchor;
 long lastMapMask=-1;
 bool mapWasWide;
 const float PinMargin=4;
 const float AtlasTop=112,AtlasLeft=47;
 U BadgeAt(int i){
  PlacePins();return pinAt[i];
 }
 float PinSize(int i)=>i>=FuelStart?(wide?18:25):i>=meets.Length?(wide?25:34):wide?(Locked(i)?22:27):34;
 bool PinArea(U p,float margin){
  if(p.x<AtlasLeft+margin+5||p.x>954-margin||p.y<AtlasTop+margin+6||p.y>834-margin)return false;
  if(p.x>801-margin&&p.y<251+margin||p.x<272+margin&&p.y<214+margin)return false;
  if(p.y>766-margin&&(wide||p.x>774-margin))return false;
  if(wide&&p.x<230+margin&&p.y<513+margin)return false;
  return true;
 }
 bool PinClear(U p,float r,int i){
  if(!PinArea(p,r)||(p-WorldMap(atlasOrigin)).sqrMagnitude<(23+r)*(23+r))return false;
  for(int j=0;j<i;j++){
   if(!pinVisible[j])continue;
   float pad=pinRadius[j]+r+PinMargin;
   if((pinAt[j]-p).sqrMagnitude<pad*pad)return false;
  }
  if(wide)for(int j=0;j<suburbs.Length;j++){
   U tag=TownSpot(j);
   if(Abs(p.x-tag.x)<56+r&&Abs(p.y-tag.y)<17+r)return false;
  }
  return true;
 }
 U TownSpot(int i){
  U spot=WorldMap(suburbs[i])+new U(i==0?12:0,0);
  U delta=spot-WorldMap(atlasOrigin);
  if(Abs(delta.x)<76&&Abs(delta.y)<35)spot.y+=spot.y<448?43: -43;
  return spot;
 }
 bool CaptionRoom(Rect r){
  if(!PinArea(r.min,4)||!PinArea(r.max,4)||r.Overlaps(new Rect(472,445,62,64))||
     r.Overlaps(new Rect(797,118,153,140))||r.Overlaps(new Rect(55,117,228,80)))return false;
  for(int j=0;j<Sites;j++){
   if(!pinVisible[j])continue;
   var at=pinAt[j];float d=pinRadius[j]+2;
   if(r.Overlaps(new Rect(at.x-d,at.y-d,d+d,d+d))||r.Overlaps(pinCaption[j]))return false;
  }
  return true;
 }
 void PlacePins(){
  if(pinAt==null||pinAt.Length!=Sites){
   pinAt=new U[Sites];pinVisible=new bool[Sites];pinRadius=new float[Sites];pinCaption=new Rect[Sites];
   lastMapMask=-1;
  }
  U carAt=new U(atlasOrigin.x,atlasOrigin.z);
  if(lastMapMask==completed&&mapWasWide==wide&&lastAnchor==carAt)return;
  lastMapMask=completed;mapWasWide=wide;lastAnchor=carAt;
  // Assign the event and garage pins first, then the service markers.
  // The line always points to the exact start, even when the symbol
  // had to move to avoid a neighbouring pin or a text hit box.
  for(int i=0;i<Sites;i++){
   pinCaption[i]=default;
   U p=WorldMap(Destination(i));pinAt[i]=p;
   pinVisible[i]=false;
   if(!atlasFrame.Contains(p))continue;
   float pad=PinSize(i)*.5f+4;pinRadius[i]=pad;
   U aim=p;
   if(!PinClear(p,pad,i)){
    float best=float.MaxValue;
    for(int n=1;n<=21;n++){
     float d=8+n*12;
     if(d>best)break;
     int angles=Max(12,n*5);
     for(int j=0;j<angles;j++){
      float t=2*PI*(j+.13f*n)/angles;
      U q=p+new U(Cos(t),Sin(t))*d;
      if(!PinClear(q,pad,i))continue;
      // Avoid leader lines that would cut through an existing icon.
      float cost=d;
      for(int k=0;k<i;k++){
       if(!pinVisible[k])continue;
       U v=pinAt[k]-p;
       float u=Clamp01(U.Dot(v,q-p)/(d*d));
       if(u>.19f&&u<.98f&&(v-(q-p)*u).sqrMagnitude<pinRadius[k]*pinRadius[k])cost+=17;
      }
      if(cost>=best)continue;
      aim=q;best=cost;
     }
    }
    if(best==float.MaxValue)continue;
   }
   pinVisible[i]=true;pinAt[i]=aim;
  }
  if(wide)return;
  for(int i=0;i<FuelStart;i++){
   if(!pinVisible[i])continue;
   float w=SiteName(i).Length*9+18;
   for(int side=1;side>=-1;side-=2){
    U q=pinAt[i];
    var r=new Rect(q.x+(side>0?24:-w-24),q.y-14,w,28);
    if(!CaptionRoom(r))continue;
    pinCaption[i]=r;break;
   }
  }
 }
 int FindPin(U p){
  for(int i=0;i<Sites;i++){
   if(!pinVisible[i])continue;
   if(!PrimaryPin(i,lastPreview)&&i!=mapFocus){if((pinAt[i]-p).sqrMagnitude<12*12)return i;continue;}
   float d=pinRadius[i];
   if((pinAt[i]-p).sqrMagnitude<d*d||pinCaption[i].Contains(p))return i;
  }
  return -1;
 }
 bool PrimaryPin(int id,int preview){
  if(id==marked||id==preview)return true;
  if(racing)return id==active||id>=FuelStart;
  if(mapTab!=0)return SiteKind(id)==mapTab;
  return atlasMode==0&&atlasFilter==0||shelf.Contains(id);
 }
 // Local place names occupy unclaimed space around settlements.
 readonly Rect[] townText=new Rect[64];
 void Neighbourhoods(){
  if(wide||!draw)return;
  int namesDrawn=0;
  void PlaceName(V place,string name,bool major){
   var q=WorldMap(place);
   if(!atlasFrame.Contains(q))return;
   float w=name.Length*(major?11:9)+20;
   for(int j=0;j<3;j++){
    var r=new Rect(q.x-w*.5f,q.y-(j==0?50:j==1?-36:77),w,25);
    if(!CaptionRoom(r))continue;
    bool clear=true;
    for(int k=0;k<namesDrawn;k++)if(townText[k].Overlaps(r)){clear=false;break;}
    if(!clear)continue;
    townText[namesDrawn++]=r;
    Slab(r.x,r.y,w,r.height,Alpha(Deep,.74f),5);
    Label(r.x+4,r.y-1,w-8,r.height,name,major?17:15,major?White:Muted,true,M);break;
   }
  }
  for(int i=0;i<suburbs.Length;i++)PlaceName(suburbs[i],names[i],true);
  foreach(var v in villages)PlaceName(v.at,v.label,false);
  PlaceName(XZ(980,0),"Porto Lume",true);
  PlaceName(XZ(4750,980),"San Carlo",true);
 }
 void PaintSites(int chosen){
  if(!draw)return;
  for(int i=0;i<Sites;i++){
   if(!pinVisible[i])continue;
   U at=pinAt[i],origin=WorldMap(Destination(i));
   if(at==origin||!PrimaryPin(i,chosen))continue;
   Color c=i==marked?RouteTint:i==chosen?White:Alpha(Status(i),.68f);
   Stroke(origin,at,i==marked||chosen==i?2.5f:1.4f,c);
   Icon(Ball,origin.x,origin.y,5,c);
  }
  for(int i=0;i<Sites;i++){
   if(!pinVisible[i])continue;
   U p=pinAt[i];Rect r=pinCaption[i];
   bool on=i==chosen||i==marked;
   if(!PrimaryPin(i,chosen)){
    Icon(Ball,p.x,p.y,11,Ink);Icon(Ball,p.x,p.y,6,Alpha(Status(i),.68f));continue;
   }
   if(r.width>0){
    Slab(r.x-4,r.y,r.width+8,r.height,on?Status(i):Ink,5);
    Label(r.x+2,r.y,r.width-4,r.height,SiteName(i),16,on?Deep:White,true,M);
   }
   SiteIcon(i,p,PinSize(i),on,true);
  }
  if(chosen>=0&&pinVisible[chosen]){
   U at=pinAt[chosen];
   float d=PinSize(chosen);
   Icon(Hoop,at.x,at.y,d+14+3*Sin(Time.unscaledTime*4),Alpha(Status(chosen),.73f));
  }else if(!wide&&chosen>=0){
   U v=WorldMap(Destination(chosen))-atlasFrame.center;
   U dest=atlasFrame.center+v/Max(1,Max(Abs(v.x)/392,Abs(v.y)/284));
   if(PinArea(dest,16)){
    U n=v.normalized;
    Icon(Ball,dest.x,dest.y,42,Deep);Icon(Glyph(chosen),dest.x,dest.y,24,Status(chosen));
    Icon(Arrow,dest.x+n.x*29,dest.y+n.y*29,17,Status(chosen),Atan2(n.x,-n.y)*Rad2Deg);
   }
  }
 }
 void MapKey(){
  if(!wide)return;
  Fill(66,224,150,268,Alpha(Deep,.69f));
  Label(80,231,125,33,T("ПОЗНАЧКИ","KEY"),15,Muted,true);
  void Legend(int row,Color c,int glyph,string name){
   float y=278+31*row;
   Icon(glyph,91,y,20,c);
   Label(112,y-16,98,32,name,16,White,true);
  }
  Legend(0,Fire,Sprint,ModeName(Discipline.Sprint));
  Legend(1,Gold,Flag,ModeName(Discipline.Lap));
  Legend(2,Lilac,Watch,ModeName(Discipline.Trial));
  Legend(3,Itinerary,RoadIcon,ModeName(Discipline.Tour));
  Legend(4,Mint,Depot,T("Гараж","Garage"));
  Legend(5,Ice,Plus,T("Ремонт","Repair"));
  Legend(6,Muted,LockIcon,T("Закрито","Locked"));
 }
 void MapScale(){
  float len=wide?.011f*3.04f*3000:.195f*500;
  float x=909-len;
  Fill(x-19,774,len+41,50,Alpha(Deep,.82f));
  Label(x,777,len,22,wide?T("3 км","3 km"):T("500 м","500 m"),15,White,true,M);
  Fill(x,807,len,2,White);Fill(x,801,2,8,White);Fill(x+len-2,801,2,8,White);
  Fill(x+len*.5f-1,804,2,5,White);
 }
 void Atlas(){
  Fill(-2000,-2000,6000,6000,Deep);
  Logo(48,49);RaceText(126,22,331,71,"VALDORIA",45,White);
  if(ActionButton(487,29,229,54,Target,T("Біля мене","Near me"),!wide)){wide=mapAll=false;CenterAtlas();Save();}
  if(ActionButton(735,29,238,54,Peak,T("Уся карта","Full map"),wide)){wide=mapAll=true;CenterAtlas();Save();}
  if(!racing&&marked>=0&&ActionButton(1025,29,298,54,Cross,T("Зняти мітку","Clear marker")))marked=-1;
  if(ActionButton(1348,29,204,54,Back,T("Закрити","Close"))){mapFocus=-1;mapOpen=false;return;}
  RefreshGuide();ListSites();
  if(MapSelectors())return;
  TrackAtlas();PlacePins();
  int hot=atlasKeys?-1:FindPin(pointer);
  int start=atlasPage*RowsPerPage,end=Min(shelf.Count,start+RowsPerPage);
  if(hot>=0){
   if(clicking&&mapPressed==hot){clicking=false;ChooseSite(hot);return;}
   Hover(SiteRect(hot));
  }
  for(int j=start;j<end;j++){
   Rect row=AtlasRow(j-start);
   if(atlasKeys||!row.Contains(pointer))continue;
   hot=shelf[j];
   Hover(row);
   if(clicking&&row.Contains(pressStart)&&mapPressed==hot){clicking=false;ChooseSite(hot);return;}
  }
  int focus=hot>=0?hot:mapFocus;
  int preview=focus;
  if(preview<0&&end>start){
   int activeRow=shelf.IndexOf(racing?active:marked);
   preview=activeRow>=start&&activeRow<end?shelf[activeRow]:shelf[start];
  }
  lastPreview=preview;
  for(int j=start;j<end;j++)ListRow(shelf[j],AtlasRow(j-start),preview);
  Card(preview);
  Fill(45,110,916,734,Line);
  var view=Reader(atlasFrame,false);
  if(wide)Fill(47,112,912,730,White,region);else RoadLayer(view,false);
  if(!racing){
   if(preview!=marked&&(focus>=0||marked<0))Preview(preview,view);
   DrawGuide(atlasFrame,false);
  }else Preview(active,view);
  if(wide)TownLabels();else Neighbourhoods();
  MapKey();MapScale();
  Slab(65,130,201,42,Ink,6);
  Icon(Heading,89,151,19,White);Label(111,130,143,41,T("ВАШЕ АВТО","YOUR CAR"),15,White,true);
  if(HasGuide){
   Slab(65,177,201,37,Ink,5);Icon(Pin,89,195,20,RouteTint);
   Label(109,176,146,38,"GPS   "+Distance(gps.length),17,RouteTint,true);
  }
  Compass(new U(889,177),53,53,0);
  // Keep hover targets above moving online markers.
  if(online&&netMap)foreach(var c in netCars){
   if(c.kind!=0||c.id==userId||c.parked)continue;
   var pt=WorldMap(MapPosition(c));if(!OnChart(pt))continue;
   Icon(Ball,pt.x,pt.y,20,Deep);Icon(Ball,pt.x,pt.y,14,NetTint(c));
   if(hot<0&&(pt-pointer).sqrMagnitude<330)Label(pt.x+12,pt.y-17,172,36,c.name,16,White,true);
  }
  U live=WorldMap(loc);
  bool overCar=hot>=0&&pinVisible[hot]&&(pinAt[hot]-live).sqrMagnitude<42*42;
  if(overCar)PlayerMark(live,22);
  PaintSites(preview);
  if(!overCar)PlayerMark(live,FindPin(live)<0?26:17);
  if(hints){
   Label(48,847,1040,43,racing?T("Під час гонки маршрут веде до контрольних точок.","Navigation follows the course during a race."):
    T("Колесо   Сторінки       Стрілки   Вибір       Enter   Прокласти маршрут","Wheel   Pages       Arrows   Select       Enter   Set route"),16,Muted,true);
   Label(1100,847,449,43,BindName(KeyCode.Tab)+T("    Закрити карту","    Close map"),16,Muted,true,Rt);
  }
 }
}
