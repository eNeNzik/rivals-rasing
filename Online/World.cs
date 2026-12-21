using System.Numerics;
using V=System.Numerics.Vector2;
using static System.MathF;
sealed partial class Host {
 sealed class Bot {
  public RRCar car=new();
  public RRPath road;
  public int index,sign=1;
  public float lane,speed;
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
  Spawn();
 }
 void Spawn(){
  ai.RemoveAll(b=>b.car.race==0);
  for(int i=0;i<cfg.civilians+cfg.racers;i++){
   bool civil=i<cfg.civilians;
   var road=world.roads[i<12?i:Random.Shared.Next(world.roads.Length)];
   int ix=Random.Shared.Next(1,road.x.Length-1);
   if(i<5){road=world.roads[0];ix=4+i*10;}
   int sign=i%2==0?1:-1;
   var f=Unit(Point(road,ix+sign)-Point(road,ix));
   var v=Point(road,ix)+Right(f)*road.width*.49f;
   var bot=new Bot{index=ix+sign,road=road,sign=sign,lane=road.width*.49f,speed=civil?13+i%7:21+i%9};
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
 void Crash(RRCar a,RRCar b,double t){
  if(!Collision(a,b))return;
  V delta=Pos(a)-Pos(b);
  var f=Dir(a.yaw);var g=Dir(b.yaw);
  foreach(var axis in new[]{f,g,Right(f),Right(g)}){
   float reach=2.16f*(Abs(V.Dot(axis,f))+Abs(V.Dot(axis,g)))+.96f*(Abs(V.Dot(axis,Right(f)))+Abs(V.Dot(axis,Right(g))));
   if(Abs(V.Dot(delta,axis))>=reach)return;
  }
  var key=(Math.Min(a.id,b.id),Math.Max(a.id,b.id));
  if(impacts.GetValueOrDefault(key)>t)return;
  impacts[key]=t+.55;
  V normal=Unit(delta);
  float speed=Max(0,V.Dot(g*b.speed-f*a.speed,normal));
  bool hurt=a.kind!=0||b.kind!=0||(a.race==0&&b.race==0?cfg.damageFree:a.race==b.race?cfg.damageSame:a.race*b.race==0?cfg.damageMixed:cfg.damageCross);
  bool headOn=V.Dot(f,g)<-.68f;
  bool ram=a.kind!=1&&b.kind!=1&&!headOn&&a.race!=0&&a.race==b.race&&games[a.race].rules.allowRamming;
  void Hit(RRCar c,V n,RRCar other){
   bool exiting=other.door>0&&other.parked==false;
   if(c.door>0)return;
   bool attacker=ram&&V.Dot(Dir(c.yaw),n)<-.6f&&c.speed>3;
   float loss=(hurt||exiting)&&!attacker&&speed>2?Math.Clamp(speed*.009f,.035f,.45f):0;
   if(c.id>0){
    var user=peers[c.id];
    if(loss>0)Hurt(user,loss);
    if(user.driving)user.Send(new(){op="hit",flag=true,hp=c.hp,x=n.X,z=n.Y,speed=speed});
   }else{
    c.hp=Max(0,c.hp-loss);c.speed*=.6f;
    if(c.hp==0)ai.First(x=>x.car==c).slide=n*Min(12,2+speed*.45f);
   }
  }
  Hit(a,normal,b);Hit(b,-normal,a);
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
  var cars=Cars().ToArray();
  foreach(var b in ai){
   var c=b.car;var p=Pos(c);
   if(c.hp<=0){
    var moved=p+b.slide*dt;c.x=moved.X;c.z=moved.Y;b.slide*=Max(0,1-3*dt);c.speed=0;continue;
   }
   if(t<b.start)continue;
   var path=b.road;
   V target=Point(path,b.index);
   if(V.Distance(p,target)<Max(5,Abs(b.lane)+2)){
    b.index+=b.sign;
    if(b.index<0||b.index>=path.x.Length){
     if(c.race!=0){games[c.race].finished++;c.race=0;}
     b.sign=-b.sign;b.index+=2*b.sign;
    }
    target=Point(path,b.index);
   }
   V along=Unit(target-Point(path,b.index-b.sign)),side=Right(along);
   float lane=b.lane,wanted=b.speed;
   foreach(var o in cars){
    if(o==c||!Collision(c,o))continue;
    V diff=Pos(o)-p;if(diff.LengthSquared()>1600)continue;
    float d=V.Dot(diff,along),s=V.Dot(diff,side);
    if(d<0||Abs(s)>2.3f||d>Max(9,c.speed*1.25f))continue;
    bool racing=c.race!=0;
    float other=V.Dot(Dir(o.yaw),along)*o.speed;
    float across=-Sign(b.lane)*Min(path.width-1.2f,3f);
    bool open=!cars.Any(v=>v!=c&&v!=o&&V.DistanceSquared(Pos(v),p+along*d+side*(across-b.lane))<50);
    if(racing||open&&other<2)lane=open?across:Sign(b.lane)*(path.width+1.5f);
    else wanted=Min(wanted,Max(0,(d-6)*1.4f+Max(0,other)));
   }
   if(Abs(lane)>path.width)wanted*=.62f;
   c.speed+=Math.Clamp(wanted-c.speed,-17*dt,8*dt);
   float yaw=Yaw(Unit(target+side*lane-p));
   c.yaw+=Math.Clamp((float)Math.IEEERemainder(yaw-c.yaw,360),-76*dt,76*dt);
   var next=p+Dir(c.yaw)*c.speed*dt;
   if(Obstacles(next).Any(o=>string.IsNullOrEmpty(o.kind)&&Touches(next,o,.95f))){
    c.speed=0;b.lane=-b.lane;continue;
   }
   Props(p,next,c);c.x=next.X;c.z=next.Y;
   if(c.hp<1&&world.pumps.Any(o=>Inside(next,o,1.87f,4.85f)))c.hp=c.kind==1?.51f:1;
  }
  for(int i=0;i<cars.Length;i++)for(int j=0;j<i;j++)
   if(V.DistanceSquared(Pos(cars[i]),Pos(cars[j]))<26)Crash(cars[i],cars[j],t);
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
   a.Send(new(){op="frame",cars=list.ToArray(),mask=Mask(a),cool=Cool(a),amount=a.p.cash,hp=a.p.hp,weather=cfg.weather,admin=CanAdmin(a)});
   if(a.car.race>0)RaceUpdate(a,games[a.car.race],t);
  }
 }
}
