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
  public double fps,low1,meanMs,p95Ms,p99Ms,maxMs,meanSimMs,gcMarkersMs,cpuSeconds,wallSeconds;
  public long beginUtc,endUtc,rss,managed,nativeAndManaged,graphicsEstimate;
 }
 // The same drive and number of rendered frames on every build. Count
 // wall frames including CPU stalls and GPU completion, without swapchain or setup.
 IEnumerator MeasureClient(){
  holding=true;naming=false;Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;
  const int n=600;
  float[] times=new float[n];
  var collector=Recorder.Get("GC.Collect");
  if(collector!=null&&collector.isValid)collector.enabled=true;
  using var proc=Process.GetCurrentProcess();
  for(int test=0;test<4;test++){
   quality=test==0?0:test==1?1:2;weather=test==3?3:0;range=1;
   int seed=93021+test;
   UnityEngine.Random.InitState(seed);
   freeLimit=test==0?0:test==3?100:20;civilLimit=test==0?0:test==3?200:50;
   bots=freeLimit>0;traffic=civilLimit>0;
   completed=63;home=0;SelectCar(0);ApplyGraphics();Drive();ResetAt(120);
   for(int j=0;j<400&&rivals.Count<freeLimit;j++)SpawnFree();
   for(int j=0;j<700&&commuters.Count<civilLimit;j++)SpawnTraffic();
   Ensure(rivals.Count==freeLimit&&commuters.Count==civilLimit,"benchmark population");
   actual=27;vel=Forward(120)*27;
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
   var result=new FrameReport{frames=n,preset=quality,weather=weather,cars=rivals.Count+commuters.Count,
    seed=seed,width=frame.width,height=frame.height,gcMarkersMs=collector!=null&&collector.isValid?0:-1};
   proc.Refresh();double core=proc.TotalProcessorTime.TotalSeconds;
   int gc=GC.CollectionCount(0);
   result.beginUtc=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
   long start=BenchTimer.GetTimestamp(),previous=start,logic=0;
   for(int i=0;i<n;i++){
    long before=BenchTimer.GetTimestamp();
    var target=Along(dist[index]+22,1,out _);
    float err=V.SignedAngle(Quaternion.Euler(0,angle,0)*V.forward,target-loc,V.up);
    Fall(1f/60);
    Sim(1f/60,actual<32?1:0,Mathf.Clamp(err*.084f,-1,1),false,false);
    if(wrecked)throw new Exception("Benchmark driver wrecked");
    Ensure(float.IsFinite(loc.x+loc.z+actual),"benchmark finite");
    logic+=BenchTimer.GetTimestamp()-before;
    DrawWildland(cam);cam.Render();yield return null;
    if(i==n-1)Drain();
    long stamp=BenchTimer.GetTimestamp();
    times[i]=(stamp-previous)*1000f/BenchTimer.Frequency;previous=stamp;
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
  Debug.Log("RR_BENCH_PASS");Application.Quit();
 }
}
#endif
