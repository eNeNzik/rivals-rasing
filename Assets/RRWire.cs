using System;
#pragma warning disable 0649
public static class RRGrid { public const float Duration=5.25f; }
// The sign denotes the axis. Identical clock and dilemma-zone rule for
// local commuters and the dedicated simulation. Never stop in the box.
public static class RRCrossing {
 public static int Phase(int code,double time){
  if(code==0)return 0;
  double s=(time+Math.Abs(code)-1+(code<0?8:0))%16;
  if(s<0)s+=16;
  return s<6?0:s<7.25?1:2;
 }
 public static bool PassWindow(int code,double now,float toLine,float obstacle,float speed){
  if(code==0||toLine< -1||toLine>obstacle+27)return true;
  // If the nearest open gap would be beyond the stop line, do not
  // commit a civilian to waiting there in the opposing lane.
  float clear=Math.Max(2.15f,Math.Min(5.08f,(toLine+3)/Math.Max(8,speed*.78f)+(speed<3?1.64f:.72f)));
  return Phase(code,now)==0&&Phase(code,now+clear)==0;
 }
 public static bool Wait(int code,double time,float distance,float speed,bool committed){
  if(code==0||distance< -1.99f)return false;
  int phase=Phase(code,time);
  if(phase==0)return false;
  if(phase==1&&committed&&speed>2&&distance<speed*(speed/14+.18f))return false;
  return !(distance<=.55f&&committed&&speed>1.7f);
 }
}
[Serializable] public class RRTurn {
 public int target,node,signal;
 public float enter,exit;
}
[Serializable] public class RRPath {
 public RRTurn[] options;
 public bool approach,gravel;
 public int[] loose;
 public float width,deadline;
 public float[] x,y,z;
 public int[] gates;
 public string title;
 public long need;
 public int prize,laps;
 public float[] breadth,pace;
 public float Breadth(int node)=>breadth!=null&&(uint)node<(uint)breadth.Length?breadth[node]:width;
}
[Serializable] public class RRPoint {
 public float x,z,yaw,w,h;
 public int id,level;
 public string kind;
}
[Serializable] public class RRSpec {
 public float width,half,wheelbase,accel,brake,speed,handling;
}
[Serializable] public class RRMould {
 public string name;
 public int[] ends;
 public float[] xyz;
}
[Serializable] public class RRWorld {
 public const int Garages=13;
 public RRMould[] moulds;
 public int version;
 public RRSpec[] racers,traffic;
 public float[] forest;
 public RRPath[] roads,courses;
 public RRPoint[] garages,doors,exits,pumps,objects;
 public float[] speed;
 public int[] price;
}
[Serializable] public class RRGarage {
 public int owned=3,bank,car;
 public int[] tune=new int[12],paint=new int[12],parts=new int[12];
}
public static class RRTouch {
 public const int Free=1,Same=2,Cross=4,Mixed=8,Civilian=16,Bot=32,Wreck=64,All=127;
 public static int Layer(int first,int second,int kindA,int kindB,bool wreck){
  if(wreck)return Wreck;
  if(kindA==1||kindB==1)return Civilian;
  if(kindA==2||kindB==2)return Bot;
  if(first==0&&second==0)return Free;
  if(first==second)return Same;
  return first==0||second==0?Mixed:Cross;
 }
 public static float Kick(float speed,float approach,bool shield,bool head)=>
  Math.Min(speed*1.05f,Math.Max(speed*(shield?1.04f:head?.63f:.62f),approach*.86f));
}
[Serializable] public class RRCar {
 public int id,model,paint,kind,race,ms,door,warp,level;
 public string name,wear;
 public double burnUntil;
 public float x,z,yaw,hp=1,speed,steering,drift;
 public bool boost,reverse,braking;
 public bool ghost,friend,parked,protectedGrid;
}
// The pole pivots about (x,z). yaw specifies its fall direction, yaw-spin
// preserves the orientation of asymmetric pieces on reactivation. All times
// use the monotonic clock of this server session, never the local wall clock.
[Serializable] public class RRDebris {
 public int id,revision;
 public string kind;
 public float x,z,yaw,twist,vx,vz,omega,arc,duration;
 public double born,stamp;
 public bool sleeping;
 public bool Heavy=>kind=="lamp"||kind=="citylamp"||kind=="trafficlamp";
 public static float MinSpeed(string name)=>name=="lamp"||name=="citylamp"||name=="trafficlamp"?3.8f:1.2f;
}
// Optional and present only on physical hit packets. Unlike an impulse,
// the resolved velocity can be applied twice without adding energy.
[Serializable] public class RRVelocity { public float x,z; }
// Combine four clocks and three skies while preserving the original six IDs.
// A change to time of day alone must never change handling in rain.
internal static class RRWeather {
 public const int MaxMode=11;
 static readonly int[] packed={0,2,3,1,6,7,4,8,9,5,10,11};
 static readonly int[] daylight={0,1,0,0,2,3,1,1,2,2,3,3};
 static readonly int[] sky={0,0,1,2,0,0,1,2,1,2,1,2};
 public static int Hour(int code)=>code>=0&&code<=MaxMode?daylight[code]:0;
 public static int Sky(int code)=>code>=0&&code<=MaxMode?sky[code]:0;
 public static int Mode(int hour,int clouds)=>packed[hour*3+clouds];
 public static bool Wet(int code)=>Sky(code)==2;
}
[Serializable] public class RRPacket {
 public RRVelocity after;
 public long mask;
 public const int Protocol=5,Map=5,Content=4;
 public string op,text,name,key,proof,pin,pass,version,code,wear;
 public int protocol,map,content,id,n,k,v,seq,epoch,gate,rank,home,race,level,weather,tier;
 public float x,z,yaw,speed,hp,nos,sec,cool,amount,contactX,contactZ,impulse,steering,drift;
 public bool clientContacts;public int contactMask;
 public bool flag,shared,savePosition,friends,admin,listed,boost,braking,reverse;
 public double stamp;
 public RRCar[] cars;
 public int[] wake;
 public RRDebris[] props;
 public RRGarage garage;
}
