using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
public static class Release {
 static bool CheckParts(GameObject model){
  foreach(string id in new[]{"Shell","Horizon","Street","WheelFL","WheelFR","WheelRL","WheelRR",
   "BrakeFL","BrakeFR","BrakeRL","BrakeRR","WiperL","WiperR","Handwheel","MirrorL","MirrorR","Occupant"}){
   var part=model.transform.Find(id);
   if(part==null||!part.GetComponent<MeshFilter>()||part.GetComponent<MeshFilter>().sharedMesh.vertexCount<4){
    Debug.LogError("Missing moving or detail part "+model.name+" "+id);return false;
   }
  }
  return true;
 }

 [MenuItem("Rivals/Build Windows")]
 public static void Build()=>WindowsAll();
 public static void Verify()=>Generate(true);
 public static void Simulation(){Generate(false,true);Smoke();}
 public static void CourseTester()=>Generate(false,true);
 public static void LinuxSimulation(){Generate(false,true,true);Smoke();}
 public static void WindowsAll(){Verify();Generate(false);Generate(false,true);Smoke();}
 [MenuItem("Rivals/Build Linux")]
 public static void LinuxAll(){Generate(false,false,true);Generate(false,true,true);Smoke();}
 public static void Linux()=>LinuxAll();
 static void Smoke(){
  bool native=Application.platform==RuntimePlatform.LinuxEditor;
  string dir=Path.GetFullPath("Release0100/"+(native?"Linux":"Windows")+"/Simulator");
  if(!native&&!File.Exists(Path.Combine(dir,"ValdoriaBot.exe")))Generate(false,true);
  var meta=System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(Path.Combine(dir,"ValdoriaBot_Data/Managed/Assembly-CSharp.dll")));
  if(meta.Contains("PlayerPrefs")||!meta.Contains("RunBot"))throw new System.Exception("Invalid bot");
  string log=Path.GetFullPath("Logs/Smoke-"+(native?"Linux":"Windows")+".log");
  var info=new System.Diagnostics.ProcessStartInfo(Path.Combine(dir,"ValdoriaBot"+(native?".x86_64":".exe")),"-batchmode -nographics -noaudio -smoke -logFile \""+log+"\""){
   WorkingDirectory=dir,UseShellExecute=false,WindowStyle=System.Diagnostics.ProcessWindowStyle.Hidden,CreateNoWindow=true};
  if(native)info.EnvironmentVariables["SDL_VIDEODRIVER"]="dummy";
  using(var p=System.Diagnostics.Process.Start(info)){
   if(!p.WaitForExit(600000)||p.ExitCode!=0)throw new System.Exception("Simulator failed. See "+log);
   Debug.Log("AUTO_BOT_PASS");
  }
 }
 static void Generate(bool qa,bool bot=false,bool linux=false){
   BuildTarget target=linux?BuildTarget.StandaloneLinux64:BuildTarget.StandaloneWindows64;
   if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target))throw new System.Exception("Missing module: "+target);
   string dir=qa?"QA0100":linux?"Release0100/Linux":"Release0100/Windows";
   if(bot)dir+="/Simulator";
   string exe=qa?"ValdoriaChecks":bot?"ValdoriaBot":"Rivals Racing";
   string output=dir+"/"+exe+(linux?".x86_64":".exe");
   PlayerSettings.companyName="Valdoria";
   PlayerSettings.productName="Rivals Racing";
   PlayerSettings.bundleVersion="0.10.0";
   PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
   PlayerSettings.defaultScreenWidth=1440; PlayerSettings.defaultScreenHeight=810;
   PlayerSettings.resizableWindow=true; PlayerSettings.runInBackground=true;
   PlayerSettings.colorSpace=ColorSpace.Gamma;
   foreach(string asset in Rivals.civilianNames){
    var civil=(ModelImporter)AssetImporter.GetAtPath("Assets/Resources/"+asset+".fbx");
    if(!civil.isReadable){civil.isReadable=true;civil.SaveAndReimport();}
    var car=Resources.Load<GameObject>(asset);
    if(!car||!CheckParts(car)||car.transform.Find("Shell")==null)throw new System.Exception("Invalid traffic asset "+asset);
    foreach(var r in car.GetComponentsInChildren<MeshRenderer>())Debug.Log("CIVIL "+asset+" "+r.name+" "+r.bounds.size+" "+r.transform.localPosition);
   }
   foreach(var spec in Rivals.Fleet){string id=spec.asset;
    var importer=(ModelImporter)AssetImporter.GetAtPath("Assets/Resources/"+id+".fbx"); if(!importer.isReadable){importer.isReadable=true; importer.SaveAndReimport();} var m=Resources.Load<GameObject>(id);
    if(!m || !CheckParts(m)||!m.transform.Find("Helmet")||!m.transform.Find("GripR")||!m.transform.Find("GripL"))throw new System.Exception("Missing model "+id);
    foreach(var t in m.GetComponentsInChildren<MeshRenderer>()) Debug.Log("MODEL "+id+" "+t.name+" "+t.bounds.size+" "+t.transform.localPosition);
   }
   var path="Assets/Valdoria.unity";
   if(!File.Exists(path)){
    var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    new GameObject("Valdoria").AddComponent<Rivals>();
    EditorSceneManager.SaveScene(scene,path);
   }
   EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
   Directory.CreateDirectory(dir);
   var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
    scenes=new[]{path},locationPathName=output,
    target=target,options=BuildOptions.None,
    extraScriptingDefines=qa?new[]{"RR_VERIFY"}:bot?new[]{"RR_BOT"}:new string[0]
   });
   Debug.Log("BUILD "+report.summary.result);
   if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed");
 }
}
