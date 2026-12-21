using UnityEngine;
using static UnityEngine.Mathf;
public partial class Rivals{
 readonly string[] titles={"Machines With Feelings","All The Fight Left","New Gods","Cyber Anxiety","Night Life","Fires Uptown","Street Lights Passing By","Internal Panic","We Used To Dance"};
 AudioClip[] tracks=new AudioClip[9];
 AudioSource incoming,uiSound,ignition;
 int playing=-1,mixing=-1,remember=1,pick,dragVolume=-1;
 float transition,musicGain;
 bool audioPanel,muted;
 int[] levels={85,42,84,72};
 float FX=>levels[2]*.01f;
 const float CrossDuration=1.32f;
 System.Collections.IEnumerator CacheTracks(){
  int first=pick;for(int j=0;j<tracks.Length;j++){
   int id=(j+first)%tracks.Length;
   if(tracks[id])continue;
   var req=Resources.LoadAsync<AudioClip>("RRMusic/Track"+id);yield return req;
   tracks[id]=(AudioClip)req.asset;
   if(tracks[id]&&tracks[id].loadState==AudioDataLoadState.Unloaded)tracks[id].LoadAudioData();
  }

 }
 void SetupMix(){
  incoming=gameObject.AddComponent<AudioSource>();uiSound=gameObject.AddComponent<AudioSource>();ignition=gameObject.AddComponent<AudioSource>();
  tune.volume=incoming.volume=ignition.volume=0;incoming.loop=tune.loop=ignition.loop=true;
  ignition.clip=Resources.Load<AudioClip>("Motors/Idle");
  if(!testing)ignition.Play();
  pick=Clamp(remember-2,0,8);StartCoroutine(CacheTracks());
 }
 void MixSettings(){
  AudioListener.volume=testing?0:levels[0]*.01f;
  if(!fx)return;
  fx.volume=FX;uiSound.volume=levels[3]*.01f;sting.volume=levels[3]*.0048f;
 }
 void SetMusic(int mode){
  music=Clamp(mode,0,10);
  if(music>0){remember=music;if(music>=2)pick=music-2;}
#if !RR_BOT && !RR_VERIFY
  PlayerPrefs.SetInt("playlist07",music);PlayerPrefs.SetInt("lastPlaylist",remember);
#endif
 }
 void ToggleMusic()=>SetMusic(music==0?remember:0);
 void MusicTick(){
  if(testing||!incoming)return;
  float dt=Min(.08f,Time.unscaledDeltaTime);
  musicGain=MoveTowards(musicGain,music>0?levels[1]*.0063f:0,dt*2.6f);
  if(music==0&&musicGain<=0){
   if(!muted){tune.Pause();incoming.Pause();muted=true;}
   return;
  }
  if(muted){tune.UnPause();incoming.UnPause();muted=false;}
  int want=music>=2?music-2:playing<0?pick:playing;
  bool ending=playing>=0&&tune.clip&&tune.clip.length-tune.time<=CrossDuration+.07f;
  if(music==1&&ending)want=(playing+1)%tracks.Length;
  if(music!=0&&mixing<0&&(want!=playing||ending)&&tracks[want]&&tracks[want].loadState==AudioDataLoadState.Loaded){
   incoming.clip=tracks[want];incoming.volume=0;incoming.Play();mixing=want;transition=0;
  }
  if(mixing<0){tune.volume=musicGain;return;}
  if(!incoming.isPlaying)return;
  transition=Min(1,transition+dt/(playing<0?.25f:CrossDuration));
  float m=transition*PI*.5f;
  tune.volume=Max(0,Cos(m))*musicGain;incoming.volume=Sin(m)*musicGain;
  if(transition>=1){
   tune.Stop();var old=tune;tune=incoming;incoming=old;playing=mixing;mixing=-1;
  }
 }
 void MixerPanel(){
  string[] labels={T("Загальна","Master"),T("Музика","Music"),T("Звуки гри","Game sounds"),T("Інтерфейс","Interface")};
  if(!down)dragVolume=-1;
  for(int k=0;k<4;k++){
   float y=185+69*k;Label(412,y,230,50,labels[k],22,White,true);
   Rect box=new Rect(675,y,413,51);
   if(down&&dragVolume<0&&box.Contains(pressStart))dragVolume=k;
   if(dragVolume==k||Hit(box)){
    int v=RoundToInt(100*Clamp01((pointer.x-685)/393));
    if(v!=levels[k]){levels[k]=v;MixSettings();}
   }
   Fill(685,y+22,393,7,Line);Fill(685,y+22,3.93f*levels[k],7,Ice);Icon(Ball,685+3.93f*levels[k],y+25,18,White);
   Label(1093,y,95,51,levels[k]+"%",20,Ice,true,Rt);
  }
  Rule(410,472,784);Label(412,488,321,52,T("Плейлист","Playlist"),23,White,true);
  int mode=music==0?0:music==1?1:2;
  int next=Choice(488,new[]{T("Вимк.","Off"),T("Авто","Auto"),T("Один трек","Single")},mode);
  if(mode!=next)SetMusic(next==2?pick+2:next);
  int id=music>=2?pick:mixing>=0?mixing:Max(0,playing);
  if(ActionButton(411,562,70,59,Prev,""))SetMusic((id+8)%9+2);
  if(ActionButton(1121,562,70,59,Next,""))SetMusic((id+1)%9+2);
  Label(488,555,625,60,"0"+(id+1)+"   /   "+titles[id],25,White,true,M);
  Label(486,608,627,48,"HOLIZNACC0     /     WAVES OF NOSTALGIA 2",16,Muted,true,M);
  if(ActionButton(407,728,349,69,Back,T("Назад","Back"),true,"ESC")){audioPanel=false;Save();}
  if(hints)Label(795,728,384,66,BindName(KeyCode.M)+T("   Лише музика","   Music only"),19,Muted,true,Rt);
 }
}

