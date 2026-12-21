using UnityEngine;
using static UnityEngine.Mathf;
public partial class Rivals{
 AudioSource jet,fx,sting;
 AudioClip[] cues=new AudioClip[6],engines=new AudioClip[Fleet.Length];
 float revs;
 void AudioSetup(){
  AudioSource Source(bool loop){var a=gameObject.AddComponent<AudioSource>();a.loop=loop;a.playOnAwake=false;return a;}
  motor=Source(true);motor.volume=0;tune=Source(true);tune.volume=.19f;fx=Source(false);sting=Source(false);jet=Source(true);jet.volume=0;
  string[] names={"Contact","Collapse","Submerge","Podium","Loss","Checkpoint","Nitrous"};
  for(int j=0;j<6;j++){
   var data=new float[j==3||j==4?119070:j==2?85995:j==5?11025:j==0?20727:44100];
   var rng=new System.Random(47+j);float lo=0,mid=0;
   for(int i=0;i<data.Length;i++){
    float t=i/44100f,n=(float)rng.NextDouble()*2-1,x=t*PI*2;
    lo+=(n-lo)*.054f;mid+=(n-mid)*.43f;
    float v=0;
    if(j<=1){
     v=Sin(x*(45+63*Exp(-30*t)))*.56f*Exp(-14*t)+mid*Exp(-t*21);
     v+=(.39f*Sin(x*227)*Sin(x*519)+lo)*Exp(-t*12);
     if(j==1)v+=((n-mid)*.68f*Pow(Abs(Sin(32*x)),8)+lo*2.3f)*Exp(-2.8f*t);
    }else if(j==2)v=(lo*2.8f+mid*.5f*Exp(-5*t)+.14f*Sin(x*143+8*Sin(31*x))*Pow(Abs(Sin(x*4)),5))*Exp(-t*1.65f);
    else if(j<=4){
     for(int k=0;k<4;k++){
      float age=t-k*.24f;if(age<0)continue;
      float pitch=j==3?(k==0?392:k==1?494:k==2?587:784):(k==0?370:k==1?311:k==2?247:185);
      float y=age*2*PI*pitch;v+=(.37f*Sin(y)+.12f*Sin(y*2)+.16f*Sin(y*.5f))*Clamp01(age*100)*Exp(-age*(k==3?2:4));
     }
    }else if(j==5)v=Sin(x*(692+570*t))*.55f*Exp(-10*t);
    else v=.72f*(n-mid)+lo+.08f*Sin(x*840+2*Sin(x*15));
    data[i]=Clamp(v,-.97f,.97f)*Clamp01(Min(i,data.Length-1-i)/150f);
   }
   var clip=Clip(names[j],data);if(j==6)jet.clip=clip;else cues[j]=clip;
  }
  jet.clip=Resources.Load<AudioClip>("Motors/Nitro");
  if(!testing)jet.Play();SetupMix();
 }
 void Cue(int id,float gain=1,float delay=0){
  if(testing||!fx)return;
  if(id==3||id==4){sting.Stop();sting.clip=cues[id];sting.volume=levels[3]*.0048f*gain;sting.PlayDelayed(delay);}
  else fx.PlayOneShot(cues[id],gain*.67f);
 }
 void SetMotor(int id){
  if(!jet)return;
  if(!engines[id])engines[id]=Resources.Load<AudioClip>("Motors/Motor"+id);
  motor.Stop();motor.clip=engines[id];motor.volume=0;if(!testing)motor.Play();
 }
 void MotorSound(float speed,float gas,float dt){
  if(!jet)return;
  float v=Clamp01(speed/TopSpeed);
  float rpm=v<.24f?v*3.41f:v>.81f?.66f+(v-.81f)*1.79f:.49f+Repeat((v-.24f)/.19f,1)*.39f;
  revs=MoveTowards(revs,Clamp01(rpm+(gas!=0?.061f:0)),dt*2.34f);
  motor.pitch=.71f+revs*1.19f+(v>.985f?.04f*Sin(Time.time*64):0);
  motor.volume=testing?0:FX*(.028f+.206f*revs+(gas!=0?.108f:0));
  jet.volume=MoveTowards(jet.volume,boost&&!testing?.37f*FX:0,dt*1.36f);
 }
 AudioClip Clip(string id,float[] data){
  float peak=0,ss=0;foreach(float x in data){peak=Max(peak,Abs(x));ss+=x*x;}
  Debug.Log("AUDIO "+id+" peak "+peak+" RMS "+Sqrt(ss/data.Length));
  var c=AudioClip.Create(id,data.Length,1,44100,false);c.SetData(data,0);return c;
 }
}
