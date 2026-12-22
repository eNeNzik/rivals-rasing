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
  public int index,sign=1,course,origin,checkpoint=1;
  public V? priorRacePose;
  public bool AllGates=>road.gates!=null&&checkpoint==road.gates.Length;
  public float Breadth=>road.Breadth(index);
  public float lane,speed,offset,avoid,stuck;
  public bool passing,finishing;
  public float laneAngle,planIn,limit,clear,backUp;
  public double retireAfter;
  public V slide;
  public float tumble,pressure;
  public double wreckSince,lastWall=-1;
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
  PrepareStreets();IndexSharedBlocks();IndexTrafficLengths();IndexSignals();IndexRoadEnds();
  Spawn();
 }
 Random random=Random.Shared;
 bool Vacant(RRCar candidate,V p,V f,float margin,bool placing=false,int convoy=0){
  var shape=Specs(candidate);
  if(SolidCar(p,f,shape)||FallenAt(p,f,shape.half,shape.width))return false;
  foreach(var o in Obstacles(p)){
   if(!string.IsNullOrEmpty(o.kind)&&!broken.ContainsKey(o.id)&&BodyMeets(p,f,shape,o))return false;
  }
  bool Occupied(RRCar c){
   if(c==candidate||c.parked||convoy>0&&c.race==convoy&&c.hp>0)return false;
   var d=p-Pos(c);
   if(d.LengthSquared()>100)return false;
   var other=Specs(c);
   return BoxesMeet(d,f,shape.half+margin,shape.width+.26f,Dir(c.yaw),other.half,other.width);
  }
  foreach(var a in peers.Values)if(a.driving&&(placing?V.DistanceSquared(p,Pos(a.car))<=825*825:Occupied(a.car)))return false;
  if(placing){
   var (i0,j0)=Cell(p-new V(10));var (i1,j1)=Cell(p+new V(10));
   for(int x=i0;x<=i1;x++)for(int y=j0;y<=j1;y++)
    if(placementCells.TryGetValue((x,y),out var cell))foreach(var index in cell)if(Occupied(ai[index].car))return false;
  }else foreach(var b in ai)if(Occupied(b.car))return false;
  foreach(var b in pendingWrecks)if(Occupied(b.car))return false;
  if(storedCount!=0){
   var (x,y)=ViewCell(p);
   for(int i=x-1;i<=x+1;i++)for(int j=y-1;j<=y+1;j++)
    if(stored.TryGetValue((i,j),out var cars))foreach(var c in cars)if(Occupied(c))return false;
  }
  return true;
 }
 // These are outstanding requests, not allocations. Large worlds grow
 // in small batches so even two int.MaxValue settings can be reconfigured.
 int queuedCivilians,queuedRacers;
 bool nextIsRacer;
 double placementRetry;
 readonly Dictionary<(int,int),List<int>> placementCells=new();
 readonly Stack<List<int>> vacantPool=new();
 float[] roadEnds;
 bool clusteredReplay;
 void IndexTrafficLengths(){
  roadEnds=new float[world.roads.Length];
  float end=0;
  for(int i=0;i<roadEnds.Length;i++)roadEnds[i]=end+=streets[world.roads[i]].length;
 }
 (RRPath,int) TrafficOrigin(long index,int attempt){
  // Maintain the initial distribution and the original seeded scenarios.
  // In the overflow population sample actual kilometres of road. Giving
  // a 450 m side street the same weight as a 20 km motorway concentrates
  // hundreds of vehicles in the centre of just a few small towns.
  if(index<300||clusteredReplay){
   var road=world.roads[attempt==0&&index<12?(int)index:random.Next(world.roads.Length)];
   return (road,random.Next(1,road.x.Length-1));
  }
  float metre=(float)(random.NextDouble()*roadEnds[^1]);
  int slot=Array.BinarySearch(roadEnds,metre);
  if(slot<0)slot=~slot;
  var route=world.roads[slot];
  float local=metre-(slot==0?0:roadEnds[slot-1]);
  return (route,Math.Clamp(streets[route].Segment(local,1),1,route.x.Length-2));
 }
 bool CrossingSpace(RRPath road,int index,int sign){
  float at=streets[road].distance[index];
  if(DuplicateGuide(streets[road],at))return true;
  foreach(var turn in road.options){
   float distance=(turn.enter-at)*sign;
   if(distance>=-16&&distance<stopLines[(turn,sign)]+5)return true;
  }
  return false;
 }
 void Spawn(bool startup=true){
  nextStorage=0;placementRetry=0;nextIsRacer=false;
  int civilians=0,racers=0;
  foreach(var b in ai){
   if(b.car.hp<=0||b.course!=0||b.car.race!=0||b.origin!=0)continue;
   bool surplus=b.car.kind==1?++civilians>cfg.civilians:++racers>cfg.racers;
   if(!surplus)b.retireAfter=0;
   else if(b.retireAfter==0)b.retireAfter=Now+.01;
  }
  queuedCivilians=Math.Max(0,cfg.civilians-civilians);
  queuedRacers=Math.Max(0,cfg.racers-racers);
  if(startup)PlaceTraffic(1024,0);
 }
 void PlaceTraffic(int budget,double time){
  if((queuedCivilians|queuedRacers)==0||time<placementRetry)return;
  Recycle(placementCells,vacantPool);
  for(int j=0;j<ai.Count;j++)Insert(placementCells,vacantPool,Cell(Pos(ai[j].car)),j);
  bool share=(long)queuedCivilians+queuedRacers>budget;
  int placed=0;
  while(budget-->0&&(queuedCivilians|queuedRacers)!=0){
   bool civil=queuedRacers==0||queuedCivilians>0&&(!share||!nextIsRacer);
   nextIsRacer=civil;
   long index=civil?cfg.civilians-queuedCivilians:(long)cfg.civilians+cfg.racers-queuedRacers;
   // Preserve the seeded pattern of small sessions. If one street has
   // no space, try a different street without losing the requested car.
   var body=new RRCar{kind=civil?1:2,model=(int)(index%(civil?world.traffic.Length:world.racers.Length)),hp=civil?.51f:1};
   bool added=false;
   for(int roadTry=0;roadTry<4&&!added;roadTry++){
    var (road,ix)=TrafficOrigin(index,roadTry);
    if(roadTry==0&&index<5){road=world.roads[0];ix=4+(int)index*10;}
    int sign=(index+roadTry)%2==0?1:-1;
    for(int k=0;k<64;k++){
     int at=1+(ix-1+k*7)%(road.x.Length-2);
     // A new car must not appear inside the extended turning envelope
     // of another lane. Preserve the old layout for clustered replays.
     if(!clusteredReplay&&index>=12&&CrossingSpace(road,at,sign))continue;
     V f=Unit(Point(road,at+sign)-Point(road,at));
     V p=Point(road,at)+Right(f)*road.width*.49f;
     if(!Vacant(body,p,f,1.75f,true))continue;
     body.id=--serial;body.name=civil?"":$"Velo{-serial}";
     body.x=p.X;body.z=p.Y;body.yaw=Yaw(f);body.level=RRGrade.Floor(p.X,p.Y,f.X,f.Y);
     Insert(placementCells,vacantPool,Cell(p),ai.Count);
     ai.Add(new(){car=body,index=at+sign,road=road,sign=sign,lane=road.width*.49f,
      offset=road.width*.49f,speed=civil?13+index%7:21+index%9});
     if(civil)queuedCivilians--;else queuedRacers--;
     placed++;added=true;break;
    }
   }
   if(!added&&placed==0&&budget<28)break;
  }
  if(placed==0)placementRetry=time+2;
 }
 string PopulationStatus(){
  int civ=0,race=0,eventCars=0;
  foreach(var b in ai){
   if(b.car.hp<=0)continue;
   if(b.car.race!=0||b.origin!=0){eventCars++;continue;}
   if(b.car.kind==1)civ++;else race++;
  }
  return $"traffic {civ}/{cfg.civilians} racers {race}/{cfg.racers} event cars {eventCars} queued {(long)queuedCivilians+queuedRacers}";
 }
 int ContactMask=>(cfg.playerCollision?RRTouch.Free:0)|(cfg.sameRaceCollision?RRTouch.Same:0)|
  (cfg.crossRaceCollision?RRTouch.Cross:0)|(cfg.roamRaceCollision?RRTouch.Mixed:0)|
  (cfg.civilianCollision?RRTouch.Civilian:0)|(cfg.botCollision?RRTouch.Bot:0)|(cfg.wreckCollision?RRTouch.Wreck:0);
 bool Collision(RRCar a,RRCar b){
  if(a.ghost||b.ghost||RRGrade.Different(a.level,b.level)&&RRGrade.Near(a.x,a.z)==RRGrade.Near(b.x,b.z))return false;
  return (ContactMask&RRTouch.Layer(a.race,b.race,a.kind,b.kind,a.hp<=0||b.hp<=0))!=0;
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
  PlaceTraffic(32,t);
  StoreWrecks(t);
  var cars=Collect();
  SignalPass(cars,dt,t);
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
  foreach(var b in ai){
   b.car.protectedGrid=b.start>t;
   if(!b.Resting)RememberPose(b.car,t);
   frameBatch.Add(b.car,b.Resting);
  }
  foreach(var p in peers.Values){
   p.car.name=duplicates.Contains(p.p.name)?p.p.name+" #"+p.p.id:p.p.name;
   p.car.protectedGrid=p.driving&&Waiting(p);
   if(p.driving)RememberPose(p.car,t);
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
