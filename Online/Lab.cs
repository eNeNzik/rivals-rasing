using System.Diagnostics;
using System.Collections.Concurrent;
using V=System.Numerics.Vector2;
using static System.MathF;

sealed partial class Host {
 public void PrepareLab(int seed){
  lock(gate){
   SeedTraffic(seed);AuditFrames();probe=new();
   // Shorter pre-grid wait, the same three-second hold and countdown.
   foreach(var ruleset in rules.Values){
    ruleset.invitationTime=6;ruleset.startCountdown=3;ruleset.entryCooldown=3;
   }
  }
 }
 public void ResetTestField(int id){
  lock(gate){
   var a=peers[id];
   if(a.car.race!=0)Cancel(a,true);
   a.p.mask=3;a.driving=true;a.shield=0;a.car.parked=false;
   a.car.hp=a.p.hp=a.p.nos=1;a.car.wear=a.p.wear=null;
   a.car.model=a.p.car=0;a.p.home=0;
  }
 }
 public void StageLane(int id,float x,float y,float yaw=90,float hp=1){
  lock(gate){
   var a=peers[id];
   a.shield=0;a.car.hp=a.p.hp=hp;
   Jump(a,x,y,yaw,"test");
  }
 }
 public void FaceOff(int a,int b){
  lock(gate){
   for(int i=0;i<40;i++){
    V p=new(-920+i*34,-3.1f),q=p+V.UnitX*28;
    if(Cars().Any(c=>c.id!=a&&c.id!=b&&V.DistanceSquared(Pos(c),p+14*V.UnitX)<25*25))continue;
    StageLane(a,p.X,p.Y);StageLane(b,q.X,q.Y,-90);return;
   }
   throw new Exception("No clear lane for head-on fixture");
  }
 }
 public int StagePump(int id,int k){
  lock(gate){
   var o=world.pumps[k%world.pumps.Length];V p=Pos(o)-Dir(o.yaw)*7;
   StageLane(id,p.X,p.Y,o.yaw,.36f);
   return o.id;
  }
 }
 public void LoadQueues(int observer,int n){
  lock(gate){
   // Rotate the fixture site. These are the same objects as normal play,
   // and the live cars outside the test lanes keep their routes.
   var road=world.roads[1];var street=streets[road];
   float s=165+(n%4)*165;
   var q=street.At(s,1,out V f,out _)+Right(f)*road.width*.49f;
   StageLane(observer,q.X,q.Y,Yaw(f));
   int j=0;
   foreach(var b in ai){
    if(b.car.race!=0||b.car.hp<=0||b.course!=0||b.car.kind==3)continue;
    float from=s-9-10*j;
    var p=street.At(from,1,out f,out _)+Right(f)*road.width*.49f;
    if(SolidCar(p,f,Specs(b.car))||Cars().Any(other=>other!=b.car&&V.DistanceSquared(p,Pos(other))<36))continue;
    b.car.warp++;Place(b.car,p);b.car.yaw=Yaw(f);b.car.speed=0;b.slide=V.Zero;
    b.sign=1;b.road=road;b.index=street.Segment(from,1);b.lane=b.offset=road.width*.49f;
    b.trip.road=null;b.approach.Reset(-1);
    b.passing=false;b.planIn=b.laneAngle=b.backUp=0;b.response.reservation.Release();
    if(++j==5)break;
   }
  }
 }
 public string GridStatus(int id){
  lock(gate){
   var a=peers[id];var c=a.car;
   return FormattableString.Invariant($"#{id} race={c.race} epoch={a.epoch} speed={c.speed:F2} hp={c.hp:F2} parked={c.parked} pose={c.x:F2},{c.z:F2}");
  }
 }
 public bool ActiveMatch(int id){lock(gate)return games.ContainsKey(id);}
 public bool InWorld(int id){lock(gate)return peers.ContainsKey(id);}
 public int BurnCount(){lock(gate)return ai.Count(b=>b.car.kind==3&&b.car.hp<=0)+StoredCars().Count(c=>c.kind==3);}
}

