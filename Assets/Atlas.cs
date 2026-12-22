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
 bool Locked(int i)=>i<meets.Length?!Open(i):!Reachable(i);
 static readonly Color Itinerary=C(0xFF83BC);
 Color Status(int i)=>i>=FuelStart?Ice:i>=meets.Length?Mint:meets[i].type==Discipline.Lap?Gold:
  meets[i].type==Discipline.Trial?Lilac:meets[i].type==Discipline.Tour?Itinerary:Fire;
 int Glyph(int i)=>i>=FuelStart?Plus:i>=meets.Length?Depot:meets[i].type==Discipline.Lap?Flag:
  meets[i].type==Discipline.Trial?Watch:meets[i].type==Discipline.Tour?RoadIcon:Sprint;
 string Distance(float d)=>d<1000?RoundToInt(d)+T(" м"," m"):(d/1000).ToString("0.0")+T(" км"," km");
 bool wide;Texture2D region,relief;
 bool OutsideCity=>loc.x>3210||loc.z>1520||loc.z< -1950;
 U Map(V p)=>wide?new U(150+(p.x-5000)*.011f,120+p.z*.011f):new U(150+(p.x-1040)*.064f,120+(p.z+210)*.064f);
 U WorldMap(V p)=>Reader(atlasFrame,false).Project(p);
 void MakeChart(){
  radarPoints=new U[Sites+1];TraceLanes();wide=true;PlotChart();region=chart;wide=false;PlotChart();
  if(gps==null)gps=new RoadGuide(this);
 }
 void PlotChart(){
  const int W=1500,H=1200;chart=new Texture2D(W,H,TextureFormat.RGBA32,true);chart.wrapMode=TextureWrapMode.Clamp;
  var px=new Color32[W*H];
  Color low=C(0x152D3B),high=C(0x364456),sea=C(0x07374F),grid=C(0x92CAD8);
  var ridge=new float[W];
  float stride=.2f/(wide?.011f:.064f),left=0;
  for(int y=0;y<H;y++)for(int x=0;x<W;x++){
   float east=(x-W/2)*stride+(wide?5000:1040),north=(y-H/2)*stride-(wide?0:210);
   float elevation=Height(east,north);
   float dx=x==0?0:elevation-left,dz=y==0?0:elevation-ridge[x];
   float shade=Clamp((dx-dz)*1.19f/stride,-.53f,.48f);
   ridge[x]=left=elevation;
   float shore=east-Shore(north);
   Color bg=Color.Lerp(low,high,Clamp01(elevation/244f));
   if(east>6100&&north< -1100)bg=Color.Lerp(bg,C(0x644B40),.35f*Clamp01((east-6100)/1200)*Clamp01((-north-1100)/1300));
   if(elevation>194)bg=Color.Lerp(bg,C(0x9CAEB6),.30f*Clamp01((elevation-194)/92));
   bg=Color.Lerp(bg,shade<0?C(0x040C17):C(0xBBC5CB),Abs(shade)*(shade<0?1:.55f));
   float contour=Repeat(elevation,20);
   if(Min(contour,20-contour)<Min(4,Abs(dx)+Abs(dz))*.57f)bg=Color.Lerp(bg,grid,.095f);
   float waterline=landform.Level(east,north);
   if(shore<0){
    bg=Color.Lerp(sea,C(0x031D36),SmoothStep(0,1,-shore/6200));
    bg=Color.Lerp(bg,C(0x007C97),.62f*Clamp01(1+shore/460));
    if(Repeat(-shore,stride*15)<stride&&-shore<stride*80)bg=Color.Lerp(bg,grid,.069f);
   }else if(waterline> -32&&waterline>=elevation-.48f)bg=Color.Lerp(C(0x075377),C(0x3AA7BD),Clamp01(1-(waterline-elevation)*.33f));
   if(OnApron(XZ(east,north))||Jetty(XZ(east,north),out _)||PortAccess(XZ(east,north)))bg=C(0x58768A);
   if(east>7170&&north< -2700&&east<7890&&north> -3410&&HaulGap(XZ(east,north))<8)bg=C(0x8F826C);
   if(Abs(shore)<stride*1.3f)bg=Color.Lerp(grid,sea,.32f);
   float outside=Max(Abs(north)-9800,east-11200);
   if(outside>=0){
    float mix=SmoothStep(0,1,outside/210);
    Color fringe=Color.Lerp(C(0x112235),Deep,Clamp01(outside/2600));
    if((x+y)%14<2)fringe=Color.Lerp(fringe,grid,.041f);
    bg=Color.Lerp(bg,fringe,mix);
   }
   if(outside> -stride&&outside<stride&&shore>0)bg=Color.Lerp(bg,grid,.34f);
   if(y%100==0||x%100==0)bg=Color.Lerp(bg,grid,.066f);
   px[y*W+x]=bg;
  }
  if(wide){
   relief=new Texture2D(W,H,TextureFormat.RGBA32,false);relief.wrapMode=TextureWrapMode.Clamp;
   relief.SetPixels32(px);relief.Apply(false,true);
  }
  for(int pass=0;pass<3;pass++)foreach(var e in edges){
   bool trunk=Trunk(routes[e.id]);
   if(pass==2&&!trunk)continue;
   U a=Map(e.a)*5,b=Map(e.b)*5;
   int n=Max(1,CeilToInt((b-a).magnitude*1.4f));
   int radius=wide?(pass==0?trunk?3:2:trunk?2:1):pass==0?(trunk?7:4):trunk?4:2;
   Color32 color=pass==0?Deep:trunk?C(0xE0EDF4):routes[e.id].gravel?C(0xBE9974):C(0xA0B9C4);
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
 bool OnChart(U p)=>p.x>66&&p.x<940&&p.y>132&&p.y<820;
 void ChooseSite(int i){
  if(racing)return;
  if(i<0||i>=Sites)return;
  if(!Reachable(i)){mapFocus=i;ClickSound();return;}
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
  var panel=new Rect(x,y,w,h);
  var view=Reader(panel,true);U center=panel.center;
  U At(V p)=>view.Project(p);
  RoadLayer(view,true);
  if(racing)Preview(active,view,true);else DrawGuide(panel,true);
  U ClampAt(U q)=>new U(Clamp(q.x,x+33,x+w-33),Clamp(q.y,y+33,y+h-33));
  U player=ClampAt(At(loc));
  foreach(var bot in rivals){
   if(!bot.body.gameObject.activeSelf||online&&bot.netRole==0&&netMap)continue;
   U q=At(bot.body.position);if(q!=ClampAt(q))continue;
   Icon(Ball,q.x,q.y,10,Deep);Icon(Ball,q.x,q.y,7,bot.hp>0?Fire:Muted);
  }
  foreach(var bot in commuters){
   U q=At(bot.body.position);if(q==ClampAt(q))Icon(Ball,q.x,q.y,5,bot.hp>0?White:Muted);
  }
  if(online&&netMap)foreach(var c in netCars){
   if(c.kind!=0||c.id==userId||c.parked)continue;
   U pt=At(MapPosition(c));if(pt!=ClampAt(pt))continue;
   Icon(Ball,pt.x,pt.y,14,Deep);Icon(Ball,pt.x,pt.y,10,NetTint(c));
  }
  int count=0;
  bool Clear(U q){
   if((player-q).sqrMagnitude<38*38)return false;
   for(int j=0;j<4;j++){
    float t=(j*90-angle)*Deg2Rad;
    U a=new U(Sin(t),-Cos(t));
    U marker=center+a/Max(Abs(a.x)/(w/2-13),Abs(a.y)/(h/2-13));
    if((q-marker).sqrMagnitude<29*29)return false;
   }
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
    if(raw==ClampAt(raw)&&Clear(raw)){radarPoints[count++]=raw;SiteIcon(i,raw,22,false,true);}
   }
   U q=Place(ClampAt(At(Goal)),false,Ice);Icon(Ball,q.x,q.y,34,Deep);Icon(Ball,q.x,q.y,30,Ice);Icon(Gate,q.x,q.y,21,Deep);
  }else{
   for(int site=-1;site<Sites;site++){
    if(site==marked||site<0&&marked<0)continue;
    int i=site<0?marked:site;
    U raw=At(Destination(i));
    if((raw.x<x||raw.y<y||raw.x>x+w||raw.y>y+h)&&marked!=i)continue;
    if(i==marked){
     U dir=raw-center;
     float edge=Max(Abs(dir.x)/(w*.5f-33),Abs(dir.y)/(h*.5f-33));
     if(edge>1)raw=center+dir/edge;
    }
    if(i!=marked&&count>=7)continue;
    U q=Place(ClampAt(raw),i>=meets.Length,Status(i));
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
 int shownSite=-1;float siteSince;
 void Guide(){
  if(racing){if(draw)StageCompass();return;}
  if(marked>=meets.Length&&nearGarage==marked-meets.Length&&Flat(loc-Destination(marked)).sqrMagnitude<12*12)marked=-1;
  RefreshGuide();
  int i=nearGarage>=0?nearGarage+meets.Length:nearMeet;
  if(finished&&i==active&&siteHold<=0)i=-1;
  if(i>=0){
   if(shownSite!=i){shownSite=i;siteSince=Time.unscaledTime;}
   float appear=PanelEase(Time.unscaledTime-siteSince);
   RailFrame(562,33-11*(1-appear),476,86+11*(1-appear),Status(i),.52f+.48f*appear,13);
   Icon(Glyph(i),611,76,26+9*appear,Status(i));
   Label(650,43,264,34,SiteName(i),23,White,true);
   Label(650,75,271,29,i>=meets.Length?(RoadOnly?T("Зберегти й вийти до 15 км/год","Bank & exit below 15 km/h"):T("В’їзд до 15 км/год","Enter below 15 km/h")):Locked(i)?Need(i):hints?T("Зупинись і затисни","Stop and hold"):FormatMeet(i),17,Status(i),true);
   if(Locked(i))Icon(LockIcon,976,76,25,Muted);
   else if(hints)Pill(929,54,79,43,i>=meets.Length?BindName(KeyCode.G):BindName(KeyCode.W)+" + "+BindName(KeyCode.S),Status(i),Deep);
   if(siteHold>0)Fill(580,110,432*siteHold/.85f,5,Mint);
  }
  else shownSite=-1;
  if(marked>=0&&i!=marked){
   V d=Flat((HasGuide?gps.Aim(loc,actual):Destination(marked))-loc);float a=V.SignedAngle(Q.Euler(0,angle,0)*V.forward,d,V.up);
   float top=i>=0?126:37;
   RailFrame(589,top,422,56,HasGuide?RouteTint:Status(marked));
   Icon(Arrow,625,top+28,28,HasGuide?RouteTint:Status(marked),a);
   Label(661,top,186,55,SiteName(marked),22,White,true);
   Label(850,top,123,55,Distance(HasGuide?gps.length:d.magnitude),21,HasGuide?RouteTint:Status(marked),true,Rt);
  }
 }
}
