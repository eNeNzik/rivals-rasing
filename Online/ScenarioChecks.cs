using V=System.Numerics.Vector2;
using static System.MathF;

sealed partial class Host {
 void TestMoulds(){
  int tested=0;
  foreach(var (name,mould) in debrisTemplates){
   foreach(float yaw in new[]{0f,74f,137f,274f}){
    float heading=yaw+47;
    var outline=new DebrisOutline(mould,heading,yaw);
    var part=new Loose{outline=outline,root=new V(3156,-5007),tip=Dir(yaw)};
    foreach(float lean in new[]{0f,.411f,.963f,PI*.5f}){
     // The local vertical maps onto the direction of fall at full lean.
     outline.Project(part,lean);
     float elevation=name switch{"lamp" or "citylamp"=>3.79f,"trafficlamp"=>2.57f,"marker"=>.543f,
      "loungers"=>1.23f,"sign"=>1.23f,"bend"=>1.114f,"speed"=>1.673f,_=>.474f};
     var pivot=part.root+part.tip*(Sin(lean)*elevation);
     if(!BodyMeets(pivot,V.UnitY,.062f,.067f,part))throw new Exception("shaft "+name+" "+lean);
     if(BodyMeets(part.centre+Right(part.tip)*(part.width+.216f),part.tip,.062f,.067f,part))
      throw new Exception("wide margin "+name);
     if(name=="sign"&&lean>1.57f&&BodyMeets(pivot+Right(part.tip)*.456f,part.tip,.02f,.028f,part))
      throw new Exception("phantom sign shoulder");
     tested++;
    }
   }
  }
  Console.WriteLine($"MOULD_PASS shapes={debrisTemplates.Count} projections={tested}");
 }
 internal void TestParts(){
  TestMoulds();
  RRPoint[] places=world.objects.Where(o=>!string.IsNullOrEmpty(o.kind)).ToArray();
  var car=new RRCar{kind=2,id=-999,model=0,speed=32};
  foreach(var o in places.GroupBy(o=>o.kind).SelectMany(group=>group.Take(40)))Topple(o,V.UnitY,30,car,0);
  int count=movingParts.Count;
  if(count<320||count!=places.GroupBy(o=>o.kind).Sum(g=>Min(40,g.Count()))||broken.Count!=count)throw new Exception("missing destructible type");
  for(int k=1;k<=90;k++)DebrisStep(1f/60,k/60d);
  if(movingParts.Count!=0||broken.Values.Any(s=>!s.state.sleeping))throw new Exception("parts did not settle");
  changes.Clear();
  for(int k=91;k<=120;k++)DebrisStep(1f/60,k/60d);
  if(changes.Count!=0)throw new Exception("sleep activity");
  var lamp=broken.Values.First(part=>part.state.kind=="lamp"&&!Solid(part.centre));
  V centre=lamp.centre;
  if(!FallenAt(centre+V.UnitY*3,V.UnitX,1.8f,.85f))throw new Exception("shaft missing");
  var nextCar=new RRCar{id=-1000,speed=24,kind=1};
  PushParts(centre-V.UnitX*.25f,V.UnitX,V.UnitX,24,nextCar,Specs(nextCar),2);
  if(!lamp.moving||nextCar.speed>=24)throw new Exception("no second push");
  for(int k=1;k<=180;k++)DebrisStep(1f/60,2+k/60d);
  if(lamp.moving||V.Distance(centre,lamp.centre)<1||broken.Count!=count)throw new Exception("reactivation displacement");
  Console.WriteLine($"PARTS count={count} spatialCells={debrisCells.Count} secondMove={V.Distance(centre,lamp.centre):F2} active={movingParts.Count}");
 }
 internal (int id,V start,V end) StagePole(int id,int view,int pole=-1){
  lock(gate){
   var obj=pole>=0?world.objects[pole]:world.objects.First(o=>o.kind=="lamp"&&o.x>10&&o.x<3000&&Abs(o.z)<1500&&
    !Obstacles(Pos(o)).Any(o2=>o2!=o&&Touches(Pos(o),o2,12)));
   V centre=pole==-1?Pos(obj):broken[pole].centre;
   V dir=pole==-1?V.UnitY:V.UnitX;
   V start=centre-dir*6,end=centre+dir*3;
   var driver=peers[id];driver.shield=0;
   Jump(driver,start.X,start.Y,Yaw(dir),"test");
   driver.credit=13;
   var other=peers[view];other.shield=0;
   Jump(other,centre.X-16,centre.Y-8,0,"test");
   return (obj.id,start,end);
  }
 }
 internal void WatchNear(int id,int pole,bool near){
  lock(gate){
   var p=Pos(world.objects[pole]);
   var a=peers[id];a.shield=0;
   Jump(a,p.X+(near?30:1900),p.Y-30,0,"test");
  }
 }
 internal RRDebris ReadPart(int id){
  lock(gate)return broken[id].state;
 }
}
static partial class NetChecks {
 static async Task TestSharedObjects(){
  using(var test=new Host(new(){bind="127.0.0.1",port=0,racers=0,civilians=0})){
   test.TestParts();Check(true,"320 or more simultaneous objects, idle, shaft contact and second wake");
  }
  using var host=new Host(new(){bind="127.0.0.1",port=0,racers=0,civilians=0});
  var loop=host.Run();
  try{
   var (a,u)=await Join(host,new(),1);using var driver=a;
   var (b,v)=await Join(host,new(),2);using var viewer=b;
   await Drive(a);await Drive(b);
   var first=host.StagePole(u.id,v.id);
   async Task Hit(V end){
    var start=await Until(a,"jump");
    await a.Write(new(){op="move",epoch=start.epoch,seq=start.epoch,x=end.X,z=end.Y,yaw=start.yaw,hp=start.hp,speed=21});
    var impact=await Until(a,"loose");
    if(impact.amount>=1||impact.amount<=0)throw new Exception("missing prop impulse");
   }
   async Task<RRDebris> Rest(Link link,int after=0){
    var msg=await Until(link,"prop",m=>m.props.Any(p=>p.id==first.id&&p.sleeping&&p.revision>after));
    return msg.props.Single(p=>p.id==first.id);
   }
   await Hit(first.end);
   var own=await Rest(a);var remote=await Rest(b);
   Check(Wire.Encode(own)==Wire.Encode(remote)&&Wire.Encode(own)==Wire.Encode(host.ReadPart(first.id)),"settled lamp common to both clients and server");
   var (c,w)=await Join(host,new(),3);using var late=c;
   await Drive(c);host.WatchNear(w.id,first.id,true);
   var known=await Rest(c);
   Check(Wire.Encode(known)==Wire.Encode(own),"late arrival gets resting object without replay");
   host.WatchNear(w.id,first.id,false);await Until(c,"jump",m=>m.x>own.x+1000);
   var second=host.StagePole(u.id,v.id,first.id);
   await Hit(second.end);
   var moved=await Rest(b,own.revision);
   host.WatchNear(w.id,first.id,true);
   var revisited=await Rest(c,own.revision);
   Check(Wire.Encode(moved)==Wire.Encode(revisited)&&MathF.Abs(moved.x-own.x)>1,"second hit across shaft and re-entering observer");
  }finally{host.Stop();await loop;}
 }
}
