using UnityEngine;
using V=UnityEngine.Vector3;
using U=UnityEngine.Vector2;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals{
 int FuelStart=>meets.Length+doors.Length;
 int Sites=>FuelStart+stations.Count;
 V Destination(int i)=>i>=FuelStart?stations[i-FuelStart].point:i<meets.Length?meets[i].path[0]:doors[i-meets.Length];
 string SiteName(int i)=>i>=FuelStart?T("АЗС ","Fuel ")+(1+i-FuelStart).ToString("00"):i<meets.Length?meets[i].name:depots[i-meets.Length];
 bool Locked(int i)=>i>=FuelStart?!Accessible(Zone(Destination(i))):i<meets.Length&&!Open(i);
 Color Status(int i)=>i>=FuelStart?Ice:i>=meets.Length?Mint:i==0?Gold:meets[i].seconds>0?Lilac:Fire;
 int Glyph(int i)=>i>=FuelStart?Plus:i>=meets.Length?Depot:i==0?Flag:meets[i].seconds>0?Watch:Sprint;
 string Distance(float d)=>d<1000?RoundToInt(d)+T(" м"," m"):(d/1000).ToString("0.0")+T(" км"," km");
 bool wide;Texture2D region,relief;
 bool OutsideCity=>loc.x>3210||loc.z>1520||loc.z< -1950;
 U Map(V p)=>wide?new U(150+(p.x-5000)*.011f,120+p.z*.011f):new U(150+(p.x-1040)*.064f,120+(p.z+210)*.064f);
 U WorldMap(V p){if(!wide)return new U(503+(p.x-loc.x)*.195f,477-(p.z-loc.z)*.195f);U q=Map(p);return new U(47+q.x*3.04f,842-q.y*3.04f);}
 void MakeChart(){
  radarPoints=new U[Sites];stationDots=new U[stations.Count];wide=true;PlotChart();region=chart;wide=false;PlotChart();
  if(gps==null)gps=new RoadGuide(this);
 }
 void PlotChart(){
  const int W=1500,H=1200;chart=new Texture2D(W,H,TextureFormat.RGBA32,true);chart.wrapMode=TextureWrapMode.Clamp;
  var px=new Color32[W*H];
  Color low=C(0x172B3B),high=C(0x324758),sea=C(0x0A415A),grid=C(0x92CAD8);
  for(int y=0;y<H;y++)for(int x=0;x<W;x++){
   float east=(x*.2f-150)/(wide?.011f:.064f)+(wide?5000:1040),north=(y*.2f-120)/(wide?.011f:.064f)-(wide?0:210);
   float elevation=Height(east,north);
   Color bg=Color.Lerp(low,high,Clamp01(elevation/225f));
   if(Repeat(elevation,19)<.67f)bg=Color.Lerp(bg,grid,.13f);
   float waterline=landform.Level(east,north);
   if(east<Shore(north))bg=sea;
   else if(waterline> -32&&waterline>=elevation-.48f)bg=Color.Lerp(C(0x0A5070),C(0x348497),Clamp01(1-(waterline-elevation)*.33f));
   if(OnApron(XZ(east,north))||Jetty(XZ(east,north),out _)||PortAccess(XZ(east,north)))bg=C(0x58768A);
   if(east>7170&&north< -2700&&east<7890&&north> -3410&&HaulGap(XZ(east,north))<8)bg=C(0x8F826C);
   if(Abs(east-Shore(north))<4)bg=Color.Lerp(grid,sea,.4f);
   if(y%100==0||x%100==0)bg=Color.Lerp(bg,grid,.066f);
   px[y*W+x]=bg;
  }
  if(wide){
   relief=new Texture2D(W,H,TextureFormat.RGBA32,false);relief.wrapMode=TextureWrapMode.Clamp;
   relief.SetPixels32(px);relief.Apply(false,true);
  }
  for(int pass=0;pass<3;pass++)foreach(var e in edges){
   if(pass==2&&e.id!=0)continue;
   U a=Map(e.a)*5,b=Map(e.b)*5;
   int n=Max(1,CeilToInt((b-a).magnitude*1.4f));
   int radius=wide?(pass==0?2:1):pass==0?(e.id==0?7:4):e.id==0?4:2;
   Color32 color=pass==0?Deep:e.id==0?C(0xE0EDF4):C(0x7996A9);
   for(int i=0;i<=n;i++){
    U q=U.Lerp(a,b,i/(float)n);
    if(q.x<radius+1||q.y<radius+1||q.x>=W-radius-1||q.y>=H-radius-1)continue;
    for(int u=-radius;u<=radius;u++)for(int v=-radius;v<=radius;v++)
     if(u*u+v*v<=radius*radius)px[W*(RoundToInt(q.y)+v)+RoundToInt(q.x)+u]=color;
   }
  }
  chart.SetPixels32(px);chart.Apply(true,true);
 }
 void PlayerMark(U p,float size,bool fixedHeading=false){
  Icon(Ball,p.x,p.y,size*1.52f,Alpha(Ice,.18f));Icon(Hoop,p.x,p.y,size*1.5f,Alpha(Ice,.65f));
  Icon(Heading,p.x,p.y,size*1.2f,Deep,fixedHeading?0:angle);Icon(Heading,p.x,p.y,size,White,fixedHeading?0:angle);
 }
 void SiteIcon(int i,U p,float d,bool selectedSite=false,bool small=false){
  Color c=Status(i);
  if(selectedSite)Icon(Hoop,p.x,p.y,d*1.38f,White);
  Icon(Ball,p.x,p.y+1,d+5,Deep);
  Icon(Ball,p.x,p.y,d,c);
  Icon(Glyph(i),p.x,p.y,d*.68f,Deep);
  if(Locked(i)||i<meets.Length&&Has(i)){
   bool locked=Locked(i);float x=p.x+d*.37f,y=p.y-d*.36f;
   float badge=d*(small?.60f:.53f);
   Icon(Ball,x,y,badge+2,Deep);Icon(Ball,x,y,badge,locked?C(0x324155):Mint);
   Icon(locked?LockIcon:Tick,x,y,badge*.76f,locked?White:Deep);
  }
 }
 readonly U[] pinOffset={new U(33,-30),new U(-24,-18),new U(37,-25),new U(0,0),new U(0,0),new U(0,0),new U(62,29),new U(0,0),new U(0,0),new U(0,0)};
 // Keep the 10 site symbols separated even when the city spans only ~100px.
 readonly U[] regionOffset={new U(-104,-5),new U(-88,-54),new U(-47,-88),new U(91,66),new U(67,-72),new U(-87,49),new U(-44,87),new U(66,19),new U(9,-94),new U(15,104)};
 U BadgeAt(int i){
  if(wide){
   U origin=WorldMap(V.zero);
   U point=origin+regionOffset[i];
   if((point-WorldMap(loc)).sqrMagnitude<34*34)point-=regionOffset[i].normalized*39;
   return point;
  }
  U p=WorldMap(Destination(i))+pinOffset[i],carAt=WorldMap(loc);
  if(Abs(carAt.y-p.y)<35&&carAt.x>p.x-40&&carAt.x<p.x+SiteName(i).Length*9+58)
   p.y=carAt.y+(i>=6||i==5?46:-46);
  return p;
 }
 Rect Row(int i)=>new Rect(986,i<6?162+62*i:600+60*(i-6),566,i<6?58:55);
 Rect SiteRect(int i){
  U p=BadgeAt(i);
  if(wide)return new Rect(p.x-20,p.y-20,40,40);
  return PinField(i,p);
 }
 void Preview(int i){
  if(i<0||i>=meets.Length||!draw)return;
  var pts=meets[i].path;Use(null);GL.Begin(GL.QUADS);
  for(int k=1;k<pts.Length;k++)ChartLine(WorldMap(pts[k-1]),WorldMap(pts[k]),5.5f,Status(i));
  GL.End();
 }
 void ChartLine(U a,U b,float width,Color c){
  U d=b-a;float u=0,v=1;
  if(ClipGuideAxis(a.x,d.x,49,957,ref u,ref v)&&ClipGuideAxis(a.y,d.y,114,840,ref u,ref v)&&v>u&&d.sqrMagnitude>.00001f)
   Segment(a+d*u,a+d*v,width,c);
 }
 void LocalMap(){
  if(!draw)return;
  // Project both the relief and the vector roads with the player as origin.
  void Corner(float x,float y){
   float east=loc.x+(x-503)/.195f,north=loc.z+(477-y)/.195f;
   Vertex(new U(.5f+(east-5000)*.011f/300,.5f+north*.011f/240),x,y);
  }
  Use(relief);GL.Begin(GL.QUADS);GL.Color(White);
  Corner(47,112);Corner(959,112);Corner(959,842);Corner(47,842);GL.End();
  Use(null);GL.Begin(GL.QUADS);
  for(int j=0;j<2;j++)foreach(var e in edges){
   if(Abs(e.a.x-loc.x)>2360+e.len||Abs(e.a.z-loc.z)>1890+e.len)continue;
   U a=WorldMap(e.a),b=WorldMap(e.b),dx=(b-a).normalized*.6f;
   ChartLine(a-dx,b+dx,(j==0?4.4f:2.2f)+(e.id==0?2:0),j==0?Deep:e.id==0?White:C(0x91ABBC));
  }
  GL.End();
 }
 bool OnChart(U p)=>p.x>66&&p.x<940&&p.y>132&&p.y<820;
 Rect PinField(int i,U p){
  float w=SiteName(i).Length*9+60;
  return new Rect(p.x+w-18>956?p.x-w+18:p.x-18,p.y-14,w,29);
 }
 int mapFocus=-1;
 void Atlas(){
  Fill(-2000,-2000,6000,6000,Deep);
  Logo(48,49);RaceText(126,22,331,71,"VALDORIA",45,White);
  if(ActionButton(487,29,229,54,Target,T("Біля мене","Near me"),!wide)){wide=mapAll=false;Save();}
  if(ActionButton(735,29,238,54,Peak,T("Уся карта","Full map"),wide)){wide=mapAll=true;Save();}
  int done=0;for(int i=0;i<6;i++)if(Has(i))done++;
  if(!racing&&marked>=0&&ActionButton(1025,29,298,54,Cross,T("Зняти мітку","Clear marker")))marked=-1;
  if(ActionButton(1348,29,204,54,Back,T("Закрити","Close"))){mapFocus=-1;mapOpen=false;return;}
  Fill(45,110,916,734,Line);if(wide)Fill(47,112,912,730,White,region);else LocalMap();
  RefreshGuide();
  int hot=-1;
  for(int i=0;i<10;i++){
   U p=BadgeAt(i);
   if(Row(i).Contains(pointer)||OnChart(p)&&((pointer-p).sqrMagnitude<(wide?400:570)||SiteRect(i).Contains(pointer)))hot=i;
  }
  if(hot>=0){
   mapFocus=-1;
   if(draw){
    Rect area=Row(hot).Contains(pointer)?Row(hot):SiteRect(hot);
    if(area.Contains(pointer))Hover(area);
   }
  }
  int preview=hot>=0?hot:mapFocus>=0?mapFocus:marked;
  if(preview!=marked)Preview(preview);
  DrawGuide(new Rect(47,112,912,730),false);
  Fill(66,131,193,37,Ink);Icon(Heading,87,148,20,White);Label(110,130,136,37,T("ВАШЕ АВТО","YOUR CAR"),15,White,true);
  if(wide){
   TownLabels();
   for(int k=0;k<10;k++)Stroke(WorldMap(Destination(k)),BadgeAt(k),k==marked?2.2f:1.35f,k==marked?RouteTint:Alpha(Status(k),.6f));
  }
  if(HasGuide){
   Slab(266,131,225,37,Ink,6);Icon(Pin,288,149,20,RouteTint);
   Label(309,130,169,38,"GPS   "+Distance(gps.length),18,RouteTint,true);
  }
  if(StationPins(hot))return;
  Compass(new U(889,177),53,53,0);
  float legendX=wide?764:63;
  Slab(legendX,771,167,51,Ink,6);Icon(Plus,legendX+25,796,24,Ice);
  Label(legendX+42,774,122,44,T("АЗС · Ремонт","Fuel · Repair"),16,White,true);
  if(!wide){Fill(244,771,695,51,Ink);
  int[] legend={0,1,2,6};
  string[] labels={T("Кільце","Circuit"),T("Спринт","Sprint"),T("На час","Time trial"),T("Гараж","Garage")};
  for(int j=0;j<4;j++){
   float x=272+j*122;Icon(Glyph(legend[j]),x,796,25,Status(legend[j]));
   Label(x+19,775,91,42,labels[j],17,White,true);
  }
  Icon(LockIcon,767,796,21,Muted);Label(788,774,145,44,T("Заблоковано","Locked"),17,Muted);}
  Label(988,107,348,50,T("ПОДІЇ","EVENTS"),19,White,true);
  Label(1336,107,207,50,T("Пройдено  ","Completed  ")+done+" / 6",18,Ice,true,Rt);
  Label(988,544,300,52,T("ГАРАЖІ","GARAGES"),19,White,true);
  Label(1240,544,303,52,T("Ремонт і збереження","Repair and bank"),17,Mint,false,Rt);
  for(int i=0;i<10;i++){
   bool focus=i==preview;bool locked=Locked(i);bool garage=i>=6;bool finishedEvent=!garage&&Has(i);
   U pt=BadgeAt(i);Rect field=SiteRect(i);Rect row=Row(i);
   float y=row.y;bool held=hot==i&&down;Color c=Status(i);
   if(!wide&&OnChart(pt)){
   if(pt!=WorldMap(Destination(i))&&OnChart(WorldMap(Destination(i))))Stroke(WorldMap(Destination(i)),pt,2.6f,c);
   Fill(field.x,field.y,field.width,field.height,focus?c:Ink);
   Label(field.x+(field.x<pt.x-20?5:34),field.y,field.width-39,field.height,SiteName(i),16,focus?Deep:White,true,M);
   SiteIcon(i,pt,40,focus||marked==i);
   }else if(wide)SiteIcon(i,pt,31,focus||marked==i,true);
   if(held)y+=2;
   Fill(986,y,566,row.height,held?C(0x42546C):focus?C(0x253B50):C(0x122031));
   if(focus||marked==i)Slab(986,y,9,row.height,c,3);
   Icon(Glyph(i),1019,y+28,28,c);
   Label(1047,y,166,55,SiteName(i),21,White,true);
   string desc=garage?T("Гараж ","Garage ")+(i-5):locked?Need(i):finishedEvent?T("Пройдено","Complete"):FormatMeet(i);
   Icon(locked?LockIcon:finishedEvent?Tick:-1,1213,y+28,18,locked?Muted:Mint);
   Label(locked||finishedEvent?1230:1205,y,locked||finishedEvent?177:202,55,desc,16,locked?Muted:finishedEvent?Mint:c,true);
   Label(1415,y,91,55,Distance(marked==i&&HasGuide?gps.length:Flat(loc-Destination(i)).magnitude),17,marked==i?RouteTint:White,true,Rt);
   Icon(marked==i?Pin:Next,1528,y+28,19,focus?White:marked==i?Fire:Muted);
   if(hot==i&&clicking&&(row.Contains(pressStart)||OnChart(pt)&&(field.Contains(pressStart)||(pressStart-pt).sqrMagnitude<570))){
    clicking=false;ChooseSite(i);return;
   }
  }
  if(racing)for(int i=1;i<Current.path.Length;i++){
   var a=WorldMap(Current.path[i-1]);var b=WorldMap(Current.path[i]);
   if(OnChart(a)&&OnChart(b))Stroke(a,b,4,Ice);
  }
  if(online&&netMap)foreach(var c in netCars){
   if(c.kind!=0||c.id==userId||c.parked)continue;
   var pt=WorldMap(MapPosition(c));if(!OnChart(pt))continue;
   Icon(Ball,pt.x,pt.y,20,Deep);Icon(Ball,pt.x,pt.y,14,NetTint(c));
   if((pt-pointer).sqrMagnitude<330)Label(pt.x+12,pt.y-17,172,36,c.name,16,White,true);
  }
  PlayerMark(WorldMap(loc),26);
  if(hints)Label(49,849,999,43,T("Вибери позначку або рядок, щоб прокласти маршрут.","Choose a marker or a row to plot a route."),17,Muted);
  if(hints)Label(1097,849,447,43,BindName(KeyCode.Tab)+T("    Закрити карту","    Close map"),16,Muted,true,Rt);
 }
 // Keep an exact leader line when a repair pin would cover a label,
 // player, or another hit area. The click pass uses the same placement.
 U[] stationDots;
 bool StationRoom(U p,int placed){
  if(!OnChart(p)||p.y>748||p.x>800&&p.y<251||p.y<190&&p.x<505||
     (p-WorldMap(loc)).sqrMagnitude<39*39)return false;
  for(int i=0;i<placed;i++)if((p-stationDots[i]).sqrMagnitude<32*32)return false;
  int pad=wide?13:19;
  Rect area=new Rect(p.x-pad,p.y-pad,2*pad,2*pad);
  for(int i=0;i<FuelStart;i++)if(OnChart(BadgeAt(i))&&area.Overlaps(SiteRect(i)))return false;
  if(wide)for(int i=0;i<suburbs.Length;i++){
   U at=WorldMap(suburbs[i]);
   if(area.Overlaps(new Rect(at.x-53+(i==0?12:0),at.y-13,106,26)))return false;
  }
  return true;
 }
 bool StationPins(int hot){
  int hover=-1,placed=0;
  for(int i=FuelStart;i<Sites;i++){
   U origin=WorldMap(Destination(i)),p=origin;
   if(!OnChart(p))continue;
   float d=wide?20:28;
   if(!StationRoom(p,placed)){
    for(int j=0;j<48;j++){
     float angle=(j%8)*45*Deg2Rad;
     U next=origin+new U(Sin(angle),Cos(angle))*(24+j/8*14);
     if(!StationRoom(next,placed))continue;
     p=next;break;
    }
    Stroke(origin,p,1.65f,Ice);Icon(Ball,origin.x,origin.y,4,Ice);
   }
   stationDots[placed++]=p;
   bool over=hot<0&&(pointer-p).sqrMagnitude<(d*.5f+4)*(d*.5f+4);
   SiteIcon(i,p,d,i==marked||over,true);
   if(!over)continue;
   hover=i;
   if(clicking&&(pressStart-p).sqrMagnitude<360&&!Locked(i)){clicking=false;ChooseSite(i);return true;}
  }
  if(hover>=0){
   Slab(66,178,232,38,Ink,5);
   Label(80,178,207,38,SiteName(hover)+"   "+(Locked(hover)?T("Закрито","Locked"):Distance(Flat(loc-Destination(hover)).magnitude)),17,Ice,true);
  }
  return false;
 }
 void ChooseSite(int i){
  if(racing)return;
  if(i<0||i>=Sites||i>=FuelStart&&Locked(i))return;
  marked=i;mapOpen=false;mapFocus=-1;ClickSound();RefreshGuide(true);
 }
 U[] radarPoints;
 void Compass(U c,float a,float b,float yaw){
  for(int k=0;k<4;k++){
   float t=(k*90-yaw)*Deg2Rad;
   U axis=new U(Sin(t),-Cos(t));
   U pt=c+axis/Max(Abs(axis.x)/a,Abs(axis.y)/b);
   Icon(Ball,pt.x,pt.y,25,Ink);
   Label(pt.x-12,pt.y-12,24,23,k==0?"N":k==1?"E":k==2?"S":"W",15,White,true,M);
   if(k%2==0){U arrow=pt-axis*19;Icon(Arrow,arrow.x,arrow.y,15,C(0x2AB9FF),90*k-yaw);}
  }
 }
 void Radar(){
  float x=42,y=609,w=309,h=229;
  Fill(x-2,y-2,w+4,h+4,Line);Fill(x,y,w,h,Deep);
  wide=OutsideCity;U p=Map(loc);
  float ww=wide?19:74,hh=ww*h/w;
  U center=new U(x+w*.5f,y+h*.5f);
  float co=Cos(angle*Deg2Rad),si=Sin(angle*Deg2Rad),scale=ww/w;
  U At(V t){U d=(Map(t)-p)/scale;return center+new U(co*d.x-si*d.y,-si*d.x-co*d.y);}
  void Corner(float X,float Y){
   float a=X-center.x,b=Y-center.y;
   U uv=p+new U(co*a-si*b,-si*a-co*b)*scale;
   Vertex(new U(uv.x/300,uv.y/240),X,Y);
  }
  if(draw){
   Use(wide?region:chart);GL.Begin(GL.QUADS);GL.Color(White);
   Corner(x,y);Corner(x+w,y);Corner(x+w,y+h);Corner(x,y+h);GL.End();
  }
  DrawGuide(new Rect(x,y,w,h),true);
  U ClampAt(U q)=>new U(Clamp(q.x,x+33,x+w-33),Clamp(q.y,y+33,y+h-33));
  U player=ClampAt(At(loc));
  foreach(var bot in rivals){
   if(!bot.body.gameObject.activeSelf)continue;
   U q=At(bot.body.position);if(q!=ClampAt(q))continue;
   Icon(Ball,q.x,q.y,10,Deep);Icon(Ball,q.x,q.y,7,bot.hp>0?Fire:Muted);
  }
  foreach(var bot in commuters){
   U q=At(bot.body.position);if(q==ClampAt(q))Icon(Ball,q.x,q.y,5,bot.hp>0?White:Muted);
  }
  int count=0;
  bool Clear(U q){
   if((player-q).sqrMagnitude<38*38||q.x>x+w-50&&q.y<y+48)return false;
   for(int j=0;j<count;j++)if((radarPoints[j]-q).sqrMagnitude<40*40)return false;
   return true;
  }
  U Place(U q,bool below,Color color){
   if(!Clear(q)){
    for(int j=0;j<24;j++){
     float theta=(j%8*45+45)*Deg2Rad;
     U candidate=ClampAt(q+new U(Cos(theta),Sin(theta)*(below?1:-1))*(42+26*(j/8)));
     if(!Clear(candidate))continue;
     Stroke(q,candidate,2,color);q=candidate;break;
    }
   }
   radarPoints[count++]=q;return q;
  }
  if(racing){
   for(int i=FuelStart;i<Sites;i++){
    U raw=At(Destination(i));
    if(raw==ClampAt(raw)&&Clear(raw))SiteIcon(i,raw,22,false,true);
   }
   U q=Place(ClampAt(At(Goal)),false,Ice);Icon(Ball,q.x,q.y,34,Deep);Icon(Ball,q.x,q.y,30,Ice);Icon(Gate,q.x,q.y,21,Deep);
  }else{
   for(int i=0;i<Sites;i++){
    U raw=At(Destination(i));
    if((raw.x<x||raw.y<y||raw.x>x+w||raw.y>y+h)&&marked!=i)continue;
    if(i==marked){
     U dir=raw-center;
     float edge=Max(Abs(dir.x)/(w*.5f-33),Abs(dir.y)/(h*.5f-33));
     if(edge>1)raw=center+dir/edge;
    }
    U q=Place(ClampAt(raw),i>=6,Status(i));
    SiteIcon(i,q,30,i==marked,true);
   }
  }
  PlayerMark(player,23,true);Compass(center,w/2-13,h/2-13,angle);
  if(!hints&&!racing)return;
  Fill(x-2,y+h+2,w+4,37,Ink);
  if(!racing){Pill(x+7,y+h+7,65,25,BindName(KeyCode.Tab),Slate,White);Label(x+83,y+h+1,193,36,T("Карта","Map"),17,White,true);}
  else Label(x+12,y+h+1,217,36,Current.name,17,Ice,true);
  Icon(Fold,x+w-21,y+h+20,22,Muted);
 }
 void Guide(){
  if(racing){
   V delta=Goal-loc;
   float a=V.SignedAngle(Q.Euler(0,angle,0)*V.forward,Flat(delta),V.up);
   Slab(678,38,244,64,Ink);Icon(Arrow,722,70,34,Ice,a);
   RaceText(744,38,145,63,Distance(delta.magnitude),30,White,M);
   return;
  }
  if(marked>=meets.Length&&nearGarage==marked-meets.Length&&Flat(loc-Destination(marked)).sqrMagnitude<12*12)marked=-1;
  RefreshGuide();
  int i=nearGarage>=0?nearGarage+6:nearMeet;
  if(i>=0){
   Slab(566,37,468,78,Ink);Icon(Glyph(i),611,76,35,Status(i));
   Label(650,43,264,34,SiteName(i),23,White,true);
   Label(650,75,271,29,i>=6?(RoadOnly?T("Зберегти й вийти до 15 км/год","Bank & exit below 15 km/h"):T("В’їзд до 15 км/год","Enter below 15 km/h")):Locked(i)?Need(i):hints?T("Зупинись і затисни","Stop and hold"):FormatMeet(i),17,Status(i),true);
   if(Locked(i))Icon(LockIcon,976,76,25,Muted);
   else if(hints)Pill(929,54,79,43,i>=6?BindName(KeyCode.G):BindName(KeyCode.W)+" + "+BindName(KeyCode.S),Status(i),Deep);
   if(siteHold>0)Fill(580,110,432*siteHold/.85f,5,Mint);
  }
  if(marked>=0&&i!=marked){
   V d=Flat((HasGuide?gps.Aim(loc,actual):Destination(marked))-loc);float a=V.SignedAngle(Q.Euler(0,angle,0)*V.forward,d,V.up);
   float top=i>=0?126:37;
   Slab(589,top,422,56,Ink);
   Icon(Arrow,625,top+28,28,HasGuide?RouteTint:Status(marked),a);
   Label(661,top,186,55,SiteName(marked),22,White,true);
   Label(850,top,123,55,Distance(HasGuide?gps.length:d.magnitude),21,HasGuide?RouteTint:Status(marked),true,Rt);
  }
 }
}
