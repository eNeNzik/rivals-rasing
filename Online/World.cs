using System.Numerics;
using V=System.Numerics.Vector2;
using static System.MathF;
sealed partial class Host {
 sealed class Bot {
  public RRCar car=new();
  public RRPath road;
  public int index,sign=1,course;
  public float lane,speed,offset,avoid,stuck;
  public bool passing;
  public float laneAngle,planIn,limit,clear,backUp;
  public double retireAfter;
  public V slide;
  public double start;
 }
 readonly List<Bot> ai=new();
 readonly Dictionary<int,RRPoint> broken=new();
 readonly Dictionary<(int,int),List<RRPoint>> solids=new();
 readonly Dictionary<(int,int),double> impacts=new();
 IEnumerable<RRCar> Cars()=>peers.Values.Where(a=>a.driving).Select(a=>a.car).Concat(ai.Select(b=>b.car));
 static (int,int) Cell(V p)=>((int)Floor(p.X/32),(int)Floor(p.Y/32));
 List<RRPoint> Obstacles(V p)=>solids.GetValueOrDefault(Cell(p))??empty;
 static readonly List<RRPoint> empty=new();
 static bool Inside(V p,RRPoint o,float w,float h){
  var f=Dir(o.yaw);var d=p-Pos(o);
  return Abs(V.Dot(d,Right(f)))<=w&&Abs(V.Dot(d,f))<=h;
 }
 static bool Touches(V p,RRPoint o,float radius)=>o.h>0?Inside(p,o,o.w+radius,o.h+radius):V.DistanceSquared(p,Pos(o))<Pow(radius+o.w,2);
 int serial;
 void InitWorld(){
  foreach(var o in world.objects){
   float r=o.w+o.h+5;
   var (x,y)=Cell(Pos(o)-new V(r));var (xx,yy)=Cell(Pos(o)+new V(r));
   for(int i=x;i<=xx;i++)for(int j=y;j<=yy;j++){
    if(!solids.TryGetValue((i,j),out var list))solids[(i,j)]=list=new();
    list.Add(o);
   }
  }
  IndexRoadEnds();
  Spawn();
 }
 Random random=Random.Shared;
 void Spawn(){
  ai.RemoveAll(b=>b.car.race==0);
  for(int i=0;i<cfg.civilians+cfg.racers;i++){
   bool civil=i<cfg.civilians;
   var road=world.roads[i<12?i:random.Next(world.roads.Length)];
   int ix=random.Next(1,road.x.Length-1);
   if(i<5){road=world.roads[0];ix=4+i*10;}
   int sign=i%2==0?1:-1;
   var f=Unit(Point(road,ix+sign)-Point(road,ix));
   var v=Point(road,ix)+Right(f)*road.width*.49f;
   var bot=new Bot{index=ix+sign,road=road,sign=sign,lane=road.width*.49f,offset=road.width*.49f,speed=civil?13+i%7:21+i%9};
   bot.car=new(){id=--serial,kind=civil?1:2,model=i%(civil?10:12),name=civil?"":$"Velo{-serial}",hp=civil?.51f:1,x=v.X,z=v.Y,yaw=Yaw(f)};
   ai.Add(bot);
  }
 }
 void Props(V from,V to,RRCar c){
  int n=(int)Ceiling(V.Distance(from,to)/1.6f);
  var dir=Dir(c.yaw);
  for(int i=1;i<=n;i++){
   var pt=V.Lerp(from,to,i/(float)n);
   foreach(var o in Obstacles(pt)){
    if(string.IsNullOrEmpty(o.kind)||broken.ContainsKey(o.id)||!Touches(pt+dir*1.3f,o,1.2f))continue;
    var fallen=new RRPoint{id=o.id,x=o.x,z=o.z,yaw=c.yaw,w=c.speed,kind=o.kind};
    broken[o.id]=fallen;Broadcast(new(){op="prop",props=[fallen]});
   }
  }
 }
 bool Collision(RRCar a,RRCar b){
  if(a.ghost||b.ghost)return false;
  if(a.hp<=0||b.hp<=0)return cfg.wreckCollision;
  if(a.kind==1||b.kind==1)return cfg.civilianCollision;
  if(a.kind==2||b.kind==2)return cfg.botCollision;
  return a.race==0&&b.race==0?cfg.playerCollision:a.race==b.race?cfg.sameRaceCollision:a.race*b.race==0?cfg.roamRaceCollision:cfg.crossRaceCollision;
 }
 double emptySince=-1,lastStep;
 void Tick(float dt,double t){
  if(peers.Count==0){
   if(emptySince<0)emptySince=t;
   if(t-emptySince>=cfg.emptyTimeout&&cfg.emptyServer=="finishRaces")foreach(var n in games.Keys.ToArray())End(n);
   if(cfg.emptyServer!="always"&&t-emptySince>=cfg.freezeDelay&&(games.Count==0||cfg.emptyServer=="freeze")){
    lastStep=t;return;
   }
  }else emptySince=-1;
  foreach(var a in peers.Values){
   if(a.car.speed>1||!a.driving)a.stationary=t;
   a.car.door=a.shield>t?a.p.home+1:0;
   a.car.ghost=cfg.blockProtection&&a.car.race==0&&t-a.stationary>cfg.blockingSeconds;
  }
  AdvanceRaces(t);
  // Surplus entrants keep driving until outside every client's view.
  ai.RemoveAll(b=>b.retireAfter>0&&t>=b.retireAfter&&
   !peers.Values.Any(a=>a.driving&&V.DistanceSquared(Pos(b.car),Pos(a.car))<=820*820));
  var cars=Cars().ToArray();
  // Even at a low server tick rate, no bot can skip the width of a car.
  int steps=Math.Max(1,(int)Ceiling(dt*60));
  for(int step=0;step<steps;step++){
   foreach(var b in ai)DriveBot(b,cars,dt/steps,t);
   for(int i=0;i<cars.Length;i++)for(int j=0;j<i;j++)
    if(V.DistanceSquared(Pos(cars[i]),Pos(cars[j]))<26)Crash(cars[i],cars[j],t);
  }
  if(t>lastStep+10){lastStep=t;foreach(var k in impacts.Where(x=>x.Value<t).Select(x=>x.Key).ToList())impacts.Remove(k);}
 }
 void Frames(double t){
  var cars=ai.Select(b=>b.car).Concat(peers.Values.Select(a=>a.car)).ToArray();
  HashSet<string> duplicates=null;
  if(cfg.duplicateNames=="suffix")duplicates=peers.Values.GroupBy(x=>x.p.name).Where(g=>g.Count()>1).Select(g=>g.Key).ToHashSet();
  foreach(var a in peers.Values){
   var list=new List<RRCar>();
   foreach(var c in cars){
    if(c.kind>0&&(!a.driving||V.DistanceSquared(Pos(c),Pos(a.car))>800*800))continue;
    if(c.kind==0){
     var p=peers[c.id];
     c.name=p.p.name;
     if(duplicates?.Contains(c.name)==true)c.name+=" #"+c.id;
     c.friend=cfg.friends&&a.p.friends.Contains(c.id);
    }
    list.Add(c);
   }
   a.Send(new(){op="frame",stamp=t,cars=list.ToArray(),mask=Mask(a),cool=Cool(a),amount=a.p.cash,hp=a.p.hp,weather=cfg.weather,admin=CanAdmin(a)});
   if(a.car.race>0)RaceUpdate(a,games[a.car.race],t);
  }
 }
}
