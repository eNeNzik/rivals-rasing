using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using U=UnityEngine.Vector2;
public partial class Rivals {
 void InitUI(){
  face=Font.CreateDynamicFontFromOSFont(new[]{"Bahnschrift","Segoe UI","Arial","DejaVu Sans","Liberation Sans","Ubuntu","Noto Sans"},32);
  heavy=Font.CreateDynamicFontFromOSFont(new[]{"Arial Black","Segoe UI Black","Arial","DejaVu Sans","Liberation Sans","Ubuntu","Noto Sans"},64);
  dials=new Material(Resources.Load<Shader>("Dials"));symbols=Resources.Load<Texture2D>("Symbols");
  fade=new Texture2D(256,1);fade.wrapMode=TextureWrapMode.Clamp;
  for(int j=0;j<256;j++)fade.SetPixel(j,0,new Color(1,1,1,1-SmoothStep(0,1,(j-117)/138f)));
  fade.Apply();MakeChart();
 }
 float ExitHudAlpha=>SmoothStep(0,1,1-exitTimer/.5f);
 void DrawUI(){
  if(exitTimer>0){
   float alpha=ExitHudAlpha;
   if(!draw||alpha<=0)return;
   // FromHome may have sampled the race start before the car left the garage.
   FindSites();
   dials.SetFloat("_HudAlpha",alpha);
   dials.EnableKeyword("RR_EXIT_HUD");
   try{Hud();Indicators();}
   finally{dials.DisableKeyword("RR_EXIT_HUD");}
   return;
  }
  if(naming){ProfilePanel();return;}
  if(netPage>0){OnlinePanel();return;}
  Panels();
  if(online)NetOverlay();
  if(returnFade>0||garageReveal>0){Fill(-2000,-1800,6000,5000,new Color(0,0,0,returnFade>0?1-returnFade*2:garageReveal/.23f));return;}
  Indicators();
 }
 void Indicators(){
  if(showFps){
   Slab(1451,4,112,29,Ink);
   Label(1451,3,109,29,fps+" FPS",17,fps<30?Gold:Mint,true,M);
  }
  if(markerUntil>Time.unscaledTime){
   Slab(552,150,496,45,Ink);
   Label(552,150,496,45,journal!=null?T("Момент позначено в журналі","Moment saved in log"):T("Помилка запису журналу","Log write failed"),19,journal!=null?Mint:Fire,true,M);
  }
 }
 void Panels(){
  if(workshop){Workshop();return;}
  if(wrecked){WreckScreen();return;}
  if(pickingGarage){Departure();return;}
  if(mapOpen){Atlas();return;}
  if(settings){Options();return;}
  if(paused){Overlay();return;}
  if(!driving){Menu();return;}
  if(arrivalTime>0){RaceSignals();return;}
  Hud();RaceSignals();
 }
 void Menu(){
  Fill(-1600,-1200,1600,3400,Deep);
  Fill(0,-1200,956,3400,Alpha(Deep,.966f),fade);
  Logo(66,51);
  Label(135,39,390,46,"VALDORIA",19,Muted,true);
  Slab(1277,41,260,53,Ink);Icon(Cash,1314,68,28,Gold);
  Label(1349,40,145,54,bank.ToString("N0")+"  CR",22,White,true,Rt);
  RaceText(68,93,509,122,"RIVALS",105,White);
  RaceText(66,184,501,101,"RACING",82,Fire);
  for(int k=0;k<3;k++)Slab(70+k*19,299,21,6,k==0?Fire:k==1?White:Muted,5);
  Label(143,284,349,34,T("ВИБІР АВТО","CHOOSE CAR"),17,Muted,true);
  Showroom();
  if(Owned(selected)&&ActionButton(564,764,317,63,Wheel,T("Майстерня","Workshop"))){
   workshop=true;for(int k=0;k<5;k++)options[k]=Variant(selected,k);
  }
  if(hints){
   Slab(903,41,359,53,Alpha(Ink,.9f));
   Label(912,41,338,53,T("ЛКМ   /   Огляд      Колесо   /   Зум","Drag to rotate    /    Scroll to zoom"),17,White,true,M);
  }
  if(ActionButton(66,768,292,59,Gear,T("Налаштування","Settings"))){confirm=-1;settings=true;}
  if(ActionButton(368,768,164,59,Power,T("Вихід","Quit")))Application.Quit();
 }
 int Choice(float y,string[] text,int value){
  float step=439f/text.Length;
  for(int j=0;j<text.Length;j++){
   float x=758+step*j;var r=new Rect(x,y,step-6,52);
   bool hot=r.Contains(pointer),chosen=j==value;
   var c=chosen?White:Muted;
   float fadeIn=Hover(r);
   Slab(x,y+(hot&&down?2:0),step-6,52,chosen?C(0x254454):hot?Line:Slate,8);
   if(chosen||hot)Slab(x,y+48,(step-12)*(chosen?1:fadeIn),4,chosen?Ice:White,3);
   Label(x+8,y,step-17,52,text[j],text.Length>=6?15:18,hot?White:c,chosen,M);
   if(Hit(r))return j;
  }
  return value;
 }
 void Options(){
  Window(354,51,892,797);Logo(408,99);
  RaceText(478,70,578,75,T("НАЛАШТУВАННЯ","SETTINGS"),38,White);
  if(ActionButton(1134,82,59,51,Cross,"")){settings=video=bindings=audioPanel=population=false;ApplyDensity();Save();return;}
  Rule(409,158,782);
  if(population){PopulationPanel();return;}
  if(video){VideoPanel();if(video)CameraSlider();else Save();return;}
  if(audioPanel){MixerPanel();return;}
  if(bindings){BindingPanel();return;}
  string[] captions={T("Мова","Language"),T("Звук і кнопки","Audio and input"),T("Умови поїздки","Driving conditions"),T("Авто на карті","Road traffic"),T("Профіль","Profile")};
  int[] icons={Globe,AudioIcon,Peak,Person,Tiles};
  for(int i=0;i<5;i++){
   float y=185+i*88;Icon(icons[i],430,y+26,28,Ice);Label(466,y,272,54,captions[i],23,White,true);
   if(i==0)english=Choice(y,new[]{"Українська","English"},english?1:0)==1;
   if(i==1){
    if(ActionButton(758,y,197,52,AudioIcon,T("Аудіо","Audio")))audioPanel=true;
    if(ActionButton(966,y,222,52,Gear,T("Керування","Controls")))bindings=true;
   }
   if(i==2){
    int[] modes={0,1,NightWeather,CycleWeather,2,3};
    int skyChoice=modes[Choice(y,new[]{T("День","Day"),T("Захід","Dusk"),T("Ніч","Night"),T("Цикл","Cycle"),T("Туман","Fog"),T("Дощ","Rain")},System.Array.IndexOf(modes,weather))];
    if(!online&&skyChoice!=weather){weather=skyChoice;LightSetup();}
   }
   if(i==3){
    if(!online&&ActionButton(757,y,433,52,Auto,T("Трафік","Traffic")+"  "+civilLimit+"    /    "+T("Боти","Bots")+"  "+freeLimit+"    ›"))population=true;
   }
   if(i==4){
    if(ActionButton(758,y,430,52,Person,online?T("На сервері","Connected"):T("Профіль і резервна копія","Profile and backups"),false,null,false,!online&&!driving)){
     netPage=4;netStatus="";netField=1;
    }
   }
   Rule(408,y+70,783);
  }
  Icon(Gauge,430,647,28,Ice);Label(466,620,272,54,T("Складність","Difficulty"),23,White,true);
  int level=Choice(620,new[]{T("Легка","Easy"),T("Середня","Normal"),T("Важка","Hard")},difficulty);
  if(!online&&level!=difficulty){difficulty=level;if(driving&&racing)Race();}
  Label(421,675,313,44,T("Нік водія","Driver tag"),19,Muted,true);
  if(!online&&ActionButton(757,676,433,42,Person,driverName+"    /    "+T("Змінити","Edit"))){typedName=driverName;naming=true;}
  if(ActionButton(407,728,349,69,Back,T("НАЗАД","BACK"),true,"ESC")){settings=video=bindings=audioPanel=false;Save();}
  if(ActionButton(785,728,405,69,Peak,T("Графіка й камера","Graphics and camera")))video=true;
 }
 void Overlay(){
  if(online){OnlinePause();return;}
  Window(490,137,620,626);
  Icon(PauseIcon,565,220,52,Ice);RaceText(621,179,415,74,T("ПАУЗА","PAUSE"),42,White);Rule(540,263,520);
  Label(542,270,390,55,racing?Current.name:T("Незбережено","Unbanked"),23,White,true);
  Label(894,270,165,55,"+"+RoundToInt(unbanked)+" CR",21,Gold,true,Rt);
  if(ActionButton(538,374,524,70,Play,T("ПРОДОВЖИТИ","CONTINUE"),true,"ESC"))paused=false;
  if(ActionButton(538,460,524,62,Gear,T("Налаштування","Settings")))settings=true;
  if(racing){
   if(ActionButton(538,536,524,62,Retry,T("Почати заново","Restart"),false,"F5"))Race();
   if(ActionButton(538,620,524,62,Cross,T("Скасувати заїзд","Cancel race"),false,"F6",true))CancelRace();
  }else{
   if(hints)Label(542,541,520,49,BindName(KeyCode.R)+T("   Утримуй 3 с для повернення на дорогу","   Hold for 3 s while driving to reset"),19,Muted);
   if(ActionButton(538,637,524,62,Depot,AtStart?T("Зберегти в гаражі","Bank at garage"):T("У гараж без заробітку","Leave without earnings"),false,null,!AtStart)){EnterDepot(AtStart);}
  }
 }
 string Clock(float t)=>((int)t/60).ToString("00")+":"+(t%60).ToString("00.00");
 void Speedometer(){
  U center=new U(1412,733);
  Icon(Ball,center.x,center.y,298,C(0x050D18,.92f));
  Icon(Hoop,center.x,center.y,295,C(0x22384B));
  if(draw){
   Use(null);GL.Begin(GL.QUADS);
   float ratio=Clamp01(actual/TopSpeed);
   for(int k=0;k<=56;k++){
    float a=(155+k*4.10f)*Deg2Rad;U axis=new U(Cos(a),Sin(a));
    Segment(center+axis*(k%7==0?106:115),center+axis*127,k%7==0?5:3.5f,k<ratio*56?(k>46?Fire:Ice):C(0x46586B));
   }
   GL.End();
  }
  RaceText(1301,661,212,96,RoundToInt(actual*3.6f).ToString("000"),78,White,M);
  Label(1324,751,176,29,T("КМ/Г","KM/H"),17,Muted,true,M);
  Icon(Bolt,1320,801,23,boost?Fire:Ice);
  for(int i=0;i<12;i++)Slab(1335+i*14,795,12,11,i<nitro*12?(boost?Fire:Ice):Line,3);
  Slab(1307,830,210,39,Ink);Icon(Auto,1334,849,23,damage>.5f?Fire:Mint);
  Label(1356,829,76,40,T("Кузов","Body"),16,Muted,true);
  Label(1433,829,65,40,CeilToInt((1-damage)*100)+"%",18,damage>.5f?Fire:White,true,Rt);
 }
 void Hud(){
  DriverUI();
  Slab(37,36,417,101,Ink);Slab(37,36,24,101,Fire,15);
  if(racing){
   Icon(Glyph(active),91,70,33,Status(active));RaceText(121,44,167,46,Current.name,21,White);
   Label(289,43,136,47,Clock(Current.seconds>0?Max(0,Current.seconds-elapsed):elapsed),22,Current.seconds>0?Gold:Ice,true,Rt);
   Label(77,89,157,31,Current.seconds>0?T("НА ЧАС","TIME TRIAL"):T("МІСЦЕ   ","POS   ")+rank+" / "+(online?onlineCount:rivals.Count+1),17,White,true);
   Label(232,89,180,31,T("ТОЧКА   ","POINT   ")+checkpoint+" / "+Current.gates,17,Muted,true,Rt);
   for(int j=0;j<Current.gates;j++)Fill(68+j*342f/Current.gates,126,342f/Current.gates-2,4,j<checkpoint-1?Ice:j==checkpoint-1?White:Line);
  }else{
   Icon(RoadIcon,94,70,32,Ice);RaceText(126,42,285,51,T("ВІЛЬНА ЇЗДА","FREE DRIVE"),23,White);
   Label(82,90,312,31,T("У гаражі   ","Banked   ")+RoundToInt(bank)+" CR",19,Muted,true);
  }
  Slab(1261,36,300,73,Ink);Pill(1283,55,72,35,"×"+multi.ToString("0.0"),Gold,Deep);
  Label(1365,41,164,62,"+"+RoundToInt(unbanked)+" CR",24,White,true,Rt);
  HealthBars();Guide();if(radarOn)Radar();Speedometer();SkillTag();
  if(tipTime>0||slip>.4f){
   Slab(577,699,446,46,Ink);Label(577,699,446,46,tipTime>0?tip:T("ЗАНОС","SLIDING"),20,Gold,true,M);
  }
  if(hints&&cameraMode!=2&&!racing&&actual<8&&resetHold+resetCool<=0){
   Slab(390,806,827,63,Ink);
   string[] keys={BindName(KeyCode.W)+BindName(KeyCode.A)+BindName(KeyCode.S)+BindName(KeyCode.D),BindName(KeyCode.Space),BindName(KeyCode.C),BindName(KeyCode.R),BindName(KeyCode.Escape)};
   string[] names={T("Рух","Drive"),T("Ручник","Brake"),T("Камера","Camera"),T("На дорогу","Reset"),T("Пауза","Pause")};
   float x=412;
   for(int i=0;i<5;i++){
    float kw=i<2?73:i==4?51:32;
    Pill(x,823,kw,29,keys[i],Slate,Ice);
    Label(x+kw+10,817,98,40,names[i],17,White,true);
    x+=i==0?145:i==1?183:i==2?141:i==3?166:1;
   }
  }
 }
}
