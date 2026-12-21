using UnityEngine;
using K=UnityEngine.KeyCode;
using static UnityEngine.Mathf;
public partial class Rivals{
 bool bindings,hints=true,radarOn=true,traffic=true;
 int listen=-1,keyPage;
 static readonly K[] defaults={K.W,K.S,K.A,K.D,K.Space,K.LeftShift,K.C,K.R,K.G,K.Tab,K.N,K.M,K.F3,K.F11,K.F5,K.F6,K.F8,K.Return,K.Escape,K.UpArrow,K.DownArrow,K.LeftArrow,K.RightArrow,K.RightShift,K.T,K.Y,K.F7,K.F9};
 K[] assigned=(K[])defaults.Clone();
 K Rebound(K k){int i=System.Array.IndexOf(defaults,k);return i<0?k:assigned[i];}
 string ShortKey(K k)=>k switch {K.LeftShift=>"Shift",K.RightShift=>"R Shift",K.Escape=>"Esc",K.Return=>"Enter",K.UpArrow=>"↑",K.DownArrow=>"↓",K.LeftArrow=>"←",K.RightArrow=>"→",_=>k.ToString()};
 string BindName(K k)=>ShortKey(Rebound(k));
 void Rebind(int slot,K value){
  int old=System.Array.IndexOf(assigned,value);
  if(old>=0)assigned[old]=assigned[slot];
  assigned[slot]=value;listen=-1;Save();
 }
 void CaptureKey(){
  if(!Input.anyKeyDown)return;
  foreach(K k in System.Enum.GetValues(typeof(K))){
   if(k==K.None||!Input.GetKeyDown(k))continue;
   if(k==K.Mouse0&&new Rect(1134,82,59,51).Contains(pointer)){listen=-1;return;}
   Rebind(listen,k);return;
  }
 }
 void BindingPanel(){
  string[] ua={"Газ","Гальмо","Ліворуч","Праворуч","Ручник","Нітро","Камера","На дорогу","Гараж","Карта","Мінікарта","Музика","Показ FPS","Весь екран","Заново","Скасувати","Мітка в журналі","Прийняти","Пауза","Газ 2","Гальмо 2","Ліворуч 2","Праворуч 2","Нітро 2","Чат","Чат гонки","Запрошення","Консоль"};
  string[] en={"Accelerate","Brake","Left","Right","Handbrake","Nitro","Camera","Reset","Garage","Map","Minimap","Music","FPS","Fullscreen","Restart","Cancel race","Bookmark","Accept","Pause","Accelerate 2","Brake 2","Left 2","Right 2","Nitro 2","Chat","Race chat","Invitation","Console"};
  Label(409,178,309,52,T("Підказки кнопок","Key hints"),22,White,true);
  hints=Choice(178,new[]{T("Приховати","Hide"),T("Показати","Show")},hints?1:0)==1;
  for(int j=0;j<12;j++){
   int i=j+12*keyPage;if(i>=defaults.Length)break;float x=412+j/6*400,y=252+j%6*59;
   Label(x,y,192,46,english?en[i]:ua[i],20,White,true);
   var box=new Rect(x+194,y,179,46);
   Hover(box);Slab(box.x,y,179,46,i==listen?Fire:box.Contains(pointer)?Line:Slate);
   Label(box.x,y,179,46,i==listen?"...":ShortKey(assigned[i]),20,Ice,true,M);
   if(Hit(box))listen=i;
  }
  if(ActionButton(411,623,349,54,Next,T("Ще кнопки","More keys")+"   "+(keyPage+1)+" / 3"))keyPage=(keyPage+1)%3;
  if(ActionButton(802,623,389,54,Retry,T("Відновити стандартні","Restore defaults"))){assigned=(K[])defaults.Clone();hints=true;Save();}
  if(ActionButton(407,728,349,69,Back,T("Назад","Back"),true,"ESC")){bindings=false;Save();}
  Label(782,714,418,90,listen<0?T("Зайняті кнопки міняються місцями","Conflicting keys swap places"):T("Натисни нову кнопку","Press a new key"),18,Muted,true,M);
 }
}

