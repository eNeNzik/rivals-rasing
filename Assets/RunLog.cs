using System;
using System.IO;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Rivals {
#if RR_BOT
 const string sessionType="Bot";
#elif RR_VERIFY
 const string sessionType="Check";
#else
 const string sessionType="Play";
#endif
 [Serializable] class DriveEntry {
  public string evt,detail,car,stage,mode;
  public long completedMask;
  public int ms,simMs,gate,place,body,credits,earned,opponents,civilians,level,weather,camera;
  public float x,y,z,yaw,kmh,slip,turn,gas,boostLeft,seconds,frameMs;
  public bool brake,boost;
 }
 StreamWriter journal;
 readonly DriveEntry entry=new DriveEntry();
 double clockStart,stepsTime,nextSnapshot;
 int logErrors;
 bool writing;
 float markerUntil;
 void OpenJournal(){
  clockStart=Time.realtimeSinceStartupAsDouble;
  string file=sessionType+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"Z-"+Guid.NewGuid().ToString("N").Substring(0,6)+".jsonl";
  string dir=Path.GetDirectoryName(Application.dataPath);
#if RR_BOT
  if(string.Equals(Path.GetFileName(dir),"Simulator",StringComparison.OrdinalIgnoreCase))dir=Path.GetDirectoryName(dir);
#endif
  foreach(var rootPath in new[]{dir,Application.persistentDataPath}){
   try{
    var folder=Path.Combine(rootPath,"Reports");Directory.CreateDirectory(folder);
    journal=new StreamWriter(new FileStream(Path.Combine(folder,file),FileMode.CreateNew,FileAccess.Write,FileShare.Read),new UTF8Encoding(false));
    journal.AutoFlush=true;break;
   }catch(Exception){journal=null;}
  }
  if(journal==null){Debug.LogWarning("Cannot open local driving journal");return;}
  Application.logMessageReceived+=CaptureError;
  Record("start",sessionType+" "+Application.version+" Unity "+Application.unityVersion+" "+Application.platform+" UTC "+DateTime.UtcNow.ToString("O"));
 }
 void CaptureError(string msg,string trace,LogType type){
  if(writing||type==LogType.Log||type==LogType.Warning)return;
  if(++logErrors>50)return;
  // Store just the error type and managed method, excluding machine paths and arguments.
  string code=type.ToString();
  int sep=msg.IndexOf(':');
  if(sep>0&&sep<75&&System.Text.RegularExpressions.Regex.IsMatch(msg.Substring(0,sep),@"^[\w.]+Exception$"))code=msg.Substring(0,sep);
  var function=System.Text.RegularExpressions.Regex.Match(trace,@"Rivals[.:][\w]+");
  Record("error",code+" "+function.Value);
 }
 void Record(string evt,string detail=""){
  if(journal==null||writing)return;
  writing=true;
  try {
   var d=entry;d.evt=evt;d.detail=detail;
   d.ms=(int)((Time.realtimeSinceStartupAsDouble-clockStart)*1000);d.simMs=(int)(stepsTime*1000+.5);
   d.mode=wrecked?"wreck":finished?"finish":paused?"pause":mapOpen?"map":settings?"settings":!driving?"garage":racing?"race":"free";
   d.car=CarSpec.model;bool stage=racing||finished||wrecked&&checkpoint>0;
   d.stage=stage?Current.name:"";d.gate=stage?checkpoint:0;d.place=stage?rank:0;d.seconds=stage?Round(elapsed*100)/100:0;
   d.x=Round(loc.x*100)/100;d.y=Round(loc.y*100)/100;d.z=Round(loc.z*100)/100;
   d.yaw=Round(Repeat(angle,360)*10)/10;d.kmh=Round(vel.magnitude*36)/10;d.slip=Round(slip*100)/100;
   d.body=CeilToInt((1-damage)*100);d.credits=RoundToInt(bank);d.earned=RoundToInt(unbanked);
   d.completedMask=completed;d.opponents=rivals.Count;d.civilians=commuters.Count;d.level=difficulty;d.weather=weather;d.camera=cameraMode;d.boost=boost;d.boostLeft=Round(nitro*100);
   journal.WriteLine(JsonUtility.ToJson(d));
  }catch(Exception){CloseJournal();}
  finally{writing=false;}
 }
 void DriveSample(float dt,float gas,float turn,bool brake){
  stepsTime+=dt;entry.gas=gas;entry.turn=turn;entry.brake=brake;
  entry.frameMs=sessionType=="Bot"?0:Round(Time.unscaledDeltaTime*10000)/10;
  if(stepsTime>=nextSnapshot){Record("drive");nextSnapshot=stepsTime+0.999;}
 }
 void Bookmark(){
  Record("bookmark");markerUntil=Time.unscaledTime+2.3f;
 }
 void CloseJournal(){
  Application.logMessageReceived-=CaptureError;
  try{journal?.Dispose();}catch(Exception){}journal=null;
 }
 void OnApplicationQuit(){Record("quit","errors="+logErrors);CloseJournal();}
}
