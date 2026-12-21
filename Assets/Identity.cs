using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 const int MinTag=3,MaxTag=20;
 string driverName="",typedName="";
 bool naming;
 Material plateInk;
 readonly System.Random tags=new System.Random();
 static readonly string[] handles={"Echo","Velo","Spark","Zephyr","Slip","Nox","Alta","Turbo","Rift","Zero","Quartz","Delta","Orbit","Wave","Bolt","Nord","Pixel","Arco","Flare","Volta","Apex","Jet","Nova","Drift","Solar","Riva","Lynx","Luna","Ghost","Sky","Atlas","Titan"};
 static readonly string[] surnames={"R","GT","RX","Fox","Sky","Ray","Reef","Rush","RS","Ace","Max","Red","Sun","Pro","SV","Key","Ink","Way","Line","Shift","Cross","Blue","Twin","Ace","Z","Dash","Run"};
 // Seat centres from Tools/cars.py, in the car's local +Z forward frame.
 static readonly float[] rearY={.676f,.538f,.680f,.652f,.583f,.676f,.604f,.651f,.636f,.513f,.556f,.489f};
 static readonly float[] rearZ={.094f,.132f,.094f,.094f,.112f,.094f,.109f,.094f,.098f,.136f,.124f,.142f};
 string BotHandle(){
  for(int k=0;;k++){
   string name=handles[tags.Next(handles.Length)]+(tags.Next(3)==0?tags.Next(10,100).ToString():surnames[tags.Next(surnames.Length)])+(k>4?tags.Next(10,100).ToString():"");
   if(string.Equals(name,driverName,System.StringComparison.OrdinalIgnoreCase))continue;
   bool taken=false;foreach(var b in rivals)if(b.nick==name){taken=true;break;}
   if(!taken)return name;
  }
 }
 void ReadProfile(){
#if RR_BOT || RR_VERIFY
  driverName="TURBO_8";
#else
  driverName=CleanTag(PlayerPrefs.GetString("driverTag08",""));
  naming=driverName.Length<MinTag;
  if(naming){typedName=driverName;driverName="";}
#endif
 }
 static string CleanTag(string raw){
  string s="";
  foreach(char c in raw){
   if(s.Length>=MaxTag)break;
   if(c>='a'&&c<='z'||c>='A'&&c<='Z'||c>='0'&&c<='9'||c>='\u0400'&&c<='\u04ff'&&char.IsLetter(c)||c=='-'||c=='_')s+=c;
  }
  return s;
 }
 void EnterName(){
  foreach(char ch in Input.inputString){
   if(ch=='\b'){if(typedName.Length>0)typedName=typedName.Substring(0,typedName.Length-1);}
   else typedName=CleanTag(typedName+ch);
  }
  if(Input.GetKeyDown(KeyCode.Escape)&&driverName.Length>0){naming=false;return;}
  if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)){if(typedName.Length>=MinTag)ClickSound();AcceptName();return;}
  Clicks();
 }
 void AcceptName(){
  string s=CleanTag(typedName);
  if(s.Length<MinTag)return;
  driverName=s;naming=false;
#if !RR_VERIFY && !RR_BOT
  PlayerPrefs.SetString("driverTag08",driverName);PlayerPrefs.Save();
#endif
  car.nick=driverName;
  if(car.plates){car.plates.gameObject.SetActive(false);Destroy(car.plates.gameObject);}
  Plates(car);
 }
 void ProfilePanel(){
  Fill(-2000,-1500,5600,3900,Alpha(Deep,.65f));
  Window(359,154,882,599);
  Logo(421,213);Label(489,204,401,41,"VALDORIA    /    DRIVER ID",18,Mint,true);
  if(driverName!=""&&ActionButton(1117,188,66,52,Cross,"")){naming=false;return;}
  if(driverName==""&&ActionButton(1025,193,155,45,Globe,english?"UA":"EN")){english=!english;Save();}
  RaceText(418,261,753,79,T("ТВІЙ НІК","YOUR DRIVER TAG"),56,White);
  Label(422,342,758,47,T("Твій нік буде на номерних знаках авто.","Shown on your car’s license plates."),22,Muted);
  Slab(420,415,757,94,C(0x081322),12);
  Slab(420,506,743,4,Ice,3);
  string caret=Repeat(Time.unscaledTime,1)<.58f&&typedName.Length<MaxTag?"|":"";
  Label(451,416,581,90,typedName+caret,44,White,true);
  Label(1046,418,98,86,typedName.Length+" / "+MaxTag,18,typedName.Length<MinTag?Gold:Muted,true,Rt);
  Label(424,531,743,41,T("3–20 символів  /  Латиниця, кирилиця, цифри, дефіс та _","3–20 characters  /  Latin or Cyrillic letters, numbers, hyphen and _"),19,Muted);
  if(ActionButton(419,608,479,79,Go,T("ПІДТВЕРДИТИ","CONFIRM"),true,"ENTER",false,typedName.Length>=MinTag))AcceptName();
  if(ActionButton(921,608,248,79,Retry,T("Випадковий","Random")))typedName=BotHandle();
 }
 public struct NameLines{
  public string first,second;
  public float width;
  public bool Two=>second!=null;
 }
 // Measure actual glyphs separately for the on-screen tag and the plate.
 // A 20-character tag with narrow glyphs can fit where a shorter one cannot.
 NameLines LayoutName(string text,int size,float maxWidth){
  face.RequestCharactersInTexture(text,size,FontStyle.Bold);
  float Advance(char c)=>face.GetCharacterInfo(c,out var info,size,FontStyle.Bold)?info.advance:size*.6f;
  float total=0;
  foreach(char c in text)total+=Advance(c);
  if(total<=maxWidth)return new NameLines{first=text,width=total};
  int split=1;float left=0,best=float.MaxValue,width=0;
  for(int i=1;i<text.Length;i++){
   left+=Advance(text[i-1]);
   float longest=Max(left,total-left);
   float score=longest-(text[i-1]=='_'||text[i-1]=='-'?size*.48f:0);
   if(score<best){best=score;split=i;width=longest;}
  }
  return new NameLines{first=text.Substring(0,split),second=text.Substring(split),width=width};
 }
 void Plates(Vehicle v){
#if !RR_BOT
  if(v.civil||string.IsNullOrEmpty(v.nick)||!face)return;
  if(!plateInk)plateInk=new Material(Resources.Load<Shader>("PlateInk"));
  v.tag=LayoutName(v.nick,17,132);
  v.plates=new GameObject("Identification").transform;
  v.plates.SetParent(v.body,false);v.plates.localRotation=Q.Inverse(v.correction);
  const float inkWidth=.388f;
  NameLines rows=LayoutName(v.nick,64,inkWidth*10/.0144f);
  float charSize=rows.Two?.0074f:.0144f;
  float squeeze=Min(1,inkWidth*10/(charSize*Max(1,rows.width)));
  Mount();
  Mount();
  ResetPlates(v);
  // A rename replaces only the lettering, not the state of the bumper.
  if(v==car&&panel)FitPlates(v,v.body.Find("Shell"),undamaged,panel.vertices,false);
  plateInk.mainTexture=face.material.mainTexture;
  void Mount(){
   Transform plate=Piece(v.plates,"EBF1E9/light",V.zero,new V(.455f,.115f,.014f));
   plate.gameObject.layer=10;
   Piece(plate,"2566AD/light",new V(-.458f,0,-.56f),new V(.079f,.986f,.09f)).gameObject.layer=10;
   InkRow(rows.first);
   if(rows.Two)InkRow(rows.second);
   void InkRow(string text){
    var tag=new GameObject("Driver tag");tag.layer=10;
    var t=tag.transform;t.SetParent(v.plates,false);
    var line=tag.AddComponent<TextMesh>();line.anchor=TextAnchor.MiddleCenter;
    line.font=face;line.fontSize=64;line.fontStyle=FontStyle.Bold;line.richText=false;line.characterSize=charSize;
    line.color=C(0x101A25);line.text=text;t.localScale=new V(squeeze,1,1);
    var mr=tag.GetComponent<MeshRenderer>();mr.sharedMaterial=plateInk;
    mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;
   }
  }
#endif
 }
}