// No argument accepts an address. All clients and the isolated host share
// loopback and a fresh temporary profile. The impairment layer models TCP
// head-of-line delivery after authenticated reads, not kernel packet loss.
static partial class NetChecks {
 sealed class Pilot:IDisposable {
  public readonly Vault identity=new();
  public readonly int index;
  public int id,epoch,seq,frames,packets,deposits,hit,repaired,invites,grids,corrected,resets;
  public double last,stamp,highLag;
  public float x,z,yaw,hp=1;
  public int race,formationFrames,starts;
  public bool parked;
  public long batches;
  public string jump="",lastNotice="";
  public readonly Dictionary<int,int> parts=new();
  public readonly HashSet<int> inbound=new();
  public readonly List<string> events=new();
  readonly ConcurrentQueue<(RRPacket msg,double due)> mail=new();
  readonly Host host;
  readonly Stopwatch timer;
  readonly int delay,jitter,loss;
  readonly Random random;
  Link wire;
  Task listener;
  CancellationTokenSource stop;
  double due;
  public Pilot(int index,Host host,Stopwatch timer,int seed){
   this.index=index;this.host=host;this.timer=timer;random=new Random(seed+index*41);
   delay=index switch{3=>25,4=>75,5=>250,_=>0};
   jitter=index switch{3=>35,4=>90,5=>150,_=>0};
   loss=index switch{3=>1,4=>5,5=>10,_=>0};
  }
  public async Task Open(){
   (wire,var welcome)=await Join(host,identity,index);
   if(welcome.op!="welcome"||id!=0&&welcome.id!=id)throw new Exception("Loopback login/rejoin");
   id=welcome.id;stop=new();due=0;last=timer.Elapsed.TotalSeconds;
   listener=Watch(stop.Token);
   if(!welcome.flag)await Send("drive");
  }
  async Task Watch(CancellationToken token){
   try{
    while(!token.IsCancellationRequested){
     var packet=await wire.Receive(token,2097152);
     double time=timer.Elapsed.TotalSeconds;
     double delivery=time+(delay+random.Next(jitter+1))*.001;
     if(loss>0&&random.Next(100)<loss)delivery+=Max(.08f,delay*.002f);
     // Apply the five-second network stall after the late peer has
     // reconnected. A reconnect clears the old socket's receive queue.
     if(index==5&&time%45>12+RRGrid.Duration&&time%45<17+RRGrid.Duration)
      delivery=MaxTime(delivery,time-time%45+17+RRGrid.Duration);
     if(index==4&&time%45>22&&time%45<22.5)delivery=MaxTime(delivery,time-time%45+22.5);
     due=MaxTime(due,delivery);
     if(mail.Count>800)throw new Exception("Lab consumer backlog");
     mail.Enqueue((packet,due));
    }
   }catch(OperationCanceledException)when(token.IsCancellationRequested){}
   catch(Exception e)when(token.IsCancellationRequested&&e is IOException or ObjectDisposedException){}
  }
  static double MaxTime(double a,double b)=>a>b?a:b;
  public void Poll(){
   if(listener.IsFaulted)throw listener.Exception;
   int count=0;
   double now=timer.Elapsed.TotalSeconds;
   while(mail.TryPeek(out var first)&&first.due<=now&&mail.TryDequeue(out var item)){
    packets++;last=now;
    var m=item.msg;
    if(m.op=="frame"){
     if(m.stamp<=stamp)throw new Exception("Reordered frame");
     stamp=m.stamp;frames++;count++;
     host.VerifyView(id,m);
     var own=m.cars.First(c=>c.id==id);
     if(own.parked)parked=true;
     if(own.protectedGrid&&own.race>0){
      x=own.x;z=own.z;yaw=own.yaw;
      if(own.speed>1)formationFrames++;
     }
     hp=m.hp;
    }else if(m.op=="prop"){
     foreach(var body in m.props){
      if(parts.GetValueOrDefault(body.id)>body.revision||!float.IsFinite(body.x+body.z+body.yaw+body.vx+body.vz))
       throw new Exception("Regressing or nonfinite prop "+body.id);
      parts[body.id]=body.revision;
     }
    }else if(m.op=="jump"){
     x=m.x;z=m.z;yaw=m.yaw;epoch=m.epoch;hp=m.hp;race=m.race;
     jump=m.text;parked=false;
     if(jump=="correction")corrected++;
     if(jump=="reset")resets++;
    }else if(m.op=="hit"){
     hit++;hp=m.hp;
     if(m.flag){x=m.contactX;z=m.contactZ;epoch=m.epoch;}
    }else if(m.op=="repaired"){repaired++;hp=m.hp;epoch=m.epoch;}
    else if(m.op=="garage"){parked=true;deposits++;}
    else if(m.op=="invite"){invites++;inbound.Add(m.n);}
    else if(m.op=="race"&&m.sec>=0&&race==m.n)starts++;
    else if(m.op=="revoke")inbound.Remove(m.n);
    else if(m.op=="grid"){race=m.n;grids++;inbound.Clear();}
    else if(m.op is "finish" or "cancel")race=0;
    else if(m.op=="text"){lastNotice=m.text;if(events.Count<25)events.Add(m.text);}
    else if(m.op=="error")throw new Exception("Server rejected test action "+m.text);
   }
   if(count>1)batches++;
   highLag=Math.Max(highLag,now-last);
   if(now-last>8)throw new Exception("Unexplained silence client "+index);
  }
  public Task Send(string op,int n=0,bool flag=false,string text=null,int hold=0){
   int m=hold>0?hold:++seq;
   return wire.Write(new(){op=op,epoch=epoch,seq=m,n=n,flag=flag,text=text});
  }
  public async Task Move(float metres,float speed,float turn=0,bool boost=false){
   if(parked||hp<=0)return;
   yaw+=turn;float rad=yaw*PI/180;
   x+=Sin(rad)*metres;z+=Cos(rad)*metres;
   await wire.Write(new(){op="move",epoch=epoch,seq=++seq,x=x,z=z,yaw=yaw,
    hp=hp,speed=speed,reverse=metres<0,steering=Math.Clamp(turn*5,-38,38),boost=boost,nos=.8f,flag=true});
  }
  public async Task Close(){
   stop.Cancel();await listener;
   wire.Dispose();stop.Dispose();stop=null;
   mail.Clear();inbound.Clear();
   for(int i=0;i<80&&host.InWorld(id);i++)await Task.Delay(15);
   if(host.InWorld(id))throw new Exception("Stuck after peer left");
   parked=true;race=0;
  }
  public void Dispose(){stop?.Cancel();wire?.Dispose();stop?.Dispose();}
 }
 public static async Task Lab(string[] args){
  Sandbox("Sessions");
  bool soak=args[0]=="--soak";
  int seconds=Argument(args,"--seconds",soak?3600:47,45,43200);
  int seed=Argument(args,"--seed",93473,0,int.MaxValue-2000);
  int tick=Argument(args,"--tick",30,10,90);
  int civil=Argument(args,"--civil",100,0,int.MaxValue),racers=Argument(args,"--racers",40,0,int.MaxValue);
  using var host=new Host(new Options{bind="127.0.0.1",port=0,maxPlayers=10,civilians=civil,racers=racers,damageFree=true,
   economy="dedicated",tickRate=tick,autosaveSeconds=17,backupMinutes=10});
  host.PrepareLab(seed);
  var run=host.Run();
  var timer=Stopwatch.StartNew();
  var pilots=Enumerable.Range(0,6).Select(n=>new Pilot(n,host,timer,seed)).ToArray();
  var a=pilots[0];var b=pilots[1];var c=pilots[2];var d=pilots[3];var watcher=pilots[4];var late=pilots[5];
  int cycles=0,linked=0,lateJoins=0,withdrawals=0,collisionLeaves=0,hold=0,missed=0;
  double nextReport=60;int hourFrames=0;
  try{
   foreach(var k in pilots)await k.Open();
   var rng=new Random(seed);
   await Task.Delay(400);
   double start=timer.Elapsed.TotalSeconds;
   host.BeginMeasurement();
   using var total=new Usage();
   int phase=-1,previousCycle=-1;
   int pump=0,frontHits=0;double last=start,ping=0;
   bool knocked=false;
   int tickSend=0;
   while(timer.Elapsed.TotalSeconds-start<seconds){
    if(run.IsCompleted){await run;throw new Exception("Host stopped");}
    foreach(var k in pilots)k.Poll();
    double time=timer.Elapsed.TotalSeconds-start;
    double span=Math.Clamp(time+start-last,0,.11);last=time+start;
    int cycle=(int)(time/45);double wall=time-cycle*45;
    // Preserve the 45 s session, including a late join during a live race.
    // Run the invitation, physical pull-up and countdown on the real clock.
    // Spend the time on joining instead of the long final cruise.
    double sec=wall-Math.Clamp(wall-8,0,RRGrid.Duration);
    if(cycle!=previousCycle){
     if(previousCycle>=0)cycles++;
     if(seconds-time<44&&previousCycle>=0){phase=99;previousCycle=cycle;continue;}
     previousCycle=cycle;phase=-1;
    }
    bool At(int key,double at){
     if(phase>=key||sec<at)return false;
     phase=key;return true;
    }
    if(time>=ping){
     foreach(var k in pilots)await k.Send("ping",k.index*22);
     ping=time+2.3;
    }
    if(At(0,.05)){
     foreach(var k in pilots){host.ResetTestField(k.id);k.lastNotice="";}
     host.Stage(a.id,1);host.Stage(b.id,1);host.Stage(c.id,2);host.Stage(d.id,2);
     if(cycle==0)host.LoadQueues(watcher.id,cycle);
     else host.StageLane(watcher.id,-820+(cycle%3)*80,-3.5f);
     host.StageLane(late.id,-725,18);
     knocked=false;
    }
    if(At(1,.6)){await a.Send("create",1);await c.Send("create",2);}
    if(At(2,1.55)){
     if(!b.inbound.Contains(1)||!d.inbound.Contains(2)){
      foreach(var k in pilots.Take(4))
       Console.WriteLine($"INVITE_DIAGNOSTIC cycle={cycle} {host.GridStatus(k.id)} received={k.epoch} invites={string.Join(",",k.inbound)} message={k.lastNotice}");
      throw new Exception("Invitation was not delivered");
     }
     await b.Send("inviteStart",1);await d.Send("inviteStart",2);
    }
    if(At(3,5.15)){await b.Send("join",1);await d.Send("join",2);}
    if(At(4,7.35)){
     if(a.race!=1||b.race!=1||c.race!=2||d.race!=2||!host.ActiveMatch(1)||!host.ActiveMatch(2))
      throw new Exception($"Parallel race grids {a.race}/{b.race} {c.race}/{d.race}");
     linked++;
    }
    if(sec>9.73&&sec<11.2){
     float v=Min(16,(float)(sec-9.73)*9);
     for(int i=0;i<4;i++)await pilots[i].Move((float)span*v,v);
    }
    if(At(5,10.45)){
     await late.Close();await late.Open();lateJoins++;
    }
    if(At(6,11.42)){await a.Send("cancel");await c.Send("cancel");}
    if(At(7,12.24)){
     if(!host.ActiveMatch(1)||!host.ActiveMatch(2))throw new Exception("Owner leaving ended a populated race");
     await b.Send("cancel");await d.Send("cancel");
    }
    if(At(8,13.26)){
     if(host.ActiveMatch(1)||host.ActiveMatch(2))throw new Exception("Leftover grid after withdrawal");
     withdrawals+=2;
     host.ResetTestField(a.id);host.ResetTestField(b.id);
     host.FaceOff(a.id,b.id);
     frontHits=a.hit+b.hit;
    }
    if(phase==8&&sec>13.6&&sec<15.55&&a.hit+b.hit==frontHits){
     float speed=12+(float)(sec-13.6)*5;
     await a.Move((float)span*speed,speed);
     await b.Move((float)span*speed,speed);
    }
    if(At(9,a.hit+b.hit>frontHits?13.62:15.62)){
     if(a.hit+b.hit>frontHits)collisionLeaves++;else missed++;
     await b.Close();await b.Open();
     host.ResetTestField(c.id);pump=host.StagePump(c.id,cycle);
    }
    if(sec>16.05&&sec<17.8)await c.Move((float)span*8,8);
    if(At(10,18.12)){
     host.ResetTestField(a.id);host.StageLane(a.id,-930,-18);
     host.ResetTestField(d.id);host.StageTrip(d.id,112+rng.Next(90));
    }
    if(At(11,18.55)){
     hold=++a.seq;await a.Send("begin",hold:hold);await d.Send("depot",flag:true);
    }
    if(At(12,21.9))await a.Send("end",hold:hold);
    if(At(13,23.2)){
     await d.Send("drive");
     host.ResetTestField(b.id);host.ResetTestField(watcher.id);
     if(cycle==0){host.StagePole(b.id,watcher.id);knocked=true;}
     else{
      host.StageLane(b.id,-960,-3.2f);
      host.StageLane(watcher.id,-885,-3.2f);
     }
    }
    if(sec>23.63&&sec<25.12)await b.Move((float)span*18,18);
    if(At(14,26.35)){
     host.ResetTestField(c.id);host.StageLane(c.id,-980+cycle%10*49,28,15);
    }
    if(At(15,27.58)&&cycle%4==0)await c.Send("wreck");
    if(At(16,29.2)){
     if(cycle%4==0)await c.Send("drive");
     host.ResetTestField(a.id);host.ResetTestField(b.id);
     host.StageLane(a.id,-940,-3.24f);
     host.StageLane(b.id,-720,3.18f,-90);
    }
    if(sec>29.75&&wall<40.45){
     double spanA=sec-29.75;
     float u=spanA<6?Min(32,7*(float)spanA):Max(-7,32-12*(float)(spanA-6));
     await a.Move((float)span*u,Abs(u),.22f*Sin((float)spanA*3),spanA>3&&spanA<4);
     await b.Move((float)span*14,14);
    }
    if(At(17,41.75-RRGrid.Duration)){
     host.InspectQueues(cycle);
     int incoming=pilots.Sum(k=>k.frames)-hourFrames;hourFrames+=incoming;
     Metric("session",new{seed,cycle,linked,pump,knocked,withdrawals,collisionLeaves,lateJoins,missed,incoming,seconds=time});
    }
    if(time>=nextReport){
     Metric("minute",new{seed,time,status=host.Progress(),server=host.ReadMeasurement(),process=total.Snapshot()});
     host.BeginMeasurement();nextReport+=60;
    }
    tickSend++;
    await Task.Delay(32);
   }
   foreach(var p in pilots)p.Poll();
   Metric("lab",new{seed,tick,elapsed=timer.Elapsed.TotalSeconds-start,cycles=linked,lateJoins,collisionLeaves,withdrawals,missed,tickSend,
    world=host.Progress(),stats=host.ReadMeasurement(),usage=total.Snapshot(),
    pilots=pilots.Select(k=>new{k.index,k.frames,k.batches,k.highLag,k.repaired,k.deposits,k.invites,k.grids,k.starts,k.formationFrames,k.resets,k.hit,k.corrected,parts=k.parts.Count})});
   Check(pilots.Take(4).All(p=>p.starts>0)&&pilots.Take(4).Sum(p=>p.formationFrames)>0,"formation seen and both races started");
   Check(linked>=1&&lateJoins>=linked&&withdrawals==2*linked,"simultaneous races, join in progress and withdrawal");
   Check(c.repaired>0&&d.deposits>0&&a.resets>0,"server repair deposit and held respawn");
   Check(pilots.All(k=>k.frames>=seconds*5)&&late.batches>0&&late.highLag>3.7,"all clients decode; delayed batch drained");
   Check(collisionLeaves>0&&pilots.Sum(k=>k.hit)>0&&host.BurnCount()>0,"collision disconnect, persistent wreck");
   Check(watcher.parts.Count>0,"observer received obstacle changes");
   Console.WriteLine(soak?"SOAK_PASS":"LAB_PASS");
  }finally{
   foreach(var p in pilots)p.Dispose();
   host.Stop();await run;
  }
 }
}
