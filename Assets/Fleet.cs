using UnityEngine;
using static UnityEngine.Mathf;
public partial class Rivals {
 public class Spec {
  public readonly string asset,model,edition,color;
  public readonly int price;
  public readonly float speed,accel,handling,half,axle,width;
  public Spec(string a,string m,string e,int p,float s,float ac,float hand,string paint,float l,float ax,float w){
   asset=a;model=m;edition=e;price=p;speed=s;accel=ac;handling=hand;color=paint;half=l;axle=ax;width=w;
  }
 }
 public static readonly Spec[] Fleet={
  new Spec("Charger","Dodge Charger","SRT Hellcat",0,48,6.55f,1,"F54616",2.54f,1.52f,1),
  new Spec("Mazda","Mazda MX-5","RF",0,45,6.05f,1.09f,"CF1936",1.96f,1.16f,0.89f),
  new Spec("Golf","Volkswagen Golf","GTI",3800,50,6.8f,1.08f,"E2E9EB",2.12f,1.31f,0.924f),
  new Spec("Civic","Honda Civic","Type R",5600,52,7.15f,1.09f,"197EF5",2.29f,1.36f,0.938f),
  new Spec("GR86","Toyota GR86","GT",7000,53,7.45f,1.13f,"FC6024",2.13f,1.3f,0.921f),
  new Spec("WRX","Subaru WRX","STI",9200,55,7.82f,1.1f,"1C46CB",2.28f,1.342f,0.947f),
  new Spec("Z370","Nissan 370Z","Nismo",11800,57,8.16f,1.11f,"E4B429",2.18f,1.275f,0.955f),
  new Spec("Mustang","Ford Mustang","GT",14200,60,8.7f,1.04f,"26463C",2.39f,1.36f,0.985f),
  new Spec("M4","BMW M4","Competition",17400,62,9.1f,1.1f,"32A578",2.38f,1.43f,0.981f),
  new Spec("R8","Audi R8","V10",21500,66,9.8f,1.12f,"AAADB9",2.17f,1.33f,1.01f),
  new Spec("Carrera","Porsche 911","Carrera S",25500,68,10.15f,1.16f,"2E92E4",2.235f,1.23f,0.967f),
  new Spec("Huracan","Lamborghini Huracán","EVO",32000,72,10.8f,1.18f,"B5E322",2.215f,1.312f,1.025f),
 };
 int owned=3,lastOwned,confirm=-1;
 Spec CarSpec=>Fleet[selected];
 bool Owned(int i)=>(owned&(1<<i))!=0;
 void Browse(int dir){
#if !RR_BOT
  grading.Browse(dir);
#endif
  idleView=0;orbitSpeed*=.46f;
  SelectCar((selected+dir+Fleet.Length)%Fleet.Length);
 }
 void AcceptCar(){
  if(Owned(selected)){pickingGarage=true;SelectDeparture();garageDrag=false;return;}
  if(bank<CarSpec.price)return;
  if(confirm!=selected){confirm=selected;return;}
  if(online&&!localGarage){confirm=-1;SendShop("buy");return;}
  bank-=CarSpec.price;owned|=1<<selected;lastOwned=selected;confirm=-1;Save();
  Record("purchase",CarSpec.model+" "+CarSpec.price);
 }
 int Prize(int id,int place,bool success){
  if(!success)return 0;
  int purse=meets[id].purse;
  if(meets[id].seconds>0)return purse;
  return RoundToInt(purse*(place==1?1:place==2?.70f:place==3?.45f:.12f));
 }
 void Showroom(){
  int count=0;
  for(int i=0;i<Fleet.Length;i++)if(Owned(i))count++;
  Label(398,284,131,34,(selected+1).ToString("00")+"   /   "+Fleet.Length,17,Ice,true,Rt);
  RaceText(66,319,479,53,CarSpec.model.ToUpperInvariant(),34,White);
  Label(70,369,465,29,CarSpec.edition,19,Muted);
  string[] title={T("Потужність гальм","Braking"),T("Розгін","Acceleration"),T("Швидкість","Top speed"),T("Нітро","Nitro"),T("Керованість","Handling")};
  string[] value={Braking.ToString("0.0")+" m/s²",Acceleration.ToString("0.0")+" m/s²",RoundToInt(TopSpeed*3.6f)+" km/h",NitroTime.ToString("0.0")+" s",RoundToInt(100*Handling)+"%"};
  float[] ratio={Braking/29,Acceleration/14.4f,TopSpeed/85,NitroTime/9.3f,Handling/1.42f};
  for(int i=0;i<5;i++){
   float y=404+29*i;Label(70,y,176,26,title[i],17,White,true);
   Fill(254,y+10,155,6,Line);Fill(254,y+10,155*Clamp01(ratio[i]),6,Level(i)>0?Mint:Ice);
   Label(416,y,113,26,value[i],17,White,true,Rt);
  }
  Rule(70,557,460);
  if(ActionButton(68,583,73,60,Prev,"")){Browse(-1);return;}
  if(ActionButton(455,583,73,60,Next,"")){Browse(1);return;}
  bool mine=Owned(selected),can=mine||bank>=CarSpec.price;
  string status=mine?T("У гаражі   ","Owned   ")+count+" / "+Fleet.Length:CarSpec.price.ToString("N0")+" CR";
  Icon(mine?Tick:Cash,178,612,26,mine?Mint:Gold);
  Label(202,586,237,51,status,21,mine?Mint:Gold,true,M);
  string text=mine?T("ВИЇХАТИ","DRIVE"):!can?T("БРАКУЄ ","NEED ")+(CarSpec.price-RoundToInt(bank))+" CR":confirm==selected?T("ПІДТВЕРДИТИ","CONFIRM"):T("КУПИТИ","BUY");
  if(ActionButton(66,674,466,78,mine?Sprint:Cash,text,can,can?"ENTER":null,false,can))AcceptCar();
  if(confirm<0&&ActionButton(562,680,321,65,online?Power:Globe,online?T("Від’єднатися","Disconnect"):T("Приєднатися","Join"),false,null,online)){
   if(online)Disconnect();else{netPage=1;netStatus="";}
   return;
  }
  if(hints&&confirm==selected)Label(568,685,462,55,BindName(KeyCode.Escape)+T("    Скасувати покупку","    Cancel purchase"),20,White,true);
 }
}
