using static System.MathF;

// This lab drives the same timeline compiled by Unity. It models delivery
// of complete TCP records, not a kernel network driver. A lost transmission
// holds following records until a retry. They are never delivered out of order.
static partial class NetChecks {
 readonly record struct Delivery(double sent,double received);
 static float RoadPosition(double seconds){
  float t=(float)seconds;
  if(t<=3)return 21*t;
  if(t<=4)return 63+21*(t-3)-10.5f*(t-3)*(t-3);
  if(t<=5)return 73.5f;
  if(t<=7)return 73.5f-5*(t-5);
  if(t<=8)return 63.5f;
  return 63.5f+19*(t-8);
 }
 static float Rate(double seconds)=>seconds<=3?21:seconds<4?(4-(float)seconds)*21:seconds<=5?0:seconds<7?5:seconds<=8?0:19;
 static void MakePose(RRCar car,double time){
  float d=RoadPosition(time);
  car.x=4*Sin(d*.032f);car.z=d;car.speed=Rate(time);
  car.reverse=time>=5&&time<7;car.braking=time>3&&time<4;
  car.yaw=(360+Atan(.128f*Cos(d*.032f))*180/PI)%360;
  car.steering=7*Sin(d*.042f);car.drift=time>9&&time<10?15:0;
 }
 sealed class TimelineStats {
  public int cases,delivered,blocked,resent,coalesced,frames,freezes,recoveries,invalid,backwards,restDrift,legitimateGaps;
  public double meanBufferMs,maxBufferMs,meanError,maxError,peakStep,maxResume,peakYaw,meanAgeMs,worstAgeMs;
  public object Report()=>new{cases,delivered,blocked,resent,coalesced,frames,freezes,recoveries,invalid,backwards,restDrift,legitimateGaps,
   bufferMs=meanBufferMs/frames,maxBufferMs,averageAgeMs=meanAgeMs/frames,worstAgeMs,meanInterpolationErrorM=meanError/frames,
   peakErrorM=maxError,peakContinuousStepM=peakStep,maxResumeStepM=maxResume,peakContinuousYaw=peakYaw};
 }
 static void Synthetic(TimelineStats st,int seed,int tick,int ping,int loss,int jitter,int outage,int fps){
  var rng=new Random(seed);
  var packets=new List<Delivery>();
  double last=0,emit=0;
  for(int i=0;i<=tick*19;i++){
   double stamp=i/(double)tick;
   if(stamp+1e-7<emit)continue;
   emit+=1d/Math.Min(tick,20);
   double path=(ping*.5+rng.NextDouble()*jitter)/1000;
   double due=stamp+path;
   if(rng.Next(100)<loss){
    due+=Math.Max(.045,ping*.001+.012);st.resent++;
   }
   if(stamp>=10&&stamp<10+outage*.001)due=Math.Max(due,10+outage*.001+path);
   if(due<last)st.blocked++;
   last=Math.Max(last,due);
   packets.Add(new(stamp,last));
  }
  st.cases++;
  var clock=new PlaybackClock();var buffer=new TrailBuffer();var car=new RRCar();
  int rx=0;NetworkPose previous=default;
  bool ready=false;
  for(int j=0;j<18*fps;j++){
   double now=j/(double)fps;
   int stop=rx;
   while(stop<packets.Count&&packets[stop].received<=now+1e-9)stop++;
   // The receiver retains the most recent four pictures in a burst,
   // including the latest state. Reliable messages are tested separately.
   if(stop-rx>4){st.coalesced+=stop-rx-4;rx=stop-4;}
   int priorCuts=buffer.Cuts,priorSync=clock.resyncs;
   double before=clock.cursor;
   while(rx<stop){
    var item=packets[rx++];
    if(!clock.Frame(item.sent,now))throw new Exception("unordered delivery");
    MakePose(car,item.sent);buffer.Add(car,item.sent,clock.cursor);
    st.delivered++;
   }
   if(!clock.ready)continue;
   clock.Step(1f/fps);
   var p=buffer.Sample(clock.cursor);
   bool discontinuous=clock.resyncs!=priorSync||buffer.Cuts!=priorCuts;
   if(discontinuous)st.recoveries++;
   if(!float.IsFinite(p.x+p.z+p.speed+p.yaw)||!double.IsFinite(clock.cursor))st.invalid++;
   if(ready&&clock.cursor+1e-6<before)st.backwards++;
   if(ready&&p.speed==0&&previous.speed==0&&p.time==previous.time&&Abs(p.z-previous.z)>.0001f)st.restDrift++;
   if(ready&&j>=fps){
    float move=Abs(p.z-previous.z);
    float yaw=(float)Math.Abs(Math.IEEERemainder(p.yaw-previous.yaw,360));
    if(!discontinuous){
     st.peakStep=Math.Max(st.peakStep,move);st.peakYaw=Math.Max(st.peakYaw,yaw);
     if(move>33f/fps+.16f){
      // A pose cutting across an unavailable part of the stream counts
      // separately. It is never counted as normal interpolation quality.
      if(p.time-previous.time>.2)st.legitimateGaps++;
      else throw new Exception($"Step seed={seed} hz={tick} fps={fps} ping={ping} jitter={jitter} loss={loss} outage={outage} t={now:F3} move={move:F3} cursor={clock.cursor:F3} prev={before:F3}");
     }
    }else st.maxResume=Math.Max(st.maxResume,move);
    if(before==clock.cursor&&previous.speed>5)st.freezes++;
    double error=Abs(p.z-RoadPosition(clock.cursor));
    st.maxError=Math.Max(error,st.maxError);st.meanError+=error;
    st.meanBufferMs+=clock.Delay*1000;st.maxBufferMs=Math.Max(st.maxBufferMs,clock.Delay*1000);
    double age=(now-clock.cursor)*1000;
    st.meanAgeMs+=age;st.worstAgeMs=Math.Max(st.worstAgeMs,age);st.frames++;
   }
   ready=true;previous=p;
  }
  if(clock.latest<16.65||clock.cursor<16.1||clock.Delay>.186f)throw new Exception($"Recovery failed seed={seed} last={clock.latest} cursor={clock.cursor}");
 }
 public static void Matrix(string[] args){
  int first=Argument(args,"--seed",93021,0,2000000000);
  int[] pings=[0,20,50,100,150,250,500],losses=[0,1,3,5,10],jitters=[0,20,50,100,150],
   pauses=[0,500,1000,2500,5000],rates=[15,30,60,120,144],ticks=[10,30,90];
  // Seed 318509. One visible pose followed by a held TCP batch. Even
  // when the clock has spent the extrapolation allowance, a single pose
  // has no velocity vector and is still drawn at its original location.
  var single=new TrailBuffer();var firstCar=new RRCar();
  MakePose(firstCar,0);single.Add(firstCar,0);
  var firstView=single.Sample(.04);
  for(int i=1;i<=3;i++){MakePose(firstCar,.1*i);single.Add(firstCar,.1*i,.04);}
  Check(Abs(single.Sample(.04).z-firstView.z)<.001f&&
    single.Sample(.116).z-firstView.z<=33f/15+.16f&&
    Abs(single.Sample(.2).z-RoadPosition(.2))<.001f,"first held pose after a delayed batch");
  var normal=new TimelineStats();var strained=new TimelineStats();var interrupted=new TimelineStats();
  int serial=0;
  foreach(int tick in ticks)foreach(int ping in pings)foreach(int loss in losses)
   foreach(int jitter in jitters)foreach(int outage in pauses)foreach(int fps in rates){
    Synthetic(outage>0?interrupted:loss+jitter>0?strained:normal,first+serial++,tick,ping,loss,jitter,outage,fps);
   }
  Metric("TCP-model",new{first,serial,pings,losses,jitters,pauses,rates,ticks,normal=normal.Report(),strained=strained.Report(),interrupted=interrupted.Report()});
  foreach(var group in new[]{normal,strained,interrupted}){
   if(group.invalid+group.backwards+group.restDrift>0)throw new Exception("timeline invariant");
  }
  if(normal.recoveries>0||normal.maxError>.95)throw new Exception("baseline playback");
  var trail=new TrailBuffer();
  var sample=new RRCar{x=2,z=5,yaw=356,speed=12};
  trail.Add(sample,3);sample.yaw=4;sample.z=6.2f;trail.Add(sample,3.1);
  var middle=trail.Sample(3.05);
  Check(Abs(middle.z-5.6f)<.01f&&Abs(middle.yaw-360)<.01f,"heading through north");
  sample.warp++;sample.x=250;sample.speed=0;trail.Add(sample,3.2);
  Check(trail.Sample(3.15).x==250&&trail.Sample(20).x==250,"warp and rest");
  Console.WriteLine("MATRIX_PASS");
 }
}
