using V=System.Numerics.Vector2;
using static System.Math;
sealed partial class Host{
 internal RRPath[] Calendar=>world.courses;
 // A full four-car race with normal collision, wear, overtaking and
 // the ordinary "release into traffic" code after the timing line.
 bool traceField;
 void TraceDamage(RRCar c,string source,float closing,float remaining,int other=0){
  if(!traceField||c.race<=0||c.kind!=2)return;
  Console.WriteLine(FormattableString.Invariant($"FIELD_HIT course={c.race} id={c.id} source={source} other={other} model={c.model} x={c.x:F2} z={c.z:F2} yaw={c.yaw:F1} v={c.speed:F1} relative={closing:F1} hp={remaining:F3}"));
 }
 public void FieldRaces(int level,int tick,int initial,int last,int seed,bool trace){
  traceField=trace;
  int complete=0,misses=0,wrecks=0,delayed=0,released=0,events=0;
  for(int i=initial;i<=Min(last,world.courses.Length);i++){
   ai.Clear();games.Clear();impacts.Clear();peers.Clear();stored.Clear();storedCount=0;
   var path=world.courses[i-1];var guide=streets[path];
   var watch=peers[47]=new Peer{p=new(){id=47},driving=true,car=new(){id=47}};
   Place(watch.car,Point(path,0)+new V(-220,375));
   var game=games[i]=new(){id=i,sealedGrid=true,rules=new(){botDifficulty=level,allowNitro=true}};
   int[] next={1,1,1,1};
   for(int j=0;j<4;j++){
    var (p,yaw)=Grid(path,j+2);
    var car=new RRCar{race=i,id=--serial,kind=2,model=(i+j+seed)%world.racers.Length,x=p.X,z=p.Y,yaw=yaw};
    var lane=j%2==0?2.2f:-2.2f;
    ai.Add(new Bot{road=path,course=i,origin=i,index=guide.Segment(GridMetres(path,j+2),1),lane=lane,offset=lane,
     speed=TrafficPhysics.RacePace(level,j,48),car=car});
   }
   var pack=ai.ToArray();
   bool[] crossed=new bool[4];
   int[] nearest=new int[4];
   float[] approaching={9999,9999,9999,9999};
   V[] prior=new V[4];
   double endTime=path.deadline>0?path.deadline:Max(190,guide.length/14);
   int upper=(int)Ceiling(endTime*tick),step=0;
   for(int frame=1;frame<=upper;frame++){
    step=frame;
    for(int k=0;k<4;k++)prior[k]=Pos(pack[k].car);
    Tick(1f/tick,frame/(double)tick);
    for(int k=0;k<4;k++){
     var b=pack[k];
     V at=Pos(b.car);
     if(!float.IsFinite(at.X+at.Y+b.car.speed+b.car.hp))throw new Exception("Invalid car movement");
     if(next[k]<path.gates.Length&&!crossed[k]){
      int gate=path.gates[next[k]];
      V q=Point(path,gate),d=at-prior[k];
      float diff=V.Distance(q,prior[k]+d*Clamp(V.Dot(q-prior[k],d)/Max(.0001f,d.LengthSquared()),0,1));
      if(diff<approaching[k])approaching[k]=diff;
      if(diff<path.Breadth(gate)+1.35f){next[k]++;approaching[k]=9999;}
      else if(b.index>gate+6&&nearest[k]==0&&b.car.race==i){
       nearest[k]=gate;
       Console.WriteLine(FormattableString.Invariant($"RING course={i} leg={k} gate={next[k]} diff={approaching[k]:F2} width={path.Breadth(gate):F2} goal={b.avoid:F2} x={at.X:F2} z={at.Y:F2} side={b.offset:F2} v={b.car.speed:F1} passing={b.passing} hp={b.car.hp:F2}"));
      }
     }
     if(!crossed[k]&&b.car.hp>0&&b.car.race==0&&b.trip.road?.id>=0&&V.Distance(at,Point(path,path.gates[^1]))<12)crossed[k]=true;
    }
    if(!pack.Any(b=>b.car.hp>0&&b.car.race==i))break;
   }
   int made=0;
   for(int k=0;k<4;k++){
    var b=pack[k];var c=b.car;
    if(crossed[k]&&next[k]==path.gates.Length&&b.checkpoint==next[k]){made++;complete++;continue;}
    if(c.hp<=0)wrecks++;
    else if(crossed[k])misses++;
    else delayed++;
    Console.WriteLine(FormattableString.Invariant($"FIELD_TRACE course={i} difficulty={level} slot={k} gate={next[k]}/{path.gates.Length-1} hp={c.hp:F2} pos={Pos(c)} index={b.index} wanted={b.limit} speed={c.speed:F1} id={c.id} yaw={c.yaw:F1} side={b.offset:F2} aim={(b.passing?b.avoid:b.lane):F2} stopped={b.response.stopped:F1} block={b.response.leader} attempts={b.response.attempts} time={step/(double)tick:F1} crossed={crossed[k]}"));
   }
   if(pack.Count(b=>b.checkpoint>=path.gates.Length&&b.car.race==0)!=game.finished)
    throw new Exception("Finish count differs from ordered checkpoints");
   peers.Remove(47);events++;if(made>0)released++;
   Console.WriteLine(FormattableString.Invariant($"FIELD n={i} complete={made}/4 rankCount={game.finished} time={step/(double)tick:F1} name={path.title}"));
  }
  traceField=false;
  NetChecks.Metric("field",new{seed,level,tick,events,released,complete,wrecks,misses,delayed});
  if(released<events||misses>0||delayed>0)throw new Exception("Unfinished field runs");
 }
}
sealed partial class Host {
 internal void ExpireTrial(int driver,bool withPacket){
  lock(gate){
   var a=peers[driver];var g=games[a.car.race];var path=world.courses[g.id-1];
   if(path.deadline<=0)throw new Exception("Expected timed course");
   g.sealedGrid=true;g.close=Now-300;g.start=Now-path.deadline-1;
   if(withPacket){
    a.gate=path.gates.Length-1;
    var pt=Point(path,path.gates[^1]);
    CheckGate(a,pt-new V(1,0),pt+new V(1,0));
   }else AdvanceRaces(Now);
   if(a.p.cash!=0||Mask(a)!=1||a.car.race!=0||games.ContainsKey(g.id))throw new Exception("Expired award");
  }
 }
}
static partial class NetChecks{
 static async Task DeadlineTest(bool packet){
  Sandbox(packet?"ExpiredGate":"ExpiredTick");
  using var host=new Host(new Options{bind="127.0.0.1",port=0,civilians=0,racers=0});
  var running=host.Run();
  try{
   var (link,w)=await Join(host,new Vault());
   using var driver=link;
   await Drive(driver);host.DepotProgress(w.id,1);host.Stage(w.id,3);
   var jump=await Until(driver,"jump");
   await driver.Write(new(){op="create",n=3,epoch=jump.epoch});
   await Until(driver,"grid");
   host.ExpireTrial(w.id,packet);
   var ended=await Until(driver,"cancel");
   Check(ended.n==3&&ended.flag&&ended.amount==0,"trial timeout at "+(packet?"late crossing":"tick"));
  }finally{host.Stop();await running;}
 }
 public static async Task ProgressTest(){
  await CheckRegionalGarages();
  await DeadlineTest(false);await DeadlineTest(true);
  foreach(bool shared in new[]{false,true}){
   Sandbox(shared?"TeamCalendar":"SoloCalendar");
   var opt=new Options{bind="127.0.0.1",port=0,racers=0,civilians=0,sharedMap=shared};
   var vault=new Vault();long total=0;int count=0;
   using(var host=new Host(opt)){
    var running=host.Run();
    try{
     var (link,welcome)=await Join(host,vault);
     using var owner=link;
     var jump=await Drive(owner);
     foreach(var path in host.Calendar){
      if((total&path.need)!=path.need)throw new Exception("Unreachable race "+path.title);
      int id=++count;
      host.Stage(welcome.id,id);
      jump=await Until(owner,"jump");
      await owner.Write(new(){op="create",n=id,epoch=jump.epoch});
      var grid=await Until(owner,"grid");
      if(grid.n!=id)throw new Exception("Race ID");
      // Only the persistence test feeds synthetic checkpoint crossings.
      // CourseChecks and CampaignChecks drive the entire route.
      host.FinishFixture(welcome.id);
      var won=await Until(owner,"finish");
      total|=1L<<(id-1);
      if(won.n!=id||won.mask!=total||won.amount!=path.prize)throw new Exception("Receipt "+path.title);
     }
     await Until(owner,"frame",m=>m.mask==total);
     await owner.Write(new(){op="bye"});await Task.Delay(95);
    }finally{host.Stop();await running;}
   }
   using var fresh=new Host(opt);
   var loop=fresh.Run();
   try{
    var (again,w)=await Join(fresh,vault);using var conn=again;
    var (visitor,x)=await Join(fresh,new Vault(),1);using var peer=visitor;
    Check(w.mask==total&&x.mask==(shared?total:0)&&count>=36,"complete season after reconnect and restart "+(shared?"shared":"individual"));
   }finally{fresh.Stop();await loop;}
  }
  Console.WriteLine("CALENDAR_PASS");
 }
}
