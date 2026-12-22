using V=System.Numerics.Vector2;
sealed partial class Host {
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
  h.TurnoverCheck();
  Console.WriteLine("POPULATION_PASS");
 }
}
