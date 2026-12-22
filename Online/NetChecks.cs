using System.Net;
using System.Text.Json;
using System.Numerics;
sealed partial class Host {
 internal void ContactDuringRequest(int id){
  lock(gate){
   var a=peers[id];a.softDue=0;
   ResolveDriver(a,Vector2.UnitX,.15f,.21f,Now);
  }
 }
 internal void ContactWhileCancelling(int id){
  lock(gate){
   var a=peers[id];
   ResolveDriver(a,Vector2.UnitY,2.5f,3f,Now);
  }
 }
 public void Stage(int id,int course){
  lock(gate){
   var a=peers[id];a.shield=0;var q=Point(world.courses[course-1],0)+Vector2.UnitX*((id-1)%2*12);
   Jump(a,q.X,q.Y,0,"test");
  }
 }
 // Set up a trip at the garage without relying on a long manual drive.
 public void StageTrip(int id,int cash,int home=0){
  lock(gate){
   var a=peers[id];var q=world.doors[home];a.shield=0;a.p.hp=.59f;a.p.cash=cash;
   Jump(a,q.x,q.z,0,"test");
  }
 }
 public void FinishFixture(int id){
  lock(gate){
   var a=peers[id];var game=games[a.car.race];var r=world.courses[game.id-1];game.start=Now-.1;
   while(a.car.race!=0){
    var q=Point(r,r.gates[a.gate]);CheckGate(a,q-Vector2.UnitX,q+Vector2.UnitX);
   }
  }
 }
 public bool CheckTurns(){
  // A car passed its target point while 9 m to the side of it. The former
  // radius check kept the car steering back at that point indefinitely.
  foreach(int sign in new[]{1,-1})foreach(int kind in new[]{1,2}){
   RRPath track=new(){x=Enumerable.Range(0,150).Select(i=>15000f+i*4).ToArray(),
    z=Enumerable.Range(0,150).Select(i=>15000f+8*MathF.Sin(i*.08f)).ToArray(),width=7};
   int start=sign>0?20:125;
   var pos=Point(track,start)+new Vector2(10*sign,9*sign);
   var test=new Bot{index=start,sign=sign,road=track,speed=kind==1?19:43,lane=3,offset=3,
    car=new(){kind=kind,id=-99,x=pos.X,z=pos.Y,yaw=90*sign,speed=kind==1?19:43}};
   float previous=test.car.yaw;
   for(int step=0;step<390;step++){
    DriveBot(test,[],1f/60,step/60.0);
    if(MathF.Abs(Turn(test.car.yaw,previous))>2||MathF.Abs(Turn(test.car.yaw,90*sign))>90)return false;
    previous=test.car.yaw;
   }
   if((test.index-start)*sign<22)return false;
  }
  int checkedPaths=0;
  foreach(var path in world.roads){
   int i=path.x.Length/2;
   Vector2 pathDir=Unit(Point(path,i)-Point(path,i-1));
   var b=new Bot{road=path,index=i,lane=3};
   AdvancePath(b,Point(path,i)+pathDir*2+Right(pathDir)*8);
   if(b.index<=i)return false;
   checkedPaths++;
  }
  return checkedPaths==world.roads.Length&&outlets[(world.roads[0],1)].index==1;
 }
 public bool CheckContacts(int id,int kind){
  lock(gate){
   var a=peers[id];a.shield=0;a.car.parked=false;a.driving=true;a.p.hp=a.car.hp=1;
   var obstacle=new Bot{car=new(){kind=kind,id=--serial,x=0,z=0,hp=1,yaw=90},speed=18};
   ai.Add(obstacle);
   a.car.yaw=0;a.car.speed=65;a.heading=Vector2.UnitY;
   var result=SweepDriver(a,new(0,-6),new(0,6));
   bool stopped=result.Y<0&&obstacle.car.z-result.Y>3.1f&&a.car.speed<30&&a.p.hp<1&&obstacle.car.hp<1&&obstacle.slide.Length()>0;
   float hp=a.p.hp;
   a.car.speed=4;
   var second=SweepDriver(a,result,new(0,-2));
   bool solid=obstacle.car.z-second.Y>=3.12f&&a.p.hp==hp;
   bool wasCivil=cfg.civilianCollision,wasBots=cfg.botCollision;
   cfg.civilianCollision=cfg.botCollision=false;
   // A 65 m/s strike can destroy the target. Wrecks have their own
   // switch, independent of the live civilian and racer switches.
   bool wasWreck=cfg.wreckCollision;
   obstacle.car.hp=0;cfg.wreckCollision=true;
   bool wreckOn=SweepDriver(a,new(0,-6),new(0,6)).Y<0;
   cfg.wreckCollision=false;
   bool wreckOff=SweepDriver(a,new(0,-6),new(0,6)).Y==6;
   cfg.wreckCollision=wasWreck;obstacle.car.hp=1;
   bool off=SweepDriver(a,new(0,-6),new(0,6)).Y==6;
   cfg.civilianCollision=wasCivil;cfg.botCollision=wasBots;
   Console.WriteLine($"CONTACT_TEST kind={kind} stopped={stopped} solid={solid} wreckOn={wreckOn} wreckOff={wreckOff} off={off}");
   ai.Remove(obstacle);return stopped&&solid&&off&&wreckOn&&wreckOff;
  }
 }
 // Exercise full steering on actual geometry, including the point where
 // each driver starts with the waypoint already behind its front axle.
 public bool CheckRoadMotion(){
  int loops=0,drives=0;
  foreach(var road in world.roads)foreach(int direction in new[]{1,-1}){
   int mid=road.x.Length/2;
   var tangent=Unit(Point(road,mid)-Point(road,mid-direction));
   var pt=Point(road,mid)+tangent*6+Right(tangent)*(road.width*.55f);
   var bot=new Bot{index=mid,road=road,sign=direction,speed=direction==1?18:36,lane=road.width*.49f,offset=road.width*.49f,
    car=new(){id=--serial,x=pt.X,z=pt.Y,yaw=Yaw(tangent),speed=direction==1?18:36,kind=direction==1?1:2}};
   float[] history=new float[360];float turning=0;
   for(int j=0;j<1200;j++){
    float previous=bot.car.yaw;
    DriveBot(bot,[],1f/60,j/60.0);
    float diff=Turn(bot.car.yaw,previous);
    if(!float.IsFinite(diff)||MathF.Abs(diff)>1.75f)return false;
    turning+=diff-history[j%360];history[j%360]=diff;
    if(MathF.Abs(turning)>355){loops++;break;}
   }
   drives++;
  }
  Console.WriteLine($"ROAD_MOTION drives={drives} seconds=20 loops={loops}");
  return loops==0;
 }
 public void StageCrossing(int id,int kind){
  lock(gate){
   ai.Clear();
   var a=peers[id];a.shield=0;a.p.hp=1;
   Jump(a,-910,0,90,"test");
   ai.Add(new Bot{road=world.roads[1],index=1,speed=14,start=Now+10,
    car=new(){id=--serial,kind=kind,x=-904,z=0,yaw=0,hp=1}});
  }
 }
 // Let the whole queue make its own decisions on a bend. A test with
 // only one active follower cannot catch simultaneous lane changes.
 public bool MixedQueue(bool rolling){
  var track=new RRPath{width=5.2f,x=new float[240],z=new float[240]};
  for(int i=0;i<track.x.Length;i++){
   track.x[i]=15000+12*MathF.Sin(i*.065f);track.z[i]=15000+4*i;
  }
  float home=track.width*.49f;
  for(int i=0;i<=6;i++){
   int index=40-i*(rolling?5:2);
   var f=Unit(Point(track,index+1)-Point(track,index));
   var at=Point(track,index)+Right(f)*home;
   ai.Add(new Bot{index=index+1,road=track,lane=home,offset=home,speed=16,
    car=new RRCar{id=--serial,kind=i%2+1,hp=i==0?0:1,x=at.X,z=at.Y,
     speed=rolling&&i>0?13:0,yaw=Yaw(f)+(i==0?90:0)}});
  }
  var cars=Cars().ToArray();
  int bumps=0,passed=0;
  for(int i=0;i<1800;i++){
   foreach(var b in ai)DriveBot(b,cars,1f/60,i/60.0);
   for(int j=1;j<cars.Length;j++)for(int k=0;k<j;k++){
    if(Vector2.DistanceSquared(Pos(cars[j]),Pos(cars[k]))>26)continue;
    if(Crash(cars[j],cars[k],i/60.0)){
     if(bumps==0){Console.WriteLine($"First contact step={i} a={j} b={k}");PrintField();}
     bumps++;
    }
   }
   passed=ai.Count(b=>b.index>48);
   if(passed==6)break;
  }
  Console.WriteLine($"MIXED_QUEUE rolling={rolling} cleared={passed}/6 contacts={bumps}");
  if(passed<6||bumps>0)PrintField();
  ai.Clear();return passed==6&&bumps==0;
 }
 public bool CheckQueue(int kind,bool opposing,bool race=false){
  RRPath r=new(){x=Enumerable.Repeat(15000f,101).ToArray(),
    z=Enumerable.Range(0,101).Select(i=>15000f+i*4).ToArray(),width=opposing?5:8};
  float home=r.width*.49f;
  var car=new RRCar{kind=kind,id=-100,x=15000+home,z=15020,race=race?7:0};
  var b=new Bot{car=car,index=6,road=r,lane=home,offset=home,speed=kind==1?18:28};
  RRCar[] cars=[car,new(){x=car.x,z=15028,hp=0,yaw=90,kind=2,id=-101},
    new(){x=car.x,z=15036,kind=1,id=-102},new(){x=car.x,z=15044,kind=2,id=-103},
    new(){x=15000-home,z=15124,yaw=180,speed=16,kind=1,id=-104,parked=!opposing}];
  float minClear=100;
  for(int i=0;i<1200;i++){
   if(opposing&&i<150){
    cars[4].z-=16f/60;
    DriveBot(b,cars,1f/60,i/60.0);
    if(car.speed!=0||car.yaw!=0||b.passing||car.z!=15020)throw new Exception($"unsafe oncoming pass i={i} v={car.speed:F3} yaw={car.yaw:F3} passing={b.passing} claim={b.avoid:F3}");
    continue;
   }
   cars[4].parked=true;
   float prev=car.yaw;
   DriveBot(b,cars,1f/60,i/60.0);
   if(MathF.Abs(Turn(car.yaw,prev))>1.46f)throw new Exception("steering jerk");
   for(int k=1;k<=3;k++){
    var other=cars[k];var d=Pos(other)-Pos(car);
    if(MathF.Abs(d.Y)>5)continue;
    float margin=float.MinValue;
    Vector2 f=Dir(car.yaw),g=Dir(other.yaw);
    foreach(var axis in (ReadOnlySpan<Vector2>)[f,g,Right(f),Right(g)]){
     float reach=2.16f*(MathF.Abs(Vector2.Dot(axis,f))+MathF.Abs(Vector2.Dot(axis,g)))+
       .96f*(MathF.Abs(Vector2.Dot(axis,Right(f)))+MathF.Abs(Vector2.Dot(axis,Right(g))));
     margin=MathF.Max(margin,MathF.Abs(Vector2.Dot(d,axis))-reach);
    }
    var A=Specs(car);var B=Specs(other);
    if(BoxesMeet(d,f,A.half,A.width,g,B.half,B.width))throw new Exception($"Physical contact step={i} other={k} kind={kind}");
    minClear=MathF.Min(minClear,margin);
   }
   if(car.z>15085)break;
  }
  Console.WriteLine($"QUEUE kind={kind} race={race} oncoming={opposing} progress={car.z-15020:F1} clearance={minClear:F2} home={car.x-home-15000:F2}");
  if(car.z<=15085){
   Console.WriteLine($"STOP v={car.speed:F2} lane={b.offset:F2} avoid={b.avoid:F2} passing={b.passing} clear={b.clear:F1} limit={b.limit:F2} pending={b.response.checking:F2} sense={b.response.react:F2} age={b.response.stopped:F1} leader={b.response.leader}");
   foreach(var contact in traffic)Console.WriteLine($"BLOCK {contact.car.id} d={contact.ahead:F1} x={contact.side:F2} r={contact.radius:F2}");
   foreach(var x in new[]{-2f,-3.75f,-4f})Console.WriteLine($"PATH {x} {OpenLine(b,x,40,7,8)}");
  }
  return minClear>0&&car.z>15085&&MathF.Abs(car.x-home-15000)<.25f&&!b.passing;
 }
 internal void TestDelay(int course,int seconds){
  lock(gate)rules[world.courses[course-1].title].entryCooldown=seconds;
 }
 internal bool Rollout(int n,Dictionary<int,Vector2> old){
  lock(gate)return old.Count>0&&!games.ContainsKey(n)&&!available.ContainsKey(n)&&
   old.All(k=>ai.Any(b=>b.car.id==k.Key&&b.finishing&&b.course==0&&b.car.race==0&&b.road==world.courses[n-1]));
 }
 public Dictionary<int,Vector2> StartField(int n,bool countdown=false){
  lock(gate){
   var g=games[n];g.close=Now-.01;g.start=countdown?Now+12:g.close;
   AdvanceRaces(Now);
   return ai.Where(b=>b.car.race==n).ToDictionary(b=>b.car.id,b=>Pos(b.car));
  }
 }
 public bool Released(int n,Dictionary<int,Vector2> field){
  lock(gate)return !games.ContainsKey(n)&&!ai.Any(b=>b.course==n||b.car.race==n)&&
   field.All(pair=>ai.Any(b=>b.car.id==pair.Key&&b.start==0&&b.road!=null&&world.roads.Contains(b.road)&&Vector2.Distance(pair.Value,Pos(b.car))>2));
 }
 public void PrintField(){
  lock(gate)foreach(var b in ai)Console.WriteLine($"AI id={b.car.id} pos={Pos(b.car)} speed={b.car.speed} lane={b.lane} goal={b.avoid} limit={b.limit} offset={b.offset} index={b.index}");
 }
 public bool Running(int n){lock(gate)return games.ContainsKey(n);}
}
static partial class NetChecks {
 static void Check(bool ok,string label){if(!ok)throw new Exception("CHECK FAILED "+label);Console.WriteLine("PASS "+label);}
 static async Task<RRPacket> Until(Link link,string kind,Func<RRPacket,bool> filter=null){
  using var end=new CancellationTokenSource(6000);
  while(true){var msg=await link.Receive(end.Token,2097152);if(msg.op==kind&&(filter==null||filter(msg)))return msg;}
 }
 static async Task<(Link link,RRPacket hello)> Join(Host host,Vault vault,int n=0){
  using var end=new CancellationTokenSource(8000);
  var link=await Link.Dial("127.0.0.1",host.Port,end.Token);
  var greet=await link.Receive(end.Token);
  var auth=vault.Sign(link.Pin,greet,new(){name="Pilot"+n});
  if(n==-1)auth.protocol++;
  await link.Write(auth);
  return(link,await link.Receive(end.Token));
 }
 static async Task<RRPacket> Drive(Link a){
  await a.Write(new(){op="drive",home=0,n=0});
  return await Until(a,"jump");
 }
 static async Task CheckBacklog(){
  using var q=new Outbox();
  for(int i=0;i<180;i++){
   if(i==30)q.Offer(new("hit",[],0,false));
   if(i==60)q.Offer(new("jump",[],0,false));
   if(i==99)q.Offer(new("revoke",[],0,false));
   if(!q.Offer(new("frame",[(byte)i],1,false)))throw new Exception("stale frame backlog");
  }
  Check(q.Replaced==179&&(await q.Take()).Op=="hit"&&(await q.Take()).Op=="jump"&&(await q.Take()).Op=="revoke"&&
    (await q.Take()).Bytes.SequenceEqual(new byte[]{179}),"coalesce frame bursts and preserve ordered control messages");
  Check(LocalBridge.Forward("revoke")&&!LocalBridge.Forward("import")&&!LocalBridge.Forward("trust"),"bridge invite revocation and local-only operations");
  var b=new FrameBatch();b.Begin();
  b.Add(new RRCar{id=993,kind=0,hp=0,x=10,z=3,warp=3,name="River"});
  b.Add(new RRCar{id=-77,kind=1,hp=.41f,x=900,z=0});
  var peer=new Peer{p=new(),driving=true};
  foreach(bool flag in new[]{true,false}){
   if(flag)peer.p.friends.Add(993);else peer.p.friends.Clear();
   var data=b.Build(peer,32,2,0,1,false,true);
   var picture=JsonSerializer.Deserialize<RRPacket>(data.Bytes.AsSpan(0,data.Length),Wire.Json);
   data.Release();
   Check(picture.cars.Length==1&&picture.cars[0] is {id:993,hp:0,warp:3}&&picture.cars[0].friend==flag,"frame isolation, wreck HP, interest and friendship "+flag);
  }
 }
 static void RestTraffic(){
  var watcher=new Peer{p=new(),driving=true};
  var b=new FrameBatch();
  var wreck=new RRCar{id=-17,hp=0,kind=2,wear="L3R4",burnUntil=20,x=64,z=85,yaw=45,name="Coast"};
  int bytes=0,rows=0,deltas=0;
  var reader=new WreckReader();
  RRPacket Observe(double t,bool sleeping=true){
   b.Begin();b.Add(wreck,sleeping);
   var data=b.Build(watcher,t,3,0,0,false,false);
   var p=JsonSerializer.Deserialize<RRPacket>(data.Bytes.AsSpan(0,data.Length),Wire.Json);
   rows+=p.cars.Length;bytes+=data.Length;data.Release();
   var change=watcher.bodies.Delta();
   if(change.Bytes!=null){
    var patch=JsonSerializer.Deserialize<RRPacket>(change.Bytes.AsSpan(0,change.Length),Wire.Json);
    rows+=patch.cars.Length;bytes+=change.Length;deltas++;
    if(reader.Deliver(patch))throw new Exception("cache message forwarded");
   }
   if(!reader.Deliver(p))throw new Exception("frame swallowed");
   return p;
  }
  for(int i=0;i<400;i++){
   var f=Observe(i/20d);
   if(f.cars.Length!=1||f.cars[0] is not {id:-17,hp:0,x:64,wear:"L3R4",burnUntil:20})
    throw new Exception("Lost or duplicated resting body");
  }
  Console.WriteLine($"WRECK_STREAM frames=400 rows={rows} bytes={bytes}");
  Check(deltas==2&&rows==2,"send resting wreck by change and survey only");
  wreck.x+=3;wreck.yaw+=23;
  Check(Observe(20,false).cars.Single() is {x:67,yaw:68}&&deltas==3,"same ID wakes on impact");
  Check(Observe(21).cars.Single().x==67&&deltas==4,"settle after second push");
  watcher.car.x=910;
  Check(Observe(22).cars.Length==0&&deltas==5,"sleeping body outside interest");
  watcher.car.x=0;
  Check(Observe(23).cars.Single().burnUntil==20&&deltas==6,"re-enter without restarting fire");
  watcher.driving=false;
  Check(Observe(24).cars.Length==0&&deltas==7,"garage evicts rest cache");
  reader=new WreckReader();watcher=new Peer{p=new(),driving=true};
  Check(Observe(15).cars.Single().burnUntil-15==5&&deltas==8,"new observer sees five seconds of fire");
 }
 static async Task CheckRestart(Options opt){
  using var host=new Host(opt);var running=host.Run();
  var (a,hello)=await Join(host,new(),21);var (b,other)=await Join(host,new(),22);
  using var entrant=a;using var observer=b;
  try{
   Check(hello.clientContacts&&hello.contactMask==RRTouch.All,"contact prediction advertised");
   await Drive(a);await Drive(b);host.Stage(hello.id,1);
   var pos=await Until(a,"jump");
   async Task<RRPacket> Start(int epoch){
    await a.Write(new(){op="create",n=1,epoch=epoch});
    var grid=await Until(a,"jump",p=>p.text=="grid");await Until(a,"grid");
    await Until(b,"invite",p=>p.n==1);
    return grid;
   }
   var first=await Start(pos.epoch);
   await a.Write(new(){op="cancel",epoch=first.epoch});
   var leave=await Until(a,"cancel");
   await Until(b,"revoke",p=>p.n==1);
   Check(leave.sec>0&&!host.Running(1),"empty invitation releases the course and grants retry");
   var second=await Start(first.epoch);
   Check(second.epoch>first.epoch,"immediate retry from original grid without driving back");
   await a.Write(new(){op="cancel",epoch=first.epoch});
   await a.Write(new(){op="ping",seq=331});await Until(a,"pong",p=>p.seq==331);
   Check(host.Running(1),"delayed cancellation cannot close the replacement grid");
   var field=host.StartField(1,true);
   await Until(b,"revoke",p=>p.n==1);
   await a.Write(new(){op="cancel",epoch=second.epoch});
   leave=await Until(a,"cancel");
   Check(field.Count>0&&leave.sec>0&&!host.Running(1),"last human cancels during populated countdown");
   var third=await Start(second.epoch);
   Check(third.epoch>second.epoch,"countdown cancellation also leaves no cooldown");
   var tail=host.StartField(1);
   host.FinishFixture(hello.id);await Until(a,"finish");
   Check(host.Rollout(1,tail),"last human finish releases event while trailing bots keep course");
   host.Stage(hello.id,1);var here=await Until(a,"jump");
   var fourth=await Start(here.epoch);
   Check(fourth.epoch>third.epoch,"fresh defaults allow immediate same-event restart after finish");
   host.TestDelay(1,30);host.StartField(1);
   await a.Write(new(){op="cancel",epoch=fourth.epoch});
   await Until(a,"cancel");
   await a.Write(new(){op="create",n=1,epoch=fourth.epoch});
   var delay=await Until(a,"text");
   Check(delay.text=="EVENT COOLDOWN"&&delay.sec>0&&delay.sec<=30&&!host.Running(1),"live withdrawal retains configured cooldown");
   Console.WriteLine("REENTRY_PASS");
  }finally{host.Stop();await running;}
 }
 public static async Task Run(){
  await CheckBacklog();RestTraffic();
  var folder=Path.Combine(Path.GetTempPath(),"ValdoriaTest-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(folder);Directory.SetCurrentDirectory(folder);
  var opt=new Options{port=0,bind="127.0.0.1",maxPlayers=0,civilians=5,racers=2};
  var vault=new Vault();var vault2=new Vault();
  using(var queues=new Host(new Options{port=0,bind="127.0.0.1",racers=0,civilians=0})){
   queues.CheckVisibleReport();
   bool stopped=queues.MixedQueue(false),moving=queues.MixedQueue(true);
   Check(stopped,"mixed standing queue on a bend");
   Check(moving,"mixed approaching traffic on a bend");
  }
  int first;
  using(var host=new Host(opt)){
   foreach(int kind in new[]{1,2}){
    Check(host.CheckQueue(kind,false),"pass sideways wreck and two stopped vehicles, class "+kind);
    Check(host.CheckQueue(kind,true),"wait for oncoming lane, then pass from rest, class "+kind);
   }
   Check(host.CheckQueue(2,false,true),"race pass from rest");
   Check(host.CheckTurns(),"missed target, both directions, both bot classes and every Valdoria road");
   var running=host.Run();
   var (a,w)=await Join(host,vault);
   using var a0=a;
   first=w.id;
   Check(w.op=="welcome"&&w.shared&&!w.savePosition,"hybrid intro");
   var (dup,d)=await Join(host,vault);dup.Dispose();Check(d.text=="ALREADY CONNECTED","duplicate key refused");
   var (old,v)=await Join(host,new(),-1);old.Dispose();Check(v.text=="VERSION","incompatible protocol");
   var (b,second)=await Join(host,vault2,1);using var b0=b;
   await Drive(a);await Drive(b);host.Stage(first,1);host.Stage(second.id,1);
   var at=await Until(a,"jump");var bt=await Until(b,"jump");
   await a.Write(new(){op="admin",text="stop"});Check((await Until(a,"text")).text=="Denied","unauthorized command");
   await a.Write(new(){op="begin",seq=1,epoch=at.epoch});
   await a.Write(new(){op="end",seq=1,epoch=at.epoch,x=999});
   Check((await Until(a,"reset")).sec>1,"early reset refused");
   await a.Write(new(){op="abort",seq=1,epoch=at.epoch});
   await a.Write(new(){op="end",seq=1,epoch=at.epoch});
   Check((await Until(a,"reset")).cool==0,"release has no cooldown");
   // Emulate a downstream stall. Movement acknowledgements arrive late,
   // so the correct hold ID can refer to the car before a soft touch.
   host.ContactDuringRequest(first);await Until(a,"hit");
   await a.Write(new(){op="begin",seq=2,epoch=at.epoch});
   await a.Write(new(){op="end",seq=2,epoch=at.epoch});
   Check((await Until(a,"reset")).sec>1,"hold starts at server time after in-flight touch");
   await Task.Delay(3170);
   host.ContactDuringRequest(first);await Until(a,"hit");
   await a.Write(new(){op="end",seq=2,epoch=at.epoch,x=999,z=999});
   var reset=await Until(a,"jump");
   Check(reset.text=="reset","late contact does not swallow the matching held reset");
   Check(reset.cool>4&&reset.epoch>at.epoch&&Math.Abs(reset.x-at.x)<10,"server selects road and cooldown");
   await a.Write(new(){op="begin",seq=3,epoch=reset.epoch});
   Check((await Until(a,"reset")).cool>3,"cooldown enforced");
   await a.Write(new(){op="move",seq=5,epoch=reset.epoch,x=5000,z=0,speed=1000,hp=1});
   var correction=await Until(a,"jump");
   Check(correction.x==reset.x&&correction.text=="correction","movement rollback");
   await a.Write(new(){op="create",n=1,epoch=at.epoch});
   await a.Write(new(){op="ping"});await Until(a,"pong");
   Check(!host.Running(1),"creation before reset cannot start a new race");
   host.ContactDuringRequest(first);
   var touched=await Until(a,"hit");
   Check(touched.flag&&touched.epoch>correction.epoch,"pose changed while race request in flight");
   await a.Write(new(){op="create",n=1,epoch=correction.epoch});
   var grid=await Until(a,"jump");await Until(a,"grid");await Until(b,"invite");
   Check(grid.k>0&&grid.k<2000,"grid stripe sent with race placement");
   host.ContactDuringRequest(second.id);var acceptedAt=await Until(b,"hit");
   await b.Write(new(){op="inviteStart",n=1,epoch=bt.epoch});await Task.Delay(3170);
   host.ContactDuringRequest(second.id);await Until(b,"hit");
   await b.Write(new(){op="join",n=1,epoch=acceptedAt.epoch});await Until(b,"grid");
   Check(host.Running(1),"creation, invitation hold and entry survive a soft contact");
   await a.Write(new(){op="cancel",epoch=grid.epoch});await Until(a,"cancel");
   Check(host.Running(1),"rival remains after host cancellation");
   await a.Write(new(){op="create",n=1,epoch=grid.epoch});
   Check((await Until(a,"text")).text=="EVENT BUSY","a human still racing keeps the event reserved");
   host.FinishFixture(second.id);
   var won=await Until(b,"finish");
   Check(won.amount>0&&(won.mask&1)!=0,"race award and immediate map progress");
   b.Dispose();
   host.StageTrip(first,215);var atDoor=await Until(a,"jump");
   await a.Write(new(){op="depot",flag=true,epoch=atDoor.epoch-1});
   await Until(a,"depotDenied");
   await a.Write(new(){op="wreck",epoch=atDoor.epoch-1});
   await a.Write(new(){op="depot",flag=true,epoch=atDoor.epoch});
   var receipt=await Until(a,"garage");
   Check(receipt.flag&&receipt.n==215&&receipt.garage==null,"stale depot explicitly denied, stale wreck rejected, current hybrid deposit followed by disconnect");
   await a.Write(new(){op="drive",n=0,home=0});
   await a.Write(new(){op="ping",seq=501});await Until(a,"pong");
   Check((await Until(a,"frame")).cars.Single(c=>c.id==first).parked,"garage cannot relaunch a road-only session");
   await a.Write(new(){op="bye"});await Task.Delay(250);
   var (again,afterLoss)=await Join(host,vault2,1);
   var fresh=await Drive(again);
   Check(!afterLoss.flag&&(afterLoss.mask&1)!=0&&fresh.amount==0&&fresh.hp==1,"abrupt exit drops trip only and keeps race");
   Check(host.CheckContacts(second.id,1),"civilian swept impact, damage, separation and collision switch");
   Check(host.CheckContacts(second.id,2),"racer swept impact, damage, separation and collision switch");
   host.StageTrip(second.id,131);var wreckZone=await Until(again,"jump");
   await again.Write(new(){op="wreck",epoch=wreckZone.epoch});
   await Until(again,"hit",m=>m.hp==0);
   await again.Write(new(){op="drive",n=0,home=0});
   await again.Write(new(){op="ping",seq=502});await Until(again,"pong");
   Check((await Until(again,"frame")).cars.Single(c=>c.id==second.id).parked,"wreck blocks new drive until reconnect");
   again.Dispose();await Task.Delay(200);
   var many=new List<Link>();
   for(int i=0;i<32;i++){var (peer,hi)=await Join(host,new(),i);if(hi.op!="welcome")throw new Exception("load");many.Add(peer);}
   Check(host.Command("status").Contains("online 32"),"32 concurrent TLS connections");
   foreach(var peer in many)peer.Dispose();
   host.Stop();await running;
  }
  opt.savePosition=true;opt.economy="dedicated";
  using(var host=new Host(opt)){
   var running=host.Run();
   var (a,w)=await Join(host,vault);
   Check(w.id==first&&!w.flag&&!w.shared&&w.garage!=null,"persistent ID and separate garage");
   var j=await Drive(a);host.Stage(first,1);var stage=await Until(a,"jump");
   await a.Write(new(){op="move",epoch=stage.epoch,seq=1,x=stage.x,z=stage.z,hp=.63f,nos=1});
   await Until(a,"frame",x=>x.hp<.7f);
   await a.Write(new(){op="bye"});await Task.Delay(200);a.Dispose();
   var (r,hi)=await Join(host,vault);var spawn=await Until(r,"jump");
   Check(hi.flag&&spawn.text=="resume"&&spawn.hp==.63f,"resume position and damage");
   host.StageTrip(first,410);var atDoor=await Until(r,"jump");
   await r.Write(new(){op="depot",flag=true,epoch=atDoor.epoch});
   var receipt=await Until(r,"garage");
   Check(!receipt.flag&&receipt.garage.bank==410,"dedicated deposit retains connection");
   await r.Write(new(){op="shop",n=0,text="tune",k=0});
   var shop=await Until(r,"shop");Check(shop.garage.bank==60&&shop.garage.tune[0]==1,"dedicated upgrades debit server only");
   r.Dispose();host.Stop();await running;
  }
  opt.economy="hybrid";
  using(var host=new Host(opt)){
   var running=host.Run();var (u,w)=await Join(host,vault);
   await Drive(u);host.StageTrip(w.id,304);await Until(u,"jump");u.Dispose();await Task.Delay(260);
   var (v,w2)=await Join(host,vault);var resumed=await Until(v,"jump");
   Check(w2.flag&&w2.shared&&resumed.hp==.59f&&resumed.amount==304,"hybrid retained trip after reconnect");
   await v.Write(new(){op="depot",epoch=resumed.epoch,flag=true});
   var receipt=await Until(v,"garage");
   Check(!receipt.flag&&receipt.n==304,"hybrid with position enabled stays online");
   v.Dispose();host.Stop();await running;
  }
  opt.savePosition=false;
  using(var host=new Host(opt)){
   var running=host.Run();var (u,w)=await Join(host,vault);
   await Drive(u);
   for(int kind=1;kind<=2;kind++){
    host.StageCrossing(w.id,kind);var spawn=await Until(u,"jump");
    await Task.Delay(260);
    await u.Write(new(){op="move",epoch=spawn.epoch,seq=kind,x=-898,z=0,hp=1,yaw=90,speed=43});
    var impact=await Until(u,"hit",m=>m.flag);
    var state=await Until(u,"frame",m=>m.cars.Any(c=>c.id==w.id&&c.hp<1));
    var driver=state.cars.Single(c=>c.id==w.id);
    var bot=state.cars.Single(c=>c.kind==kind);
    Check(impact.after!=null&&MathF.Abs(impact.after.x-(43-impact.impulse))<.01f&&MathF.Abs(impact.after.z)<.01f,
      "server reports resolved speed, not another relative kick "+kind);
    Check(bot.x-driver.x>=3.12f&&MathF.Abs(driver.x-impact.contactX)<.01f&&bot.hp<1&&impact.epoch>spawn.epoch&&impact.impulse>25&&impact.hp<1,
      "network correction and impulse from bot class "+kind);
   }
   host.StageTrip(w.id,45);
   var atDoor=await Until(u,"jump");
   await u.Write(new(){op="depot",epoch=atDoor.epoch,flag=false});
   var receipt=await Until(u,"garage");
   Check(receipt.flag&&receipt.n==0,"non-deposit return exits hybrid without saving position");
   u.Dispose();host.Stop();await running;
  }
  opt.racers=opt.civilians=0;
  opt.serverCollisionCheck=true;
  using(var strict=new Host(opt)){
   var serving=strict.Run();
   try{
    var (d,session)=await Join(strict,new(),5);using var driver=d;
    Check(!session.clientContacts,"strict server contact mode advertised");
    await Drive(d);strict.StageCrossing(session.id,1);var at=await Until(d,"jump");
    await Task.Delay(260);
    await d.Write(new(){op="touch",n=-3,epoch=at.epoch,seq=1,x=-898,z=0,hp=1,yaw=90,speed=43});
    await d.Write(new(){op="ping",seq=95});await Until(d,"pong",p=>p.seq==95);
    var current=await Until(d,"frame");
    Check(current.cars.Single(c=>c.id==session.id).hp==1,"strict server ignores client touch");
    await d.Write(new(){op="move",epoch=at.epoch,seq=2,x=-898,z=0,hp=1,yaw=90,speed=43});
    Check((await Until(d,"hit",p=>p.flag)).hp<1,"strict server retains original contact sweep");
   }finally{strict.Stop();await serving;}
  }
  opt.serverCollisionCheck=false;
  await CheckRestart(opt);
  foreach(bool started in new[]{false,true}){
   using var host=new Host(opt);var running=host.Run();
   var (driver,login)=await Join(host,new(),7);var (watcher,watch)=await Join(host,new(),8);
   using var observer=watcher;using var entrant=driver;
   await Drive(driver);await Drive(watcher);host.Stage(login.id,1);
   var here=await Until(driver,"jump");await driver.Write(new(){op="create",n=1,epoch=here.epoch});
   var grid=await Until(driver,"jump");await Until(driver,"grid");await Until(watcher,"invite");
   Dictionary<int,Vector2> field=started?host.StartField(1):[];
   if(started){Check(field.Count>0,"grid populated");driver.Dispose();}
   else{
    await driver.Write(new(){op="cancel",epoch=here.epoch});
    await driver.Write(new(){op="ping",seq=77});
    await Until(driver,"pong",m=>m.seq==77);
    Check(host.ActiveMatch(1),"pre-grid command cannot cancel a new race");
    host.ContactWhileCancelling(login.id);
    var touch=await Until(driver,"hit");
    Check(touch.epoch>grid.epoch,"intervening impact invalidates old position");
    await driver.Write(new(){op="cancel",epoch=grid.epoch});
    await Until(driver,"cancel");
    Check(!host.ActiveMatch(1),"withdrawal in flight survives impact");
   }
   await Until(watcher,"revoke",m=>m.n==1);
   // Staggered rows can wait for the car ahead before pulling out.
   for(int k=0;k<55&&!host.Released(1,field);k++)await Task.Delay(100);
   var frame=await Until(watcher,"frame",m=>m.stamp>0);
   if(!host.Released(1,field))host.PrintField();
   Check(host.Released(1,field),started?"last disconnect releases live field to streets":"last cancellation before grid cancels invitations without spawning");
   host.Stop();await running;
  }
  using(var test=new Host(opt))Check(test.CheckRoadMotion(),"20s per direction on every road without circling");
  string log=File.ReadAllText("logs/server.log");
  Check(log.Contains("contact #")&&log.Contains("wreck #")&&log.Contains("depot #")&&log.Contains("race finish"),"server session and impact log");
  await TestSharedObjects();
  Console.WriteLine("NET_TEST_PASS");
 }
}
