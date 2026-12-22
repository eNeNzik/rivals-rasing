using V=System.Numerics.Vector2;
sealed partial class Host {
 internal void CheckPopulationTargets(){
  // Validate actual placement, not just JSON round-tripping.
  void Counts(int civ,int race){
   if(ai.Count(b=>b.car.kind==1)!=civ||ai.Count(b=>b.car.kind==2)!=race||
      ai.Select(b=>b.car.id).Distinct().Count()!=civ+race)throw new Exception(PopulationStatus());
  }
  var defaults=new Options();
  if(defaults.civilians!=100||defaults.racers!=40)throw new Exception("default population");
  Counts(375,150);
  for(int i=0;i<ai.Count;i++){
   var a=ai[i].car;var sa=Specs(a);
   if(SolidCar(Pos(a),Dir(a.yaw),sa))throw new Exception("vehicle inside static object");
   for(int k=0;k<i;k++){
    var b=ai[k].car;
    V delta=Pos(a)-Pos(b);if(delta.LengthSquared()>100)continue;
    var sb=Specs(b);
    if(BoxesMeet(delta,Dir(a.yaw),sa.half,sa.width,Dir(b.yaw),sb.half,sb.width))throw new Exception("large population overlap");
   }
  }
  foreach(string cmd in new[]{"traffic -1","traffic xyz","racers","racers 2147483648"})
   if(!Command(cmd).StartsWith("Use "))throw new Exception("Invalid count accepted");
  if(cfg.civilians!=375||cfg.racers!=150)throw new Exception("Invalid counts modified traffic");
  var initial=ai[0];int first=initial.car.id;
  Command("traffic 850");Command("racers 340");
  for(int i=0;i<25;i++)Tick(1f/30,(i+1)/30d);
  Counts(850,340);
  if(ai[0].car.id!=first||!ReferenceEquals(initial,ai[0]))throw new Exception("traffic replaced");
  Command("traffic 2147483647");Command("racers 2147483647");
  if((long)queuedCivilians+queuedRacers!=2L*int.MaxValue-1190)throw new Exception("traffic overflow");
  Tick(1f/30,1);
  if(ai.Count<=1190||ai.Count>1222)throw new Exception("unbounded work per update");
  Command("traffic 0");Command("racers 0");
  Tick(1f/30,Now+1);Counts(0,0);
  Command("traffic 100");Command("racers 40");
  for(int i=0;i<5;i++)Tick(1f/30,Now+2+i/30d);
  Counts(100,40);
  Console.WriteLine("TRAFFIC_TARGET_PASS defaults=100+40 startup=375+150 live=850+340 overflow=ok empty=0");
 }
 // Repeat two withdrawals with no intervening time for traffic to move.
 // This exercises production grid placement, release and observer accounting.
 public void TurnoverCheck(){
  ai.Clear();games.Clear();
  var observer=peers[91]=new Peer{p=new(){id=91},driving=true,car=new(){id=91}};
  int Launch(int id){
   int previous=ai.Count;
   var g=games[id]=new(){id=id,rules=new(),close=0,start=5};
   g.players.Add(observer.p.id);
   AdvanceRaces(1);
   g.players.Clear();
   End(id);
   if(ai.Any(b=>b.car.race!=0||b.course!=0||b.retireAfter<=0))throw new Exception("Released traffic kept racing");
   return ai.Count-previous;
  }
  try{
   Place(observer.car,Point(world.courses[0],0));
   int first=Launch(1),second=Launch(2);
   if(first!=4||second!=4)throw new Exception("Traffic admission starved an open grid");
   var original=ai.ToDictionary(b=>b.car.id,b=>Pos(b.car));
   for(int i=0;i<17;i++){Launch(1);Launch(2);}
   int left=ai.Count;
   int moved=original.Count(k=>!ai.Any(b=>b.car.id==k.Key&&Pos(b.car)==k.Value));
   Console.WriteLine($"TURNOVER waves=18 grids=36 first={first}+{second} retained={left} moved={moved}");
   if(left>48||moved>0)throw new Exception("Previous visible packs keep growing");
   if(Launch(1)!=0||Launch(2)!=0)throw new Exception("Admitted more cars to gridlock");
   RetireSurplus(Now+36);
   if(ai.Count!=left)throw new Exception("Visible former entrant disappeared");
   Place(observer.car,Point(world.courses[3],0));
   RetireSurplus(Now);
   if(ai.Count!=left)throw new Exception("Early retirement");
   RetireSurplus(Now+36);
   if(ai.Count!=0||Launch(1)!=4||Launch(2)!=4)throw new Exception("Grid did not reopen");
   Console.WriteLine("TURNOVER_PASS visible packs held, distant traffic retired after grace, both grids reopened");
  }finally{peers.Remove(91);}
 }
 internal void InspectQueues(int wave){
  lock(gate){
   foreach(int id in new[]{1,2}){
    V at=Point(world.courses[id-1],0);
    var recent=ai.Where(b=>b.origin==id&&b.retireAfter>0&&b.car.hp>0).ToArray();
    var line=recent.Where(b=>b.car.speed<2&&V.DistanceSquared(at,Pos(b.car))<80*80).ToArray();
    Console.WriteLine($"DISPERSAL wave={wave} course={id} leaving={recent.Length} near={line.Length} damaged={recent.Count(b=>b.car.hp<1)}");
    if(recent.Length>24)throw new Exception("Departing groups exceeded the safety bound");
    if((wave<5||wave%5==0)&&line.Length>0){
     foreach(var b in ai.Where(b=>V.DistanceSquared(at,Pos(b.car))<120*120))DescribeApproach(b,wave,Now);
     foreach(var c in StoredCars().Where(c=>V.DistanceSquared(at,Pos(c))<120*120))
      Console.WriteLine(FormattableString.Invariant($"STATIC_WRECK wave={wave} id={-c.id} pos={c.x:F2},{c.z:F2} yaw={c.yaw:F2} model={c.model} kind={c.kind}"));
     foreach(var part in broken.Values.Where(o=>V.DistanceSquared(at,Pos(o.state))<120*120))
      Console.WriteLine(FormattableString.Invariant($"STATIC_PROP wave={wave} pos={part.state.x:F2},{part.state.z:F2}"));
    }
   }
  }
 }
 // An empty road with a two-wide starting pack and two driver slots in
 // front. Marking the observer outside the carriageway keeps the AI in
 // view even after the invitation ends. No cars are moved after release.
 public void ReleaseGrid(int tick){
  int failed=0;
  for(int id=1;id<=world.courses.Length;id++){
   ai.Clear();stored.Clear();storedCount=0;games.Clear();serial=0;
   var path=world.courses[id-1];
   var observer=peers[91]=new Peer{p=new(){id=91},driving=true,car=new(){id=91}};
   var other=peers[92]=new Peer{p=new(){id=92},driving=true,car=new(){id=92}};
   try{
    var g=games[id]=new(){id=id,rules=new(),close=0,start=1};
    Place(observer.car,Grid(path,0).pos);Place(other.car,Grid(path,1).pos);
    g.players.Add(91);g.players.Add(92);
    AdvanceRaces(.1);
    if(ai.Count!=4)throw new Exception("Open grid entrant count "+id);
    Place(observer.car,Point(path,0)+new V(260,-310));other.driving=false;
    var pack=ai.ToArray();
    double dt=1d/tick;
    for(int i=0;i<3*tick;i++)Tick((float)dt,1+i*dt);
    g.players.Clear();End(id);
    var end=pack.Select(x=>Pos(x.car)).ToArray();
    for(int i=0;i<44*tick;i++)Tick((float)dt,4+i*dt);
    int detached=0;
    for(int k=0;k<pack.Length;k++){
     var b=pack[k];var car=b.car;
     if(car.hp>0&&V.Distance(Pos(car),end[k])>70)detached++;
     else DescribeApproach(b,id,48);
    }
    Console.WriteLine($"RELEASE course={id} tick={tick} left={detached}/{pack.Length}");
    failed+=pack.Length-detached;
   }finally{peers.Remove(91);peers.Remove(92);}
  }
  if(failed!=0)throw new Exception("Cars stuck after withdrawal "+failed);
  Console.WriteLine("RELEASE_PASS");
 }
 // A queue can fill the default grid after multiple withdrawals on Costa
 // Verde. Find two real free slots before the first gate or decline safely.
 public void TestObstructedStart(){
  var path=world.courses[1];var street=streets[path];
  using var first=new Link();using var second=new Link();
  Peer Player(int id,Link link){
   var a=peers[id]=new Peer{p=new(){id=id,mask=7},link=link,driving=true,car=new(){id=id}};
   Place(a.car,Point(path,0));return a;
  }
  var a=Player(91,first);var b=Player(92,second);
  try{
   foreach(bool all in new[]{true,false}){
    ai.Clear();games.Clear();available.Clear();
    a.car.race=b.car.race=0;
    float end=all?street.distance[path.gates[1]]:GridMetres(path,0);
    for(float s=0;s<=end+.01f;s+=RowSpacing){
     var centre=street.At(s,1,out var f,out _);
     foreach(int side in new[]{-1,1}){
      V p=centre+Right(f)*(side*2.2f);
      ai.Add(new Bot{car=new(){kind=3,id=--serial,hp=0,x=p.X,z=p.Y,yaw=Yaw(f)}});
     }
    }
    var previous=ai.Select(q=>Pos(q.car)).ToArray();
    Create(a,2);
    if(all){
     RequireDrive(!games.ContainsKey(2)&&a.car.race==0&&!b.invited.Contains(2),"no space before first gate");
     continue;
    }
    RequireDrive(a.car.race==2&&b.invited.Contains(2),"new start beyond occupied rows");
    int stripe=GridStripe(2);
    Join(b,2);
    bool ok=stripe==GridStripe(2)&&stripe*.1f>GridMetres(path,0)+4&&
     stripe*.1f<street.distance[path.gates[1]]-8&&b.car.race==2;
    foreach(var u in new[]{a,b}){
     var c=u.car;
     ok&=Vacant(c,Pos(c),Dir(c.yaw),.71f)&&u.gate==1&&
      V.Distance(Pos(c),street.At(stripe*.1f-3.5f,1,out _,out _))<2.5f;
    }
    RequireDrive(ok&&previous.SequenceEqual(ai.Select(q=>Pos(q.car))),"both cars at same stripe, no moved wrecks");
   }
  }finally{
   ai.Clear();games.Clear();available.Clear();peers.Remove(91);peers.Remove(92);
  }
 }
 public void PopulationCheck(int seed){
  int overlaps=0,inside=0,bad=0,vehicles=0;
  for(int i=0;i<48;i++){
   SeedTraffic(seed+i);
   if(ai.Count!=300)bad++;
   for(int j=0;j<ai.Count;j++){
    var a=ai[j].car;vehicles++;
    var box=Specs(a);V p=Pos(a),f=Dir(a.yaw);
    if(SolidCar(p,f,box)||FallenAt(p,f,box.half,box.width))inside++;
    for(int k=0;k<j;k++){
     var b=ai[k].car;V delta=p-Pos(b);
     if(delta.LengthSquared()>49)continue;
     var other=Specs(b);
     if(BoxesMeet(delta,f,box.half,box.width,Dir(b.yaw),other.half,other.width)){
      if(overlaps++<6)Console.WriteLine($"START_OVERLAP seed={seed+i} at={p} ids={a.id}/{b.id}");
     }
    }
   }
  }
  int fixtures=0,slots=0;
  foreach(var route in world.courses){
   ai.Clear();int cursor=0;
   var street=streets[route];
   for(int i=0;i<GridRows(route)*2;i++){
    var at=Grid(route,i);
    float m=GridMetres(route,i);
    var centre=street.At(m,1,out var forward,out _);
    if(m<0||m+10>=street.distance[route.gates[1]]||V.Distance(centre,at.pos)>route.width-1.2f||
       V.Dot(Dir(at.yaw),forward)<.999f)bad++;
   }
   var first=Grid(route,0);
   var wreck=new RRCar{kind=3,hp=0,id=--serial,x=first.pos.X,z=first.pos.Y,yaw=first.yaw};
   ai.Add(new(){car=wreck});
   for(int j=0;j<8;j++){
    var entry=new RRCar{id=--serial,kind=2,model=j%world.racers.Length};
    if(!NextSpace(route,entry,ref cursor,out var gap)){bad++;break;}
    entry.x=gap.pos.X;entry.z=gap.pos.Y;entry.yaw=gap.yaw;
    foreach(var b in ai){
     var box=Specs(entry);var other=Specs(b.car);
     if(BoxesMeet(Pos(entry)-Pos(b.car),Dir(entry.yaw),box.half,box.width,Dir(b.car.yaw),other.half,other.width))overlaps++;
    }
    ai.Add(new(){car=entry});slots++;
   }
   fixtures++;
  }
  NetChecks.Metric("population",new{seed,vehicles,overlaps,inside,bad,fixtures,slots});
  if(overlaps+inside+bad!=0)throw new Exception("Invalid initial population");
 }
}
static partial class NetChecks{
 public static void Population(string[] args){
  Sandbox("Population");
  using var h=new Host(new Options{bind="127.0.0.1",port=0,civilians=200,racers=100});
  h.PopulationCheck(Argument(args,"--seed",93615,0,int.MaxValue-50));
  h.TestObstructedStart();
  h.TurnoverCheck();
  h.ReleaseGrid(Argument(args,"--tick",30,10,90));
  using var large=new Host(new Options{bind="127.0.0.1",port=0,civilians=375,racers=150,emptyServer="always"});
  large.SeedTraffic(Argument(args,"--seed",93615,0,int.MaxValue-50));
  large.CheckPopulationTargets();
  Console.WriteLine("POPULATION_PASS");
 }
}
