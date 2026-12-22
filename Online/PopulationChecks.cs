using V=System.Numerics.Vector2;
sealed partial class Host {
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
  Console.WriteLine("POPULATION_PASS");
 }
}
