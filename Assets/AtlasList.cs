using System.Collections.Generic;
using UnityEngine;
using U=UnityEngine.Vector2;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

public partial class Rivals {
 const int RowsPerPage=7;
 readonly List<int> shelf=new List<int>(64);
 int mapFocus=-1,mapTab,atlasPage,atlasFilter,atlasMode;
 bool atlasKeys;
 int mapPressed=-1,lastPreview=-1;
 V atlasOrigin;
 void CenterAtlas(){
  atlasOrigin=loc;lastPreview=mapPressed=-1;
 }
 // The map under the cursor is fixed. Live positions and the start
 // of the route still follow the simulation, including online coasting.
 void TrackAtlas(){
  if(!down&&!clicking&&Flat(loc-atlasOrigin).sqrMagnitude>1120*1120)CenterAtlas();
 }
 void BeginMapPress(){
  PlacePins();
  mapPressed=FindPin(pointer);
  int start=atlasPage*RowsPerPage;
  for(int j=start;j<Min(shelf.Count,start+RowsPerPage);j++)
   if(AtlasRow(j-start).Contains(pointer))mapPressed=shelf[j];
 }
 int PageCount=>Max(1,(shelf.Count+RowsPerPage-1)/RowsPerPage);
 int SiteKind(int i)=>i<meets.Length?0:i<FuelStart?1:2;
 Rect AtlasRow(int row)=>new Rect(986,245+51*row,566,47);
 Rect SiteRect(int id){
  U pt=BadgeAt(id);float r=PinSize(id)*.5f+3;
  return new Rect(pt.x-r,pt.y-r,2*r,2*r);
 }
 string ModeName(Discipline kind)=>kind==Discipline.Lap?T("Кільце","Circuit"):kind==Discipline.Trial?
  T("На час","Time trial"):kind==Discipline.Tour?T("Тур","Tour"):T("Спринт","Sprint");
 string RegionOf(V p){
  int best=-1;float min=2300*2300;
  for(int i=0;i<suburbs.Length;i++){
   float d=Flat(suburbs[i]-p).sqrMagnitude;
   if(d<min){min=d;best=i;}
  }
  if(best>=0)return names[best];
  for(int i=0;i<villages.Count;i++)if(Flat(villages[i].at-p).sqrMagnitude<860*860)return villages[i].label;
  if(p.x-Shore(p.z)<1300)return p.z>0?"Costa Verde":"Costa del Sole";
  if(p.z>5600)return "Alpi del Nord";
  if(p.x>6800)return p.z>0?"Monte Argento":"Pietra Rossa";
  if(p.z< -2500)return "Valle del Sud";
  return Zone(p)==0?"Porto Lume":"San Carlo";
 }
 string RegionLock(int i)=>Zone(Destination(i))==2?T("Заверши Costa Verde і Valle","Finish Costa Verde and Valle"):T("Заверши Porto Lume","Finish Porto Lume");
 bool Reachable(int id)=>Accessible(Zone(Destination(id)));
 void ListSites(){
  shelf.Clear();
  int end=mapTab==0?meets.Length:mapTab==1?FuelStart:Sites;
  for(int i=mapTab==0?0:mapTab==1?meets.Length:FuelStart;i<end;i++){
   if(mapTab==0){
    if(atlasMode!=0&&(int)meets[i].type!=atlasMode-1)continue;
    if(atlasFilter==1&&(Locked(i)||Has(i))||atlasFilter==2&&!Has(i))continue;
   }
   shelf.Add(i);
  }
  atlasPage=Clamp(atlasPage,0,PageCount-1);
 }
 void ShowPage(int tab,int page,bool focus=false){
  atlasKeys=focus;mapTab=tab;atlasPage=page;ListSites();mapFocus=focus&&shelf.Count>0?shelf[atlasPage*RowsPerPage]:-1;
 }
 void OpenMap(){
  mapOpen=true;wide=mapAll;mapFocus=-1;atlasKeys=false;CenterAtlas();
  int id=racing?active:marked;
  if(id>=0&&id<Sites){
   if(id<meets.Length)atlasMode=atlasFilter=0;
   ShowPage(SiteKind(id),0);
   atlasPage=Max(0,shelf.IndexOf(id))/RowsPerPage;
  }else ListSites();
 }
 void ScrollAtlas(int pages){
  if(pages!=0)ShowPage(mapTab,atlasPage+pages,true);
 }
 void MoveCursor(int step){
  ListSites();if(shelf.Count==0)return;
  int last=mapFocus<0?-1:shelf.IndexOf(mapFocus);
  int i=last>=0?(last+shelf.Count+step)%shelf.Count:
    (RowsPerPage*atlasPage+(step>0?0:shelf.Count-1))%shelf.Count;
  atlasKeys=true;atlasPage=i/RowsPerPage;mapFocus=shelf[i];
 }
 void AtlasInput(){
  float wheel=Input.mouseScrollDelta.y;
  if(wheel!=0||Tap(KeyCode.PageDown)||Tap(KeyCode.PageUp))
   ScrollAtlas(wheel>0||Tap(KeyCode.PageUp)?-1:1);
  if(Tap(KeyCode.LeftArrow)||Tap(KeyCode.RightArrow))
   ShowPage((mapTab+(Tap(KeyCode.RightArrow)?1:2))%3,0,true);
  if(Tap(KeyCode.DownArrow)||Tap(KeyCode.UpArrow))MoveCursor(Tap(KeyCode.DownArrow)?1:-1);
  if(Tap(KeyCode.Return)&&mapFocus>=0)ChooseSite(mapFocus);
 }
 bool MapTab(float x,float y,float w,float h,int glyph,string name,bool selected,Color primary){
  Rect r=new Rect(x,y,w,h);float hover=Hover(r);
  Fill(x,y,w,h,Color.Lerp(selected?C(0x20394A):C(0x142235),C(0x315064),hover));
  if(selected||hover>0)Fill(x,y+h-3,w,3,Alpha(primary,selected?1:hover));
  if(glyph>=0)Icon(glyph,x+21,y+h*.5f,21,selected?primary:Muted);
  Label(x+(glyph<0?3:37),y-1,w-(glyph<0?6:42),h,name,h>42?20:16,selected?White:Muted,true,glyph<0?M:L);
  return Hit(r);
 }
 bool MapSelectors(){
  if(MapTab(986,110,222,48,Flag,T("Події","Events")+"   "+meets.Length,mapTab==0,Fire)){ShowPage(0,0);return true;}
  if(MapTab(1213,110,175,48,Depot,T("Гаражі","Garages"),mapTab==1,Mint)){ShowPage(1,0);return true;}
  if(MapTab(1393,110,159,48,Plus,T("АЗС","Service"),mapTab==2,Ice)){ShowPage(2,0);return true;}
  if(mapTab==0){
   if(MapTab(986,169,70,37,-1,T("Усі","All"),atlasFilter==0,Ice)){atlasFilter=0;ShowPage(0,0);return true;}
   if(MapTab(1061,169,119,37,-1,T("Відкриті","Available"),atlasFilter==1,Mint)){atlasFilter=1;ShowPage(0,0);return true;}
   if(MapTab(1185,169,119,37,-1,T("Пройдені","Completed"),atlasFilter==2,Mint)){atlasFilter=2;ShowPage(0,0);return true;}
   if(MapTab(1316,169,236,37,Next,atlasMode==0?T("Усі дисципліни","All disciplines"):ModeName((Discipline)(atlasMode-1)),atlasMode!=0,Gold)){
    atlasMode=(atlasMode+1)%5;ShowPage(0,0);return true;
   }
   int done=0;
   for(int i=0;i<meets.Length;i++)if(Has(i))done++;
   Fill(986,223,371,5,Line);Fill(986,223,371*done/(float)meets.Length,5,Mint);
   Label(1365,206,184,36,T("Пройдено   ","Completed   ")+done+" / "+meets.Length,16,Mint,true,Rt);
  }else{
   Label(991,166,552,49,mapTab==1?T("Гаражі  /  Ремонт і збереження","Garages  /  Repairs and banking"):
    T("АЗС  /  Автоматичний ремонт","Service stations  /  Drive-through repairs"),20,mapTab==1?Mint:Ice,true);
   Fill(986,223,566,3,Line);
  }
  if(ActionButton(986,609,61,41,Prev,"",false,null,false,atlasPage>0)){ScrollAtlas(-1);return true;}
  if(ActionButton(1491,609,61,41,Next,"",false,null,false,atlasPage+1<PageCount)){ScrollAtlas(1);return true;}
  Label(1052,608,434,43,T("Сторінка   ","Page   ")+(atlasPage+1)+" / "+PageCount,18,White,true,M);
  return false;
 }
 void ListRow(int id,Rect area,int chosen){
  float y=area.y;
  bool hot=chosen==id,here=marked==id,lockSite=Locked(id),passedSite=id<meets.Length&&Has(id);
  Color color=Status(id);
  Fill(area.x,y,area.width,area.height,hot?C(0x263C50):here?C(0x14323D):C(0x121F30));
  if(hot||here)Fill(area.x,y,4,area.height,here?RouteTint:color);
  Icon(Glyph(id),1016,y+23,24,color);
  Label(1043,y,189,46,SiteName(id),20,White,true);
  string caption=mapTab==0?ModeName(meets[id].type):RegionOf(Destination(id));
  float dist=here&&HasGuide?gps.length:Flat(loc-Destination(id)).magnitude;
  Label(1240,y,136,46,caption,16,lockSite?Muted:color,true);
  Label(1383,y,91,46,Distance(dist),17,here?RouteTint:White,true,Rt);
  if(lockSite||passedSite)Icon(lockSite?LockIcon:Tick,1497,y+23,17,lockSite?Muted:Mint);
  Icon(here?Pin:Next,1530,y+23,18,here?RouteTint:hot?White:Muted);
 }
 void Profile(Meet m,float x,float y,float w,float h,Color c){
  if(!draw)return;
  float min=float.MaxValue,max=float.MinValue;
  const int samples=163;
  for(int i=0;i<=samples;i++){
   float z=m.path[m.NodeAt(m.Length*i/samples)].y;
   min=Min(min,z);max=Max(max,z);
  }
  U At(int i){
   int k=m.NodeAt(m.Length*i/samples);
   float t=(m.path[k].y-min)/Max(8,max-min);
   return new U(x+w*i/samples,y+h-3-(h-5)*t);
  }
  Fill(x,y+h,w,1.5f,Line);
  Use(null);GL.Begin(GL.QUADS);
  U p=At(0);
  for(int i=1;i<=samples;i++){
   U q=At(i);
   GL.Color(Alpha(c,.3f));GL.Vertex(p);GL.Vertex(q);
   GL.Color(Alpha(c,.04f));GL.Vertex3(q.x,y+h,0);GL.Vertex3(p.x,y+h,0);
   Segment(p,q,1.85f,c);p=q;
  }
  GL.End();
  Label(x+w+10,y-8,78,24,RoundToInt(max)+T(" м"," m"),15,White,true,Rt);
  Label(x+w+10,y+h-18,78,24,RoundToInt(min)+T(" м"," m"),15,Muted,true,Rt);
 }
 void Card(int id){
  if(id<0){
   Label(993,701,539,34,T("Немає подій за цим фільтром","No events match this filter"),19,Muted,true,M);
   return;
  }
  Color color=Status(id);bool race=id<meets.Length;
  Fill(986,665,566,179,C(0x111F30));
  Fill(986,665,4,179,color);
  RaceText(1009,673,324,42,SiteName(id),28,White);
  if(race){
   var m=meets[id];
   Label(1337,672,194,42,"+"+m.purse+" CR",22,Gold,true,Rt);
   Label(1010,712,524,33,FormatMeet(id)+"    /    "+Distance(m.Length)+"    /    "+m.gates+T(m.gates%100>=11&&m.gates%100<=14?" точок":m.gates%10==1?" точка":m.gates%10>=2&&m.gates%10<=4?" точки":" точок"," gates"),18,color,true);
   Profile(m,1010,751,433,43,color);
  }else{
   Label(1009,727,510,28,RegionOf(Destination(id)),19,White,true);
   Label(1009,759,510,32,id>=FuelStart?T("Проїдь під навісом, щоб відновити кузов.","Drive under the canopy to repair your car."):
    T("Знизь швидкість перед воротами до 15 км/год.","Slow to 15 km/h at the entrance."),17,color,true);
  }
  string foot=!Reachable(id)?RegionLock(id):Locked(id)?Need(id):racing?T("GPS прив’язано до поточного заїзду","GPS follows your active race"):
   marked==id?T("Маршрут прокладено","Route active"):race&&Has(id)?T("Пройдено   /   Повторний заїзд","Complete   /   Race again"):
   T("Вибери, щоб прокласти маршрут","Select to set a route");
  Label(1010,802,520,34,foot,17,Locked(id)?Gold:Mint,true);
 }
}
