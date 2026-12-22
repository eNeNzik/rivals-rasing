using System.Numerics;
using V=System.Numerics.Vector2;
using static System.MathF;
sealed partial class Host {
 sealed class Bot {
  public readonly Technique skill=new();
  public readonly Journey trip=new();
  public readonly Approach approach=new();
  public readonly Reflex response=new();
  public RRCar car=new();
  public RRPath road;
  public int index,sign=1,course,origin;
  public float lane,speed,offset,avoid,stuck;
  public bool passing;
  public float laneAngle,planIn,limit,clear,backUp;
  public double retireAfter;
  public V slide;
  public float tumble,pressure;
  public double wreckSince;
  public bool Resting=>car.hp<=0&&car.burnUntil>0&&slide==V.Zero&&tumble==0&&car.speed==0;
  public double start;
 }
 readonly List<Bot> ai=new();

 readonly Dictionary<(int,int),List<RRPoint>> solids=new();
 readonly Dictionary<(int,int),double> impacts=new();
 IEnumerable<RRCar> Cars()=>peers.Values.Where(a=>a.driving).Select(a=>a.car).Concat(ai.Select(b=>b.car)).Concat(StoredCars());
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
  if(world.version!=RRPacket.Map||world.racers?.Length!=world.speed.Length||world.traffic==null||
     world.forest==null||world.forest.Length%3!=0)throw new InvalidDataException("Valdoria.json geometry version");
  for(int i=0;i<world.forest.Length;i+=3){
   var o=new RRPoint{x=world.forest[i],z=world.forest[i+1],w=world.forest[i+2],id=-1};
   var (x,y)=Cell(Pos(o)-new V(4));var (xx,yy)=Cell(Pos(o)+new V(4));
   for(int k=x;k<=xx;k++)for(int j=y;j<=yy;j++){
    if(!solids.TryGetValue((k,j),out var list))solids[(k,j)]=list=new();
    list.Add(o);
   }
  }
  PrepareStreets();IndexSignals();IndexRoadEnds();
  Spawn();
 }
 Random random=Random.Shared;
 bool Vacant(RRCar candidate,V p,V f,float margin){
  var shape=Specs(candidate);
  if(SolidCar(p,f,shape)||FallenAt(p,f,shape.half,shape.width))return false;
  foreach(var o in Obstacles(p)){
   if(!string.IsNullOrEmpty(o.kind)&&!broken.ContainsKey(o.id)&&BodyMeets(p,f,shape,o))return false;
  }
  bool Occupied(RRCar c){
   if(c==candidate||c.parked)return false;
   var d=p-Pos(c);
   if(d.LengthSquared()>100)return false;
   var other=Specs(c);
   return BoxesMeet(d,f,shape.half+margin,shape.width+.26f,Dir(c.yaw),other.half,other.width);
  }
  foreach(var a in peers.Values)if(a.driving&&Occupied(a.car))return false;
  foreach(var b in ai)if(Occupied(b.car))return false;
  foreach(var b in pendingWrecks)if(Occupied(b.car))return false;
  if(storedCount!=0){
   var (x,y)=ViewCell(p);
   for(int i=x-1;i<=x+1;i++)for(int j=y-1;j<=y+1;j++)
    if(stored.TryGetValue((i,j),out var cars))foreach(var c in cars)if(Occupied(c))return false;
  }
  return true;
 }
 void Spawn(){
  nextStorage=0;
  // Configuration changes keep all active drivers, competitors and
  // wrecks. Only surplus traffic leaves, beyond every observer's range.
  int civilians=0,racers=0;
  foreach(var b in ai){
   if(b.car.hp<=0||b.course!=0||b.car.race!=0)continue;
   if(b.retireAfter>0&&b.car.kind!=1)continue;
   b.retireAfter=0;
   if(b.car.kind==1){if(++civilians>cfg.civilians)b.retireAfter=Now+.01;}
   else if(++racers>cfg.racers)b.retireAfter=Now+.01;
  }
  for(int i=0;i<cfg.civilians+cfg.racers;i++){
   bool civil=i<cfg.civilians;
   if(civil?i<civilians:i-cfg.civilians<racers)continue;
   var road=world.roads[i<12?i:random.Next(world.roads.Length)];
   int ix=random.Next(1,road.x.Length-1);
   if(i<5){road=world.roads[0];ix=4+i*10;}
   int sign=i%2==0?1:-1;
   var body=new RRCar{id=--serial,kind=civil?1:2,model=i%(civil?world.traffic.Length:world.racers.Length),
     name=civil?"":$"Velo{-serial}",hp=civil?.51f:1};
   for(int k=0;k<64;k++){
    // Keep the seeded itinerary of other vehicles unchanged if this
    // space is taken. Try nearby positions on the same road first.
    int at=1+(ix-1+k*7)%(road.x.Length-2);
    V f=Unit(Point(road,at+sign)-Point(road,at));
    V p=Point(road,at)+Right(f)*road.width*.49f;
    if(!Vacant(body,p,f,1.75f))continue;
    body.x=p.X;body.z=p.Y;body.yaw=Yaw(f);
    ai.Add(new(){car=body,index=at+sign,road=road,sign=sign,lane=road.width*.49f,
     offset=road.width*.49f,speed=civil?13+i%7:21+i%9});
    break;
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
 // All nearby drivers must have lost sight of a released racer first.
 void RetireSurplus(double t){
  ai.RemoveAll(b=>b.car.hp>0&&b.retireAfter>0&&t>=b.retireAfter&&
   !peers.Values.Any(a=>a.driving&&V.DistanceSquared(Pos(b.car),Pos(a.car))<=820*820));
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
   if(t-a.lastInput>.36&&a.car.speed>0){
    // The late TCP sample is validated on arrival. An old velocity must
    // not repeatedly drive a stopped client through its neighbours.
    a.car.speed=0;a.car.boost=false;a.car.braking=true;
   }
   if(a.car.speed>1||!a.driving)a.stationary=t;
   a.car.door=a.shield>t?a.p.home+1:0;
   a.car.ghost=cfg.blockProtection&&a.car.race==0&&t-a.stationary>cfg.blockingSeconds;
  }
  AdvanceRaces(t);
  RetireSurplus(t);
  StoreWrecks(t);
  var cars=Collect();
  SignalPass(cars,dt);
  // Even at a low server tick rate, no bot can skip the width of a car.
  int steps=TireMotion.Substeps(dt);
  for(int step=0;step<steps;step++){
   double slice=t-(steps-step-1)*dt/steps;
   DebrisStep(dt/steps,slice);
   SaveCarCentres(cars);
   foreach(var b in ai)DriveBot(b,cars,dt/steps,slice);
   ResolveCars(cars,slice,beforeCars);
  }
  foreach(var p in peers.Values)if(p.pendingTouch&&p.softDue<=t)FlushContact(p,t);
  if(t>lastStep+10){lastStep=t;foreach(var k in impacts.Where(x=>x.Value<t).Select(x=>x.Key).ToList())impacts.Remove(k);}
 }
 readonly FrameBatch frameBatch=new();
 readonly HashSet<string> names=new(StringComparer.OrdinalIgnoreCase),duplicates=new(StringComparer.OrdinalIgnoreCase);
 void Frames(double t){
  ledger?.Capture(this,t);
  frameBatch.Begin();names.Clear();duplicates.Clear();
  if(cfg.duplicateNames=="suffix")foreach(var p in peers.Values)if(!names.Add(p.p.name))duplicates.Add(p.p.name);
  foreach(var b in ai)frameBatch.Add(b.car,b.Resting);
  foreach(var p in peers.Values){
   p.car.name=duplicates.Contains(p.p.name)?p.p.name+" #"+p.p.id:p.p.name;
   frameBatch.Add(p.car);
  }
  foreach(var a in peers.Values){
   SendChanges(a,t);
   var frame=frameBatch.Build(a,t,Mask(a),Cool(a),cfg.weather,CanAdmin(a),cfg.friends);
   ShowStored(a);
   var update=a.bodies.Delta();
   if(update.Bytes!=null)a.link.Enqueue(update);
   a.link.Enqueue(frame);
   if(a.car.race>0)RaceUpdate(a,games[a.car.race],t);
  }
  changes.Clear();
 }
}
