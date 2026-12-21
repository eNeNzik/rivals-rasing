using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.IO;
using Proc=System.Diagnostics.Process;
public partial class Rivals {
 // Never perform a potentially blocking pipe write on Unity's game
 // thread. A stalled uplink must not stop steering or the pause menu.
 sealed class Pipe {
  public Proc process;
  public volatile bool done;
  readonly List<string> incoming=new List<string>(32);
  readonly List<(string op,string line)> outgoing=new List<(string,string)>(16);
  bool completing;
  public string error="";
  public void Start(){
   new Thread(Read){IsBackground=true,Name="Valdoria receive"}.Start();
   new Thread(Write){IsBackground=true,Name="Valdoria send"}.Start();
  }
  public bool Drained {get{lock(incoming)return done&&incoming.Count==0;}}
  public bool Next(out string line){
   lock(incoming){
    if(incoming.Count==0){line=null;return false;}
    line=incoming[0];incoming.RemoveAt(0);return true;
   }
  }
  static bool Snapshot(string msg)=>msg.StartsWith("{\"op\":\"frame\"",System.StringComparison.Ordinal);
  void Read(){
   try{
    for(string line;(line=process.StandardOutput.ReadLine())!=null;){
     if(line.Length>2100000){error="OVERSIZE";break;}
     lock(incoming){
      if(incoming.Count>=4&&Snapshot(line)){
       int pictures=0;
       for(int i=incoming.Count-1;i>=0;i--){
        if(!Snapshot(incoming[i]))continue;
        if(++pictures>=4){incoming.RemoveAt(i);break;}
       }
      }
      if(incoming.Count>=160){error="NETWORK BACKLOG";break;}
      incoming.Add(line);
     }
    }
   }catch(System.Exception ex)when(ex is IOException||ex is System.InvalidOperationException){error=ex.GetType().Name;}
   finally{done=true;Complete();}
  }
  public void Enqueue(string op,string line){
   lock(outgoing){
    if(completing)return;
    // Coalesce consecutive local moves only. Crossing a request for an
    // event or service would change the location where it is evaluated.
    int last=outgoing.Count-1;
    if(op=="move"&&last>=0&&outgoing[last].op==op)outgoing[last]=(op,line);
    else if(last>=95){error="SEND BACKLOG";done=true;completing=true;}
    else outgoing.Add((op,line));
    Monitor.Pulse(outgoing);
   }
  }
  public void Complete(){
   lock(outgoing){completing=true;Monitor.Pulse(outgoing);}
  }
  void Write(){
   try{
    var stream=process.StandardInput.BaseStream;
    while(true){
     string line;
     lock(outgoing){
      while(outgoing.Count==0&&!completing)Monitor.Wait(outgoing);
      if(outgoing.Count==0)break;
      line=outgoing[0].line;outgoing.RemoveAt(0);
     }
     var bytes=Encoding.UTF8.GetBytes(line);
     stream.Write(bytes,0,bytes.Length);stream.Flush();
    }
    process.StandardInput.Close();
   }catch(System.Exception ex)when(ex is IOException||ex is System.InvalidOperationException){error=ex.GetType().Name;done=true;}
  }
 }
}
