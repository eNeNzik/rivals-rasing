using V=System.Numerics.Vector2;
using static System.MathF;
sealed partial class Host {
 RRCar[] actors=[];
 readonly Dictionary<int,Bot> botsById=new();
 readonly Dictionary<(int,int),List<int>> grid=new();
 readonly Stack<List<int>> spareCells=new();
 readonly Dictionary<(int,int),List<RRCar>> nearby=new();
 readonly Stack<List<RRCar>> spareViews=new();
 readonly List<RRCar> visible=new(128);
 static (int,int) ViewCell(V p)=>((int)Floor(p.X/160),(int)Floor(p.Y/160));
 static void Recycle<T>(Dictionary<(int,int),List<T>> cells,Stack<List<T>> spare){
  foreach(var bucket in cells.Values){bucket.Clear();spare.Push(bucket);}
  cells.Clear();
 }
 static void Insert<T>(Dictionary<(int,int),List<T>> cells,Stack<List<T>> spare,(int,int) key,T value){
  if(!cells.TryGetValue(key,out var bucket))cells[key]=bucket=spare.Count>0?spare.Pop():new List<T>(8);
  bucket.Add(value);
 }
 RRCar[] Collect(){
  if(pendingWrecks.Count!=0){ai.AddRange(pendingWrecks);pendingWrecks.Clear();}
  int count=ai.Count;
  foreach(var a in peers.Values)if(a.driving)count++;
  if(actors.Length!=count)actors=new RRCar[count];
  int k=0;
  foreach(var a in peers.Values)if(a.driving)actors[k++]=a.car;
  botsById.Clear();
  foreach(var b in ai){actors[k++]=b.car;botsById[b.car.id]=b;}
  if(actors.Length>=100){
   Recycle(nearby,spareViews);
   foreach(var c in actors)Insert(nearby,spareViews,ViewCell(Pos(c)),c);
  }
  return actors;
 }
 Bot OwnerOf(RRCar car){
  if(botsById.TryGetValue(car.id,out var b)&&b.car==car)return b;
  foreach(var item in ai)if(item.car==car){botsById[car.id]=item;return item;}
  return null;
 }
 ReadOnlySpan<RRCar> Neighbours(RRCar[] all,V pos,float range){
  if(all!=actors||all.Length<100)return all;
  visible.Clear();
  // These buckets are rebuilt every tick. Include a full tick of slack.
  var (x,y)=ViewCell(pos-new V(range+12));var (xx,yy)=ViewCell(pos+new V(range+12));
  for(int i=x;i<=xx;i++)for(int j=y;j<=yy;j++)if(nearby.TryGetValue((i,j),out var cell))visible.AddRange(cell);
  return System.Runtime.InteropServices.CollectionsMarshal.AsSpan(visible);
 }
 readonly record struct CarPose(V pos,float yaw);
 CarPose[] beforeCars=[];
 void SaveCarCentres(RRCar[] cars){
  if(beforeCars.Length<cars.Length)beforeCars=new CarPose[Math.Max(cars.Length,beforeCars.Length*2)];
  for(int i=0;i<cars.Length;i++)beforeCars[i]=new(Pos(cars[i]),cars[i].yaw);
 }
 void ResolveCars(RRCar[] cars,double time,CarPose[] centres=null){
  // A second and third sweep resolve stacked contacts after another car
  // pushed an earlier pair together. Cooldowns belong to pairs, not cars.
  for(int pass=0;pass<3;pass++){
   bool changed=false;
   Recycle(grid,spareCells);
   for(int k=0;k<cars.Length;k++){
    var car=cars[k];
    if(car.parked)continue;
    V p=Pos(car);
    var (x,y)=Cell(p-new V(6));var (xx,yy)=Cell(p+new V(6));
    for(int i=x;i<=xx;i++)for(int j=y;j<=yy;j++){
     if(!grid.TryGetValue((i,j),out var cell))continue;
     foreach(var n in cell){
      var other=cars[n];
      if(V.DistanceSquared(Pos(car),Pos(other))>36)continue;
      // The later passes are resolving penetration, not simulating travel.
      if(pass==0&&centres!=null
       ?CrashFrom(car,other,time,centres[k].pos-centres[n].pos,centres[k].yaw,centres[n].yaw)
       :Crash(car,other,time))changed=true;
     }
    }
    Insert(grid,spareCells,Cell(Pos(car)),k);
   }
   if(!changed)break;
  }
 }
}
