#if RR_VERIFY
using UnityEngine;
using UnityEngine.Profiling;
using System;
using System.Collections;
using System.Linq;
using V=UnityEngine.Vector3;
using BenchTimer=System.Diagnostics.Stopwatch;
using Process=System.Diagnostics.Process;
public partial class Rivals {
 [Serializable] class FrameReport {
  public int preset,weather,cars,frames,seed,width,height,collections;
  public int slowest,streetDrawn,treeDrawn;
  public double drainMs,steadyLow1,steadyMaxMs;
  public double meanSubmitMs,meanRenderMs,meanWaitMs,slowSimMs,slowSubmitMs,slowRenderMs,slowWaitMs;
  public double fps,low1,meanMs,p95Ms,p99Ms,maxMs,meanSimMs,gcMarkersMs,cpuSeconds,wallSeconds;
  public long beginUtc,endUtc,rss,managed,nativeAndManaged,graphicsEstimate;
 }
 // The same drive and number of rendered frames on every build. Count
 // wall frames including CPU stalls and GPU completion, without swapchain or setup.
 // Reproducible graphics loads, independent of permanent player profiles.
 // Cases 0/1 drive a camera-mounted car over 1.2 km of road at 90 m/s.
 // Case 2 runs normal traffic in town. Case 3 applies 24 simultaneous
 // crash impulses through the damage system at the same instant.
 V loadOrigin,loadForward;
 int loadHits;
 void StartLoad(int test){
  EmptyStreet();loadHits=0;
  if(test<2){
   V p=Along(dist[120],-2.3f,out var yaw);
   PutCar(p+V.up*.028f,yaw*V.forward);
   loadOrigin=loc;
   return;
  }
  if(test==2){
   loadOrigin=suburbs[1]+XZ(-31,-45);
   loadForward=Flat(suburbs[1]-loadOrigin).normalized;
   PutCar(Ground(loadOrigin,.03f),loadForward);
   return;
  }
  loadOrigin=Ground(XZ(405,-testLane),.04f);
  loadForward=V.right;
  PutCar(loadOrigin,loadForward);
  for(int j=0;j<24;j++){
   bool civil=j%2==0;
   var b=civil?Make(civilTypes[j%civilTypes.Length],j%5,civilianNames[j%civilTypes.Length]):Make(j/2,1);
   V h=((j/4)%2==0?1:-1)*V.right;
   V p=loadOrigin+V.right*(11+j/4*5.76f)+V.forward*((j%4-1.5f)*3.42f);
   b.hp=.29f;b.trackDir=b.heading=h;
   b.Show(Ground(p,.036f),Incline(p,h),0,0,0);
   b.beforeMove=b.position;
   salvage.Add(b);
  }
 }
 void LoadStep(int test,int step){
  const float dt=1f/60;
  Fall(dt);
  if(test<2){
   float s=dist[120]+(step+1)*1.5f;
   loc=Along(s,-2.3f,out var q)+V.up*.026f;
   V f=q*V.forward;
   angle=q.eulerAngles.y;vel=f*90;actual=90;boost=(step/101)%2==1;
   SettleRide(f,dt);ShowOnWheels(90,0,dt);
   return;
  }
  if(test==2){
   Sim(dt,0,0,false,false);return;
  }
  if(step==60){
   foreach(var b in salvage){
    HitBot(b,-b.heading,b.heading,34,true);
    if(b.hp<=0&&b.burn>0)loadHits++;
    b.drift=b.heading*4.27f;
   }
  }
  for(int i=0;i<salvage.Count;i++)
   MoveWreck(salvage[i],dt,loadForward,V.back);
  SeparateTraffic(dt);
 }
 IEnumerator MeasureClient(){
  holding=true;naming=false;Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;
  bool stress=ReviewOption("-rrstress");
  bool isolates=stress&&ReviewOption("-rrisolate");
  const int block=60,phases=8;
  long blockAt=0;
  int n=isolates?block*phases:stress?800:600;
  float[] times=new float[n];
  var collector=Recorder.Get("GC.Collect");
  if(collector!=null&&collector.isValid)collector.enabled=true;
  using var proc=Process.GetCurrentProcess();
  for(int test=isolates?3:0;test<4;test++){
   quality=test==0?0:test==1?1:2;weather=test==3?3:0;range=1;
   if(stress){
    quality=test==0?0:2;range=test==0?0:3;
    weather=test==0?3:test==1?2:test==2?9:1;
   }
   int seed=93021+test;
   UnityEngine.Random.InitState(seed);
   freeLimit=test==0?0:test==3?100:20;civilLimit=test==0?0:test==3?200:50;
   if(stress&&test!=2)civilLimit=freeLimit=0;
   if(stress&&test==2){civilLimit=200;freeLimit=100;}
   bots=freeLimit>0;traffic=civilLimit>0;
   completed=63;home=0;
   if(stress)owned=(1<<Fleet.Length)-1;
   SelectCar(stress?11:0);ApplyGraphics();Drive();
   if(stress)StartLoad(test);else ResetAt(120);
   for(int j=0;j<400&&rivals.Count<freeLimit;j++)SpawnFree();
   for(int j=0;j<700&&commuters.Count<civilLimit;j++)SpawnTraffic();
   Ensure(rivals.Count==freeLimit&&commuters.Count==civilLimit,"benchmark population");
   if(!stress){actual=27;vel=Forward(120)*27;}
   // RR_VERIFY disables the normal camera so hidden windows need an explicit render.
   int rendered=0;
   void Count(Camera c){if(c==cam)rendered++;}
   Camera.onPostRender+=Count;
   cam.enabled=false;
   frame=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,Mathf.Max(1,QualitySettings.antiAliasing));
   cam.targetTexture=frame;
   var readback=new Texture2D(8,8,TextureFormat.RGB24,false);
   void Drain(){
    var prev=RenderTexture.active;
    RenderTexture.active=frame;readback.ReadPixels(new Rect(636,356,8,8),0,0,false);RenderTexture.active=prev;
   }
   for(int k=0;k<90;k++){DrawWildland(cam);cam.Render();yield return null;}
   Drain();rendered=0;
   var result=new FrameReport{frames=n,preset=quality,weather=weather,cars=rivals.Count+commuters.Count+salvage.Count,
    seed=seed,width=frame.width,height=frame.height,gcMarkersMs=collector!=null&&collector.isValid?0:-1};
   proc.Refresh();double core=proc.TotalProcessorTime.TotalSeconds;
   int gc=GC.CollectionCount(0);
   result.beginUtc=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
   double unit=1000d/BenchTimer.Frequency;
   double peak=0;
   long start=BenchTimer.GetTimestamp(),previous=start,logic=0,draw=0,render=0,stall=0;
   for(int i=0;i<n;i++){
    int phase=i/block;
    if(isolates&&i%block==0){
     int detailed=0;
     for(int k=0;k<salvage.Count;k++){
      var car=salvage[k];
      int mode=phase==2?0:phase==3?1:phase==4?(k<6?0:1):-1;
      car.detail.ForceLOD(mode);
      if(mode==0||mode<0&&car.rig.panels.isVisible)detailed++;
     }
     flame.GetComponent<Renderer>().enabled=ash.GetComponent<Renderer>().enabled=phase!=5;
     QualitySettings.shadows=phase==6?ShadowQuality.Disable:ShadowQuality.All;
     Debug.Log("ISOLATE_START phase="+phase+" close="+detailed+" bias="+QualitySettings.lodBias+" size="+salvage[0].detail.size);
    }
    if(isolates&&phase==7){
     Shader.SetGlobalInt("_RRHotCount",0);
     if(grading)grading.spots=0;
    }
    if(isolates&&i%block==8){Drain();blockAt=BenchTimer.GetTimestamp();}
    long before=BenchTimer.GetTimestamp();
    if(stress)LoadStep(test,i);
    else{
     var target=Along(dist[index]+22,1,out _);
     float err=V.SignedAngle(Quaternion.Euler(0,angle,0)*V.forward,target-loc,V.up);
     Fall(1f/60);
     Sim(1f/60,actual<32?1:0,Mathf.Clamp(err*.084f,-1,1),false,false);
    }
    if(wrecked)throw new Exception("Benchmark driver wrecked");
    Ensure(float.IsFinite(loc.x+loc.z+actual),"benchmark finite");
    long after=BenchTimer.GetTimestamp();
    DrawWildland(cam);long submitted=BenchTimer.GetTimestamp();
    cam.Render();long done=BenchTimer.GetTimestamp();
    yield return null;
    if(isolates&&i%block==block-1){
     Drain();
     double ms=(BenchTimer.GetTimestamp()-blockAt)*unit/(block-8);
     Debug.Log(FormattableString.Invariant($"ISOLATE_TIME phase={phase} ms={ms:F3}"));
     string export=System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"../Tests/Incident"));
     System.IO.Directory.CreateDirectory(export);
     var pixels=new Texture2D(frame.width,frame.height,TextureFormat.RGB24,false);
     var target=RenderTexture.active;RenderTexture.active=frame;
     pixels.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
     RenderTexture.active=target;
     System.IO.File.WriteAllBytes(System.IO.Path.Combine(export,"Fire"+phase+".png"),pixels.EncodeToPNG());
     Destroy(pixels);
    }
    if(i==n-1){
     long flushAt=BenchTimer.GetTimestamp();
     Drain();result.drainMs=(BenchTimer.GetTimestamp()-flushAt)*unit;
    }
    long stamp=BenchTimer.GetTimestamp();
    times[i]=(float)((stamp-previous)*unit);previous=stamp;
    logic+=after-before;draw+=submitted-after;render+=done-submitted;stall+=stamp-done;
    result.streetDrawn=Mathf.Max(visiblePosts,result.streetDrawn);result.treeDrawn=Mathf.Max(treesInView,result.treeDrawn);
    if(times[i]>peak){
     peak=times[i];result.slowest=i;result.slowSimMs=(after-before)*unit;
     result.slowSubmitMs=(submitted-after)*unit;result.slowRenderMs=(done-submitted)*unit;result.slowWaitMs=(stamp-done)*unit;
    }
    if(result.gcMarkersMs>=0)result.gcMarkersMs+=collector.elapsedNanoseconds/1e6;
   }
   result.endUtc=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
   result.collections=GC.CollectionCount(0)-gc;
   proc.Refresh();result.cpuSeconds=proc.TotalProcessorTime.TotalSeconds-core;
   result.wallSeconds=(previous-start)/(double)BenchTimer.Frequency;
   result.rss=proc.WorkingSet64;result.managed=GC.GetTotalMemory(false);
   result.nativeAndManaged=Profiler.GetTotalAllocatedMemoryLong();
   result.graphicsEstimate=Profiler.GetAllocatedMemoryForGraphicsDriver();
   result.fps=n/result.wallSeconds;result.meanMs=result.wallSeconds*1000/n;
   result.meanSimMs=logic*1000d/BenchTimer.Frequency/n;
   result.meanSubmitMs=draw*unit/n;result.meanRenderMs=render*unit/n;result.meanWaitMs=stall*unit/n;
   if(stress&&test==3)Ensure(loadHits==24,"simultaneous impacts "+loadHits);
   if(stress)Debug.Log("RR_STRESS case="+test+" distance="+(test<2?n*1.5f:0)+" hits="+loadHits);
   // Keep the legacy metric inclusive of the final synchronous GPU readback.
   // Separate it from ordinary frame pacing, without discarding simulation spikes.
   var cadence=(float[])times.Clone();
   cadence[n-1]=Mathf.Max(0,cadence[n-1]-(float)result.drainMs);
   Array.Sort(cadence);result.steadyLow1=1000/cadence.Skip(n-n/100).Average();
   result.steadyMaxMs=cadence[n-1];
   Array.Sort(times);result.low1=1000/times.Skip(n-n/100).Average();
   result.p95Ms=times[n*95/100-1];result.p99Ms=times[n*99/100-1];result.maxMs=times[n-1];
   Ensure(rendered==n,"offscreen camera render count");
   Camera.onPostRender-=Count;cam.targetTexture=null;
   RenderTexture.ReleaseTemporary(frame);frame=null;Destroy(readback);
   Debug.Log("RR_FRAME "+JsonUtility.ToJson(result));
   ToGarage();yield return null;
  }
  if(collector!=null&&collector.isValid)collector.enabled=false;
  Ensure(logErrors==0,"benchmark errors");
  Debug.Log(stress?"RR_STRESS_PASS":"RR_BENCH_PASS");Application.Quit();
 }
}
#endif
