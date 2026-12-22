using System.Text;
using System.Text.Json;
sealed partial class Host {
 static readonly Dictionary<string,string> rights=new(){
  ["players"]="players.list",["kick"]="players.kick",["ban"]="players.ban",["unban"]="players.ban",
  ["mute"]="chat.mute",["unmute"]="chat.mute",["clear"]="chat.clear",["weather"]="world.weather",
  ["cancel"]="race.cancel",["traffic"]="world.traffic",["racers"]="world.traffic",["status"]="server.status",["save"]="server.save",
  ["backup"]="server.backup"
 };
 bool CanAdmin(Peer a)=>rights.Values.Any(x=>perms.Has(a.p.id,x));
 void Social(Peer a,RRPacket m){
  var id=a.p.id;
  if(a.chatAt>Now)return;
  a.chatAt=Now+.55;
  if(m.op=="friend"){
   if(!cfg.friends||!peers.TryGetValue(m.n,out var b)||b==a)return;
   if(a.p.friends.Remove(m.n)){
    b.p.friends.Remove(id);a.Tell("Friend removed");b.Tell("Friend removed");
   }else if(a.requests.Remove(m.n)){
    a.p.friends.Add(m.n);b.p.friends.Add(id);a.Tell("Friend added");b.Tell("Friend added");
   }else{b.requests.Add(id);b.Tell(a.p.name+" + friend? ESC / +");a.Tell("Request sent");return;}
   store.Flush([a.p,b.p]);return;
  }
  string msg=Wire.Clean(m.text,160);if(msg.Length==0)return;
  if(m.op=="admin"){a.Send(new(){op="text",flag=true,text=Command(msg,a)});return;}
  if(!perms.Has(id,"chat.send")||perms.muted.Contains(id)||m.op=="team"&&a.car.race==0)return;
  foreach(var u in peers.Values)
   if(m.op!="team"||u.car.race==a.car.race)u.Send(new(){op="text",n=id,text=(m.op=="team"?"[Race] ":"")+a.p.name+" #"+id+"   "+msg});
 }
 public string Command(string input,Peer sender=null){
  lock(gate){
   string[] parts=input.Trim().Split(' ',StringSplitOptions.RemoveEmptyEntries);
   string Arg(int i)=>parts.ElementAtOrDefault(i)??"";
   string cmd=Arg(0).ToLowerInvariant();
   int id=int.TryParse(Arg(1),out int parsed)?parsed:-1;
   string[] allowed=rights.Where(r=>sender==null||perms.Has(sender.p.id,r.Value)).Select(r=>r.Key).ToArray();
   if(cmd=="help")return string.Join(" ",allowed)+(sender==null?" | admin add/remove ID, user ID add/remove @group|permission [minutes], group NAME add/remove permission, permissions reload, whitelist add/remove ID, stop":"");
   if(sender!=null&&!allowed.Contains(cmd))return "Denied";
   Log($"command #{sender?.p.id??0} {cmd} {Arg(1)} {Arg(2)} {Arg(3)}");
   try{
    switch(cmd){
     case "stop":Stop();break;
     case "players":return string.Join(", ",peers.Values.Select(p=>$"#{p.p.id} {p.p.name}"));
     case "status":return $"online {peers.Count} / bots {ai.Count} / events {games.Count} / {PopulationStatus()}";
     case "clear":Broadcast(new(){op="text",k=1});break;
     case "weather":{
      int hour=Arg(1).ToLowerInvariant() switch{"day"=>0,"sunset" or "dusk"=>1,"night"=>2,"cycle"=>3,_=>-1};
      int sky=Arg(hour<0?1:2).ToLowerInvariant() switch{"" or "clear"=>0,"fog"=>1,"rain"=>2,_=>-1};
      if(parts.Length==2&&id is >=0 and <=RRWeather.MaxMode)cfg.weather=id;
      else if(hour>=0&&sky>=0&&parts.Length<=3)cfg.weather=RRWeather.Mode(hour,sky);
      else if(parts.Length==2&&sky>=0)cfg.weather=RRWeather.Mode(0,sky);
      else return "Use weather [day|sunset|night|cycle] [clear|fog|rain] or weather 0..11";
      break;
     }
     case "traffic":case "racers":
      if(id<0||parts.Length!=2)return "Use "+cmd+" <non-negative integer>";
      if(cmd=="traffic")cfg.civilians=id;else cfg.racers=id;
      Spawn(false);return "OK "+PopulationStatus();
     case "cancel":if(games.ContainsKey(id))End(id);break;
     case "save":SaveAll();break;
     case "backup":SaveAll();store.Backup();break;
     case "mute":perms.muted.Add(id);break;
     case "unmute":perms.muted.Remove(id);break;
     case "unban":perms.banned.Remove(id);break;
     case "kick":case "ban":
      if(cmd=="ban")perms.banned.Add(id);
      if(peers.TryGetValue(id,out var kick)){Leave(kick);kick.link.Dispose();}
      break;
     case "permissions":perms=Wire.Read("permissions.json",new Permissions());return "Loaded";
     case "whitelist":if(Arg(1)=="add")perms.whitelist.Add(int.Parse(Arg(2)));else perms.whitelist.Remove(int.Parse(Arg(2)));break;
     case "admin":case "user":{
      string name=cmd=="admin"?"@admin":Arg(3);
      int who=cmd=="admin"?int.Parse(Arg(2)):id;
      string action=cmd=="admin"?Arg(1):Arg(2);
      if(who<1||name.Length==0)return "Invalid user / permission";
      if(!perms.users.TryGetValue(who,out var roles))perms.users[who]=roles=new();
      string key=who+":"+name;
      if(action=="add"){
       if(!roles.Contains(name))roles.Add(name);
       if(int.TryParse(Arg(4),out var min))perms.expires[key]=DateTimeOffset.UtcNow.ToUnixTimeSeconds()+min*60L;
       else perms.expires.Remove(key);
      }else if(action=="remove")roles.Remove(name);else return string.Join(", ",roles);
      break;
     }
     case "group":{
      var list=perms.groups.GetValueOrDefault(Arg(1),[]).ToList();
      if(Arg(2)=="add")list.Add(Arg(3));else if(Arg(2)=="remove")list.Remove(Arg(3));else return string.Join(" ",list);
      perms.groups[Arg(1)]=list.Distinct().ToArray();break;
     }
     default:return "help";
    }
    Wire.Save("permissions.json",perms);return "OK";
   }catch{return "Command failed";}
  }
 }
}
static class Program {
 static async Task<int> Main(string[] args){
  Console.InputEncoding=Console.OutputEncoding=new UTF8Encoding(false);
  try{
   if(args.FirstOrDefault()=="--nettest"){
    args=args.Length==1?["--test"]:args[1..];
    if(args[0] is not ("--test" or "--policy" or "--uplink" or "--soak" or "--lab" or "--conflicts" or "--towns" or "--courses" or "--calendar" or "--traffic" or "--population" or "--matrix" or "--yard" or "--arrival" or "--bench"))
     throw new ArgumentException("Expected a test mode");
   }
   if(args.FirstOrDefault()=="--arrival"){await NetChecks.ApproachDemo();return 0;}
   if(args.FirstOrDefault()=="--yard"){NetChecks.Yard();return 0;}
   if(args.FirstOrDefault()=="--population"){NetChecks.Population(args);return 0;}
   if(args.FirstOrDefault()=="--link"){await LocalBridge.Run(args[1]);return 0;}
   if(args.FirstOrDefault()=="--uplink"){await NetChecks.Uplink();return 0;}
   if(args.FirstOrDefault()=="--policy"){await NetChecks.PolicyCheck();return 0;}
   if(args.FirstOrDefault() is "--soak" or "--lab"){await NetChecks.Lab(args);return 0;}
   if(args.FirstOrDefault()=="--towns"){NetChecks.TownGrid();return 0;}
   if(args.FirstOrDefault()=="--conflicts"){NetChecks.ConflictChecks();return 0;}
   if(args.FirstOrDefault()=="--calendar"){await NetChecks.ProgressTest();return 0;}
   if(args.FirstOrDefault()=="--courses"){NetChecks.Courses(args);return 0;}
   if(args.FirstOrDefault()=="--traffic"){NetChecks.Streets(args);return 0;}
   if(args.FirstOrDefault()=="--matrix"){NetChecks.Matrix(args);return 0;}
   if(args.FirstOrDefault()=="--bench"){await NetChecks.Benchmark(args);return 0;}
   if(args.FirstOrDefault()=="--test"){await NetChecks.Run();return 0;}
   Directory.SetCurrentDirectory(AppContext.BaseDirectory);
   if(args.FirstOrDefault()=="--init"){Host.InitFiles();return 0;}
   using var server=new Host();
   Console.CancelKeyPress+=(_,e)=>{e.Cancel=true;server.Stop();};
   Console.WriteLine("Rivals Racing 0.10.0 | help | stop");
   _=Task.Run(()=>{while(Console.ReadLine() is string line){Console.WriteLine(server.Command(line));if(line=="stop")break;}});
   await server.Run();return 0;
  }catch(Exception e){
   if(args.FirstOrDefault()=="--link")Console.WriteLine(Wire.Encode(new RRPacket{op="error",text=e.GetType().Name}));
   else Console.Error.WriteLine(e);
   return 1;
  }
 }
}
