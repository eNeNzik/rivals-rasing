using UnityEngine;
using static UnityEngine.Mathf;
public partial class Rivals {
 int difficulty=1,quality=1,range=1;
 bool workshop,video,appearance;
 readonly int[] sight={1100,1850,2650,3600};
 int[] tuning=new int[Fleet.Length],livery=new int[Fleet.Length],extras=new int[Fleet.Length];
 int Level(int k)=>tuning[selected]>>(3*k)&7;
 float TopSpeed=>CarSpec.speed*(1+.035f*Level(2));
 float Acceleration=>CarSpec.accel*(1+.065f*Level(1));
 static float BaseBrake(int type)=>16.8f+type*.41f+(type==1?1:0);
 float Braking=>BaseBrake(selected)*(1+.075f*Level(0));
 float NitroTime=>(4+selected*.17f)*(1+.115f*Level(3));
 float Handling=>CarSpec.handling*(1+.042f*Level(4));
 int TunePrice(int k)=>350+200*Level(k)+selected*80+k*45;
 bool Tune(int k){
  int cost=TunePrice(k);
  if(!Owned(selected)||Level(k)>=5||bank<cost)return false;
  if(online&&!localGarage){SendShop("tune",k);return true;}
  bank-=cost;tuning[selected]+=1<<(3*k);Save();Record("tune",k+" +"+Level(k));return true;
 }
 readonly string[][] shades={
  new[]{"","FF562A","0DBAB2","E9F4FC","393946","FCCD14","1860E5","8139B8","B71534"},
  new[]{"","1A1A1D","D29848","DAE0ED","981D32"},
  new[]{"","111213","353332","463F39"},
  new[]{"","6CB9FF","FFD559","90FFEA","D8ABFF"},
  new[]{"","CF181D","FFD757","18B4EE","F1F2F3"}
 };
 int[] costs={0,550,380,310,680};
 int Variant(int i,int k)=>livery[i]>>(k*4)&15;
 string Finish(int i,int k,string stock){
  int v=Variant(i,k);return v==0||v>=shades[k].Length?stock:shades[k][v];
 }
 int Price(int k,int v)=>v==0||k==0||(extras[selected]&(1<<(5*k+v)))!=0?0:costs[k];
 bool StyleCar(int k,int v){
  int c=Price(k,v);if(bank<c||!Owned(selected))return false;
  if(online&&!localGarage){SendShop("style",k,v);return true;}
  bank-=c;if(k>0&&v>0)extras[selected]|=1<<(5*k+v);
  livery[selected]=(livery[selected]&~(15<<(k*4)))|(v<<(k*4));FitPreview();Save();Record("paint",k+" "+v+" cost="+c);return true;
 }
 int[] options=new int[5];
 // Paint chips are a local fitting. Only the confirmation path spends
 // credits or changes the livery packed into a save or a network packet.
 Vehicle swatchCar;
 int shownCoat=-1;
 int DraftCoat(){
  if(!workshop||!appearance||driving)return livery[selected];
  int mask=0;
  for(int i=0;i<5;i++)mask|=options[i]<<(i*4);
  return mask;
 }
 static readonly string[] finishKeys={"_Basecoat","_Alloy","_Rubber","_LED","_Bodykit"};
 static readonly string[] stockColors={"","9EA6AE","212328","ECF6FF","232833"};
 void FitPreview(){
#if !RR_BOT
  int preset=DraftCoat();
  if(car==null||car.rig==null||swatchCar==car&&shownCoat==preset)return;
  swatchCar=car;shownCoat=preset;
  var rig=car.rig;
  for(int k=0;k<5;k++){
   int code=(preset>>(k*4))&15;
   string hex=code>0&&code<shades[k].Length?shades[k][code]:k==0?CarSpec.color:stockColors[k];
   FixColour(rig.tint,finishKeys[k],hex);
  }
  foreach(var part in rig.finishes)if(part)part.SetPropertyBlock(rig.tint);
  lastStudioDraw=-1;
#endif
 }
 void SwatchLine(){
  if(!appearance||DraftCoat()==livery[selected])return;
  int price=0;
  for(int i=0;i<5;i++)if(options[i]!=Variant(selected,i))price+=Price(i,options[i]);
  Slab(960,47,569,54,Ink,10);
  Icon(Auto,995,74,26,Gold);
  Label(1025,49,307,49,T("ПОПЕРЕДНІЙ ОГЛЯД","COLOUR PREVIEW"),20,White,true);
  Label(1340,49,160,49,price==0?T("Безкоштовно","Free"):price+" CR",21,Gold,true,Rt);
  if(ActionButton(1264,766,262,58,Retry,T("Скинути огляд","Reset preview"))){
   for(int j=0;j<5;j++)options[j]=Variant(selected,j);
   FitPreview();
  }
 }
 void Workshop(){
  Fill(-1600,-1000,2200,3200,Alpha(Deep,.97f));Fill(600,-1000,190,3200,Alpha(Deep,.97f),fade);
  Logo(52,60);Label(120,42,419,45,CarSpec.model.ToUpperInvariant(),24,White,true);
  RaceText(51,90,361,71,T("МАЙСТЕРНЯ","WORKSHOP"),39,White);
  Label(398,99,179,50,bank.ToString("N0")+" CR",23,Gold,true,Rt);
  if(ActionButton(55,182,249,56,Gauge,T("Тюнінг","Tuning"),!appearance))appearance=false;
  if(ActionButton(316,182,262,56,Auto,T("Вигляд","Styling"),appearance))appearance=true;
  string[] labels=appearance?new[]{T("Кузов","Body"),T("Диски","Rims"),T("Шини","Tyres"),T("Фари","Lights"),T("Обвіси","Trim")}:new[]{T("Гальма","Brakes"),T("Розгін","Acceleration"),T("Швидкість","Speed"),T("Нітро","Nitro"),T("Керованість","Handling")};
  string[] stats={Braking.ToString("0.0")+" m/s²",Acceleration.ToString("0.0")+" m/s²",RoundToInt(TopSpeed*3.6f)+" km/h",NitroTime.ToString("0.0")+" s",RoundToInt(100*Handling)+"%"};
  for(int k=0;k<5;k++){
   float y=271+k*93;Rule(55,y-9,524);Label(54,y,202,38,labels[k],22,White,true);
   if(!appearance){
    Label(54,y+35,161,33,stats[k],18,Ice,true);
    for(int j=0;j<5;j++)Slab(199+j*31,y+46,28,8,j<Level(k)?Mint:Line,3);
    Label(215,y,140,34,"+ "+Level(k)+" / 5",17,Muted,true,M);
    int cost=TunePrice(k);
    if(ActionButton(380,y+7,198,56,Plus,Level(k)==5?"MAX":cost+" CR",false,null,false,Level(k)<5&&cost<=bank))Tune(k);
   }else{
    int n=shades[k].Length;
    for(int j=0;j<n;j++){
     var box=new Rect(55+j*34,y+37,31,29);ColorUtility.TryParseHtmlString("#"+(j==0?"526382":shades[k][j]),out var c);
     Fill(box.x,box.y,31,29,j==options[k]?White:j==Variant(selected,k)?Mint:Line);
     Fill(box.x+3,box.y+3,25,23,c);if(j==0)Icon(Retry,box.x+15,box.y+14,18,White);
     if(Hit(box)){options[k]=j;FitPreview();}
     if(j==options[k]){
      Fill(box.x,box.y+32,31,2,j==Variant(selected,k)?Mint:Gold);
     }
    }
    int v=options[k],p=Price(k,v);bool equipped=v==Variant(selected,k);
    if(ActionButton(380,y+7,198,56,equipped?Tick:p==0?Auto:Cash,equipped?T("Обрано","Fitted"):p==0?T("Надіти","Apply"):p+" CR",false,null,false,!equipped&&p<=bank))StyleCar(k,v);
   }
  }
  SwatchLine();
  if(ActionButton(54,770,264,65,Back,T("Назад","Back"),false,"ESC"))workshop=false;
  Label(341,762,245,81,appearance?T("Фарба безкоштовна","Free body paint"):T("5 рівнів для авто","5 levels per car"),18,Muted,true,M);
 }
 void ApplyGraphics(){
  QualitySettings.antiAliasing=quality==0?0:quality==1?2:4;
  SetSunShadows();
  ApplyTrafficDetail();
  cam.farClipPlane=sight[range]+2900;
  var d=new float[32];d[8]=sight[range];d[9]=sight[range]*.147f;cam.layerCullDistances=d;LightSetup();
  Record("graphics",$"preset={quality} shadowAtlas={AtlasSize} shadowRange={ShadowRange} sight={sight[range]}");
 }
 void VideoPanel(){
  Label(408,229,320,59,T("Графіка","Graphics"),25,White,true);
  int preset=Choice(229,new[]{T("Низька","Low"),T("Середня","Medium"),T("Висока","High")},quality);
  if(preset!=quality){quality=preset;range=quality;ApplyGraphics();}
  Label(408,326,333,59,T("Промальовування","Draw distance"),22,White,true);
  int far=Choice(326,new[]{"1100 m","1850 m","2650 m","3600 m"},range);
  if(far!=range){range=far;ApplyGraphics();}
  Rule(408,408,781);
  Label(408,421,350,42,T("Тіні сонця","Sun shadows"),21,White,true);
  Label(760,421,428,42,AtlasSize+" × "+AtlasSize+"     /     "+Distance(ShadowRange),21,Ice,true,Rt);
  Label(408,467,350,42,T("Рух транспорту","Traffic motion"),21,White,true);
  Label(730,467,458,42,quality==2?T("Кожен кадр на всій карті","Every frame across the map"):
   T("У кадрі та до ","On screen and within ")+Distance(FullTrafficRange),20,Ice,true,Rt);
  if(hints)Label(408,534,790,46,BindName(KeyCode.F3)+"   FPS       "+BindName(KeyCode.F11)+T("   На весь екран","   Full screen"),21,Ice,true);
  if(ActionButton(407,728,349,69,Back,T("Назад","Back"),true,"ESC"))video=false;
 }
}
