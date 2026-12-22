using System;
#pragma warning disable 0649
[Serializable] public class RRTurn {
 public int target,node;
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
 public int need;
}
[Serializable] public class RRPoint {
 public float x,z,yaw,w,h;
 public int id,level;
 public string kind;
}
[Serializable] public class RRSpec {
 public float width,half,wheelbase,accel,brake,speed,handling;
}
[Serializable] public class RRWorld {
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
[Serializable] public class RRCar {
 public int id,model,paint,kind,race,ms,door,warp,level;
 public string name,wear;
 public double burnUntil;
 public float x,z,yaw,hp=1,speed,steering,drift;
 public bool boost,reverse,braking;
 public bool ghost,friend,parked;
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
 public bool Heavy=>kind=="lamp"||kind=="citylamp";
 public static float MinSpeed(string name)=>name=="lamp"||name=="citylamp"?3.8f:1.2f;
}
// Optional and present only on physical hit packets. Unlike an impulse,
// the resolved velocity can be applied twice without adding energy.
[Serializable] public class RRVelocity { public float x,z; }
[Serializable] public class RRPacket {
 public RRVelocity after;
 public const int Protocol=4,Map=3,Content=2;
 public string op,text,name,key,proof,pin,pass,version,code,wear;
 public int protocol,map,content,id,n,k,v,seq,epoch,mask,gate,rank,home,race,level,weather,tier;
 public float x,z,yaw,speed,hp,nos,sec,cool,amount,contactX,contactZ,impulse,steering,drift;
 public bool flag,shared,savePosition,friends,admin,listed,boost,braking,reverse;
 public double stamp;
 public RRCar[] cars;
 public int[] wake;
 public RRDebris[] props;
 public RRGarage garage;
}
