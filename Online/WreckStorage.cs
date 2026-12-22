using V=System.Numerics.Vector2;

sealed partial class Host {
 // Fully burnt, stationary cars keep their original RRCar and ID. Only
 // the controller, collision solver entry and pathfinding state go away.
 // A 160 m cell ring covers the 275 m AI horizon with room for travel.
 readonly Dictionary<(int,int),List<RRCar>> stored=new();
 readonly HashSet<(int,int)> hot=new();
 int storedCount;
 double nextStorage;
 IEnumerable<RRCar> StoredCars()=>stored.Values.SelectMany(cars=>cars);
 void Activate((int,int) cell){
  if(!stored.Remove(cell,out var cars))return;
  storedCount-=cars.Count;
  foreach(var c in cars){
   var b=new Bot{car=c,wreckSince=c.burnUntil-20};
   ai.Add(b);botsById[c.id]=b;
  }
 }
 void WakePath(V a,V b){
  if(storedCount==0)return;
  // A driver may arrive by an authorized jump between the surveys.
  var (x,y)=ViewCell(V.Min(a,b)-new V(10));
  var (xx,yy)=ViewCell(V.Max(a,b)+new V(10));
  for(int i=x;i<=xx;i++)for(int j=y;j<=yy;j++)Activate((i,j));
 }
 void StoreWrecks(double t){
  if(t<nextStorage)return;
  nextStorage=t+.25;
  static bool Ready(Bot b,double t)=>b.course==0&&b.car.race==0&&b.Resting&&b.car.burnUntil+10<=t;
  if(storedCount==0){
   bool any=false;
   foreach(var b in ai)if(Ready(b,t)){any=true;break;}
   if(!any)return;
  }
  hot.Clear();
  void Mark(V p){
   var (x,y)=ViewCell(p);
   for(int i=x-2;i<=x+2;i++)for(int j=y-2;j<=y+2;j++)hot.Add((i,j));
  }
  foreach(var a in peers.Values)if(a.driving)Mark(Pos(a.car));
  foreach(var b in ai)if(!b.Resting)Mark(Pos(b.car));
  for(int i=ai.Count-1;i>=0;i--){
   var b=ai[i];
   if(!Ready(b,t))continue;
   var cell=ViewCell(Pos(b.car));
   if(hot.Contains(cell))continue;
   if(!stored.TryGetValue(cell,out var cars))stored[cell]=cars=new();
   cars.Add(b.car);storedCount++;
   botsById.Remove(b.car.id);ai.RemoveAt(i);
  }
  if(storedCount>0)foreach(var cell in hot)Activate(cell);
 }
 void ShowStored(Peer a){
  if(storedCount==0||!a.driving)return;
  V at=Pos(a.car);var (x,y)=ViewCell(at);
  for(int i=x-5;i<=x+5;i++)for(int j=y-5;j<=y+5;j++){
   if(!stored.TryGetValue((i,j),out var cars))continue;
   foreach(var c in cars)if(V.DistanceSquared(at,Pos(c))<=800*800)a.bodies.See(c);
  }
 }
}
