using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using static System.Math;

sealed class Options {
 public string serverName="Valdoria Friends",bind="0.0.0.0",economy="hybrid",antiCheat="normal",duplicateNames="suffix",emptyServer="finishRaces";
 public int port=7777,maxPlayers=10,tickRate=30,civilians=100,racers=40,difficulty=1,weather,autosaveSeconds=45,backupMinutes=30;
 public bool serverCollisionCheck;
 public bool savePosition,sharedMap,requirePassword,whitelist,strictVersionCheck,blockProtection;
 public bool friends=true,showPlayers=true,playerCollision=true,sameRaceCollision=true,crossRaceCollision=true,roamRaceCollision=true;
 public bool damageFree,damageCross,damageMixed,damageSame=true,botCollision=true,civilianCollision=true,wreckCollision=true;
 public float freezeDelay=60,emptyTimeout=600,blockingSeconds=8;
}
sealed class RaceRules {
 public bool enabled=true,animateGrid=true,fillWithBots=true,allowNitro=true,allowRepair=true,repairOnJoin,allowRamming=true;
 public int maxParticipants=8,maxPlayers=8,maxBots=4,minPlayers=1,invitationTime=15,startCountdown=3,entryCooldown=0,botDifficulty=1;
 public float rewardMultiplier=1;
}
sealed class Permissions {
 public Dictionary<string,string[]> groups=new(){
  ["player"]=["chat.send","race.create","race.join"],["moderator"]=["@player","players.kick","chat.mute","chat.clear"],
  ["admin"]=["@moderator","players.ban","world.weather","race.cancel","players.list","server.status","world.traffic"],
  ["eventManager"]=["@player","world.weather","race.cancel"]
 };
 public Dictionary<int,List<string>> users=new();
 public Dictionary<string,long> expires=new();
 public HashSet<int> banned=new(),whitelist=new(),muted=new();
 public bool Has(int id,string right){
  var visited=new HashSet<string>();
  bool Check(string rule){
   if(rule==right||rule=="*")return true;
   return rule.StartsWith('@')&&visited.Add(rule)&&groups.TryGetValue(rule[1..],out var list)&&list.Any(Check);
  }
  return Check("@player")||users.TryGetValue(id,out var custom)&&custom.Any(s=>
    (!expires.TryGetValue(id+":"+s,out var expiry)||expiry>DateTimeOffset.UtcNow.ToUnixTimeSeconds())&&Check(s));
 }
}
sealed class Profile {
 public long mask;
 public int id,home,car,paint,level;
 public string key,name,recoveryHash,wear;
 public float x,z,yaw,hp=1,cash,nos=1;
 public long cooldown;
 public bool onRoad;
 public RRGarage garage=new();
 public HashSet<int> friends=new();
}
sealed class Store:IDisposable {
 readonly SqliteConnection db;
 public Dictionary<int,Profile> users=new();
 public long mask;
 public Store(){
  Directory.CreateDirectory("data");Directory.CreateDirectory("backups");Directory.CreateDirectory("logs");
  db=new("Data Source=data/players.db;Pooling=False");db.Open();
  using var q=db.CreateCommand();
  q.CommandText="CREATE TABLE IF NOT EXISTS profiles (id INTEGER PRIMARY KEY, body TEXT NOT NULL); SELECT id, body FROM profiles";
  using var r=q.ExecuteReader();
  while(r.Read()){
   int id=r.GetInt32(0);
   if(id==0)mask=long.Parse(r.GetString(1));else users.Add(id,JsonSerializer.Deserialize<Profile>(r.GetString(1),Wire.Json));
  }
 }
 public void Flush(IEnumerable<Profile> rows){
  using var tx=db.BeginTransaction();
  using var q=db.CreateCommand();q.Transaction=tx;
  q.CommandText="INSERT OR REPLACE INTO profiles(id, body) VALUES ($id,$body)";
  var id=q.Parameters.AddWithValue("$id",0);
  var data=q.Parameters.AddWithValue("$body",mask.ToString());
  q.ExecuteNonQuery();
  foreach(var p in rows){id.Value=p.id;data.Value=Wire.Encode(p);q.ExecuteNonQuery();}
  tx.Commit();
 }
 public void Backup(){
  using var b=new SqliteConnection("Data Source=backups/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".db;Pooling=False");b.Open();db.BackupDatabase(b);
  foreach(string file in Directory.GetFiles("backups","*.db").Where(p=>System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(p),@"^\d{8}-\d{6}-\d{3}\.db$")).OrderDescending().Skip(48))File.Delete(file);
 }
 public void Dispose()=>db.Dispose();
}
sealed class Peer {
 public Profile p;
 public Link link;
 public RRCar car=new();
 public int epoch,seq,holdId,gate=1,entryEpoch,healthEpoch;
 public int retryCourse;
 public double retryUntil;
 public System.Numerics.Vector2 retryGrid;
 public double hold=-1,lastMove,shield,stationary,inviteHold=-1,chatAt,invitedAt,initialTime;
 public float credit,lateCredit;
 public double lateUntil;
 public readonly Dictionary<int,int> revisions=new();
 public readonly WreckStream bodies=new();
 public double nextSurvey,recoverUntil,boostUntil,lastStatic=-20;
 public float contactCap;
 public double lastInput,softDue;
 public System.Numerics.Vector2 pendingImpulse;
 public bool pendingTouch;
 public System.Numerics.Vector2 heading;
 public bool driving,closed;
 public double leaveBy,lastCorrectionLog=-10;
 public string leaveReason="disconnect";
 public HashSet<int> invited=new(),requests=new();
 public void Send(RRPacket m)=>link.Send(m);
 public void Tell(string text)=>Send(new(){op="text",text=text});
}
sealed partial class Host:IDisposable {
 readonly Stopwatch clock=Stopwatch.StartNew();
 double Now=>clock.Elapsed.TotalSeconds;
 readonly Store store;
 readonly Options cfg;
 readonly RRWorld world;
 readonly X509Certificate2 cert;
 readonly Dictionary<string,RaceRules> rules;
 readonly Dictionary<int,Peer> peers=new();
 readonly object gate=new();
 Permissions perms;
 public TcpListener server;
 volatile bool stop;
 string secret,salt;
 public int Port=>((IPEndPoint)server.LocalEndpoint).Port;
 public static void InitFiles(){
  var cfg=Wire.Read("server.json",new Options());
  var geo=JsonSerializer.Deserialize<RRWorld>(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"Valdoria.json")),Wire.Json);
  Wire.Read("races.json",geo.courses.ToDictionary(m=>m.title,m=>new RaceRules{botDifficulty=cfg.difficulty}));
  Wire.Read("permissions.json",new Permissions());
 }
 public Host(Options settings=null){
  cfg=settings??Wire.Read("server.json",new Options());
  if(cfg.weather is <0 or >RRWeather.MaxMode||cfg.difficulty is <0 or >2||cfg.maxPlayers<0||cfg.maxPlayers==1||cfg.tickRate is <10 or >90||cfg.economy is not ("hybrid" or "dedicated" or "sandbox")||
    cfg.antiCheat is not ("off" or "relaxed" or "normal" or "strict")||cfg.civilians<0||cfg.racers<0)throw new InvalidDataException("server.json");
  world=JsonSerializer.Deserialize<RRWorld>(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"Valdoria.json")),Wire.Json);
  if(world==null||world.version!=RRPacket.Map||world.garages?.Length!=RRWorld.Garages||
    world.exits?.Length!=RRWorld.Garages||world.doors?.Length!=RRWorld.Garages)
   throw new InvalidDataException("Install the Valdoria.json included with this server version.");
  LoadMoulds();
  rules=Wire.Read("races.json",world.courses.ToDictionary(m=>m.title,m=>new RaceRules{botDifficulty=cfg.difficulty}));
  foreach(var m in world.courses){
   if(!rules.TryGetValue(m.title,out var r))rules[m.title]=r=new(){botDifficulty=cfg.difficulty};
   if(r.botDifficulty is <0 or >2||r.minPlayers<1||r.maxPlayers<r.minPlayers||r.maxParticipants<r.minPlayers||r.maxBots<0||r.invitationTime<3||r.startCountdown<1||r.entryCooldown<0||r.rewardMultiplier is <0 or >100)throw new InvalidDataException("races.json "+m.title);
  }
  perms=Wire.Read("permissions.json",new Permissions());
  store=new();
  cert=Wire.Certificate("data/server.pfx");
  if(cfg.requirePassword){
   var pw=Environment.GetEnvironmentVariable("RR_SERVER_PASSWORD");
   if(string.IsNullOrWhiteSpace(pw))throw new InvalidOperationException("Set RR_SERVER_PASSWORD before starting");
   salt=Convert.ToHexString(RandomNumberGenerator.GetBytes(16));secret=Wire.Password(pw,salt);
  }
  InitWorld();
  Log($"config v={Wire.Version} economy={cfg.economy} savePosition={cfg.savePosition} tickRate={cfg.tickRate} serverCollisionCheck={cfg.serverCollisionCheck} {PopulationStatus()} civilianCollision={cfg.civilianCollision} botCollision={cfg.botCollision} blockProtection={cfg.blockProtection}");
  server=new TcpListener(IPAddress.Parse(cfg.bind),cfg.port);server.Start();
  Log($"{cfg.serverName} TCP {Port} capacity={(cfg.maxPlayers==0?"unlimited":cfg.maxPlayers)}  PIN {Wire.Finger(cert)}");
 }
 static readonly object logGate=new();
 static void Log(string text){
  string s=DateTime.UtcNow.ToString("O")+" "+Wire.Clean(text,250);
  lock(logGate){
   Console.WriteLine(s);
   const string path="logs/server.log";
   try{
    if(File.Exists(path)&&new FileInfo(path).Length>=8*1024*1024)File.Move(path,"logs/server.1.log",true);
    File.AppendAllText(path,s+Environment.NewLine);
   }catch(Exception e) when(e is IOException or UnauthorizedAccessException){Console.Error.WriteLine("Log write failed: "+e.Message);}
  }
 }
 long Mask(Peer a)=>cfg.sharedMap?store.mask:a.p.mask;
 bool Local=>cfg.economy=="hybrid";
 bool RoadOnly=>Local&&!cfg.savePosition;
 void EndTrip(Peer a,string reason){
  if(!RoadOnly)return;
  // Allow the deposit confirmation or crash screen to finish, but never accept a second drive.
  a.leaveBy=Now+8;a.leaveReason=reason;
 }
 void Persist(Peer a)=>store.Flush([a.p]);
 void SaveAll()=>store.Flush(peers.Values.Select(a=>a.p));
 void Broadcast(RRPacket p){foreach(var a in peers.Values)a.Send(p);}
 Task Reject(Link link,string why)=>link.Write(new(){op="error",text=why});
 async Task Connect(TcpClient tcp){
  using var link=new Link(tcp);
  Peer a=null;
  try{
   using var time=new CancellationTokenSource(75000);
   await link.tls.AuthenticateAsServerAsync(new System.Net.Security.SslServerAuthenticationOptions{ServerCertificate=cert},time.Token);
   var nonce=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
   int count;lock(gate)count=peers.Count;
   await link.Write(new(){op="hello",key=nonce,name=cfg.serverName,n=count,k=cfg.maxPlayers,protocol=RRPacket.Protocol,map=RRPacket.Map,content=RRPacket.Content,version=Wire.Version});
   var m=await link.Receive(time.Token);
   if(m.op!="login"||m.map!=RRPacket.Map||m.content!=RRPacket.Content||m.protocol!=RRPacket.Protocol||cfg.strictVersionCheck&&m.version!=Wire.Version){await Reject(link,"VERSION");return;}
   if(secret!=null&&!Wire.Same(secret,Wire.Password(m.pass??"",salt))){await Reject(link,"PASSWORD");return;}
   using var verifier=ECDsa.Create();
   verifier.ImportSubjectPublicKeyInfo(Convert.FromBase64String(m.key),out _);
   if(verifier.KeySize!=256||!verifier.VerifyData(Wire.Challenge(Wire.Finger(cert),nonce),Convert.FromBase64String(m.proof),HashAlgorithmName.SHA256))return;
   m.key=Convert.ToBase64String(verifier.ExportSubjectPublicKeyInfo());
   var name=Wire.Clean(m.name,20);
   string error;
   lock(gate)error=Admit(link,m,name,out a);
   if(error!=null){await Reject(link,error);return;}
   _=link.Pump();
   double budget=120,last=Now;
   while(!stop&&!a.closed){
    using var timeout=new CancellationTokenSource(16000);
    m=await link.Receive(timeout.Token);
    budget=Min(120,budget+(Now-last)*70);last=Now;
    if(--budget<0||m.op=="bye")break;
    lock(gate){if(!stop&&!a.closed)Handle(a,m);}
   }
  }catch(Exception ex) when(ex is not OutOfMemoryException){if(a==null)Log("handshake "+ex.GetType().Name+" "+ex.InnerException?.GetType().Name);else if(ex is not (EndOfStreamException or IOException))Log("connection closed "+a.p.id+" "+ex.GetType().Name);}
  finally{if(a!=null)lock(gate)if(!a.closed)Leave(a);}
 }
 string Admit(Link link,RRPacket m,string name,out Peer a){
  a=null;
  if(stop||cfg.maxPlayers>0&&peers.Count>=cfg.maxPlayers)return "FULL";
  if(name.Length<3)return "NAME";
  if(cfg.duplicateNames=="reject"&&peers.Values.Any(v=>v.p.name.Equals(name,StringComparison.OrdinalIgnoreCase)))return "DUPLICATE NAME";
  Profile p=store.users.Values.FirstOrDefault(v=>v.key==m.key);
  bool recover=!string.IsNullOrWhiteSpace(m.code);
  if(recover){
   if(p!=null)return "IDENTITY EXISTS";
   string hash=Wire.Hash(m.code.Trim());
   p=store.users.Values.FirstOrDefault(v=>Wire.Same(v.recoveryHash,hash));
   if(p==null)return "RECOVERY";
  }
  bool fresh=p==null;
  if(fresh)p=new(){id=store.users.Keys.DefaultIfEmpty(0).Max()+1};
  if(perms.banned.Contains(p.id)||cfg.whitelist&&!perms.whitelist.Contains(p.id))return "ACCESS";
  if(peers.ContainsKey(p.id))return "ALREADY CONNECTED";
  string code=null;
  if(fresh||recover){
   code=Convert.ToHexString(RandomNumberGenerator.GetBytes(24));p.recoveryHash=Wire.Hash(code);p.key=m.key;
  }
  p.name=name;store.users[p.id]=p;
  if(cfg.economy=="sandbox"){p.garage.owned=4095;p.garage.bank=10000000;}
  a=new Peer{p=p,link=link,initialTime=Now};
  if(probe!=null)link.countBytes=probe.Sent;
  a.car.id=p.id;a.car.name=name;a.car.parked=true;
  peers.Add(p.id,a);
  bool resume=cfg.savePosition&&p.onRoad&&p.hp>0&&Allowed(a,new(p.x,p.z));
  if(!resume)ClearRun(a);
  if(p.home<0||p.home>=world.garages.Length||!Allowed(a,Pos(world.garages[p.home])))p.home=0;
  Persist(a);
  a.Send(new(){op="welcome",id=p.id,code=code,name=cfg.serverName,mask=Mask(a),home=p.home,shared=Local,savePosition=cfg.savePosition,
   clientContacts=!cfg.serverCollisionCheck,contactMask=ContactMask,
   flag=resume,listed=cfg.showPlayers,friends=cfg.friends,admin=CanAdmin(a),garage=Local?null:p.garage,weather=cfg.weather,level=cfg.difficulty,k=cfg.maxPlayers});
  if(resume){a.driving=true;a.car.parked=false;a.car.model=p.car;a.car.paint=p.paint;Jump(a,p.x,p.z,p.yaw,"resume");}
  Log($"join #{p.id} {name}");return null;
 }
 void ClearRun(Peer a){
  a.pendingTouch=false;a.pendingImpulse=default;
  a.p.wear=a.car.wear=null;a.car.burnUntil=0;a.car.speed=a.car.drift=a.car.steering=0;a.car.reverse=a.car.boost=a.car.braking=false;
  a.p.onRoad=false;a.p.cash=0;a.p.hp=a.p.nos=1;a.car.parked=true;a.car.race=0;a.driving=false;a.hold=-1;a.shield=0;
 }
 void Leave(Peer a){
  Cancel(a,false);
  if(!cfg.savePosition||!a.driving||a.p.hp<=0||a.shield>Now)ClearRun(a);
  a.closed=true;peers.Remove(a.p.id);Persist(a);Log($"left #{a.p.id} reason={a.leaveReason}");
 }
 public void Stop(){lock(gate){stop=true;server.Stop();foreach(var p in peers.Values.ToArray()){Leave(p);p.link.Dispose();}}}
 public void Dispose(){Stop();cert.Dispose();store.Dispose();}
}
