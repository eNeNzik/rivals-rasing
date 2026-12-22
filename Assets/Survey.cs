#if RR_VERIFY
using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using V=UnityEngine.Vector3;
public partial class Rivals {
 // Export the exact same path samples the game uses, before any geometry is
 // instantiated. The terrain baker reads this instead of reconstructing roads.
 void Survey(){
  enabled=false;AudioListener.volume=0;
  try{
   Network();
   string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Tests/Survey"));
   Directory.CreateDirectory(dir);
   int count=0,turns=0;
   using(var w=new StreamWriter(Path.Combine(dir,"Roads.tsv"),false,new UTF8Encoding(false))){
    string F(float f)=>f.ToString("F4",CultureInfo.InvariantCulture);
    foreach(var route in routes){
     Ensure(route.choices.Count!=0,"isolated road "+route.id);
     turns+=route.choices.Count;
     w.WriteLine($"@\t{route.id}\t{F(route.width)}\t{route.title??"Local"}\t{route.choices.Count}");
     foreach(var v in route.path){
      Ensure(float.IsFinite(v.y),"bad elevation "+route.id);
      w.WriteLine(F(v.x)+"\t"+F(v.z)+"\t"+F(v.y));count++;
     }
    }
   }
   var seen=new System.Collections.Generic.HashSet<int>{0};
   var waiting=new System.Collections.Generic.Queue<int>();waiting.Enqueue(0);
   while(waiting.Count>0)foreach(var c in routes[waiting.Dequeue()].choices)if(seen.Add(c.route))waiting.Enqueue(c.route);
   foreach(var route in routes)Ensure(route.sharedApproach||seen.Contains(route.id),"disconnected "+route.id);
   for(int i=0;i<villages.Count;i++){
    var v=villages[i];
    Debug.Log("RR_VILLAGE "+v.label+" "+v.at);
   }
   Debug.Log($"RR_SURVEY_PASS roads={routes.Count} samples={count} turns={turns} villages={villages.Count} accessible={seen.Count}");
   Application.Quit();
  }catch(Exception e){Debug.LogException(e);Application.Quit(1);}
 }
}
#endif