using static System.MathF;
using V=System.Numerics.Vector2;

sealed partial class Host {
 static RRPath TestStreet(float width=5.2f)=>new(){
  width=width,x=Enumerable.Repeat(15000f,300).ToArray(),
  z=Enumerable.Range(0,300).Select(i=>15000f+i*4).ToArray()};
 Bot TestDriver(RRPath road,int kind,float along,float across,float angle,float speed,bool race=false){
  var b=new Bot{road=road,lane=road.width*.49f,offset=across,index=(int)(along/4)+1,speed=kind==1?15:race?43:23,
   car=new(){race=race?1:0,id=--serial,kind=kind,x=15000+across,z=15000+along,speed=speed,yaw=angle,hp=kind==1?.51f:1}};
  ai.Add(b);return b;
 }
 static void RequireDrive(bool result,string label){
  Console.WriteLine((result?"DRIVE_PASS ":"DRIVE_FAIL ")+label);
  if(!result)throw new Exception(label);
 }
 void TestContacts(){
  var road=TestStreet();
  foreach(var (label,angle,side,length) in new[]{("head",180f,0f,4.2f),("rear",0f,0f,4.1f),("side",90f,.15f,3.1f)}){
   ai.Clear();
   var a=TestDriver(road,2,20,0,0,33);
   var b=TestDriver(road,2,20+length,side,angle,angle==180?31:0);
   Collect();var ok=Crash(a.car,b.car,2);
   float u=a.car.hp,v=b.car.hp;
   Place(a.car,new(15000,15020));Place(b.car,new(15000+side,15020+length));
   a.car.speed=30;Crash(a.car,b.car,2.1);
   RequireDrive(ok&&u<1&&v<1&&u==a.car.hp&&v==b.car.hp&&a.car.wear!=null&&b.car.wear!=null,
    $"contact {label} hp={u:F3}/{v:F3} single damage");
  }
  ai.Clear();
  var lead=TestDriver(road,2,30,0,0,43);
  for(int i=1;i<=4;i++)TestDriver(road,1,30+i*3.4f,0,0,0);
  var field=Collect();
  for(int i=0;i<30;i++)ResolveCars(field,i/60d);
  float closest=float.MaxValue;
  for(int i=1;i<field.Length;i++)closest=Min(closest,field[i].z-field[i-1].z);
  RequireDrive(lead.car.hp<1&&field[1].hp<.51f&&closest>3.8f,$"five bodies push chain gap={closest:F3}");
  ai.Clear();
 }
 void TestEscape(){
  var road=TestStreet();
  foreach(int kind in new[]{1,2}){
   ai.Clear();var b=TestDriver(road,kind,60,2.5f,0,0);
   var behind=TestDriver(road,1,54,2.5f,0,12);
   var others=Collect();
   RequireDrive(!OrderReverse(b,others,4),"occupied reverse rejected class "+kind);
   behind.car.parked=true;
   RequireDrive(OrderReverse(b,others,3),"reverse planned class "+kind);
   for(int i=0;i<150;i++)DriveBot(b,others,1/60f,i/60d);
   RequireDrive(b.car.z<15059&&b.response.reverseLock>0&&!b.car.reverse&&b.backUp==0,
    $"finite reverse, hold-off and return to forward class {kind} pos={b.car.z}");
   ai.Clear();
   var follower=TestDriver(road,kind,20,2.54f,0,13);
   var player=new RRCar{id=1,kind=0,x=15002.54f,z=15072,speed=34,yaw=180};
   RRCar[] traffic=[follower.car,player];
   for(int i=0;i<10;i++)DriveBot(follower,traffic,1f/60,i/60d);
   RequireDrive(follower.response.evade<=0,"no instant evade class "+kind);
   for(int i=10;i<47;i++)DriveBot(follower,traffic,1f/60,i/60d);
   RequireDrive(follower.response.evade>0&&follower.car.yaw>0,"visible threat class "+kind);
   player.x=14997.46f;follower.response.evade=0;
   for(int i=47;i<130;i++)DriveBot(follower,traffic,1f/60,i/60d);
   RequireDrive(follower.response.evade<=0,"no evasive move for legal oncoming lane class "+kind);
  }
  ai.Clear();
 }
 // Two independent road guides share the same strip of pavement.
 // Reproduce the case where a driver would follow an opposing car in reverse.
 void TestFork(){
  int passed=0;
  foreach(var hz in new[]{10,30,90})foreach(var first in new[]{1,2})foreach(var second in new[]{1,2})
  foreach(var gap in new[]{5.5f,10f,74f}){
   ai.Clear();var north=TestStreet(6.6f);var south=TestStreet(6.6f);
   float lane=north.width*.49f;
   Array.Fill(south.x,15000+lane*2);
   var a=TestDriver(north,first,230,lane,0,gap>20?15:0);
   var b=TestDriver(south,second,230+gap,lane,180,gap>20?20:0);
   b.index--;b.sign=-1;
   var specA=Specs(a.car);var specB=Specs(b.car);
   int contacts=0,backing=0;float end=0;
   for(int k=0;k<25*hz;k++){
    Tick(1f/hz,(k+1d)/hz);
    if(a.car.reverse&&b.car.reverse)backing++;
    if(BoxesMeet(Pos(a.car)-Pos(b.car),Dir(a.car.yaw),specA.half,specA.width,Dir(b.car.yaw),specB.half,specB.width))contacts++;
    end=a.car.z-b.car.z;
    if(end>28)break;
   }
   if(end>28&&contacts==0&&backing==0&&a.car.hp==(first==1?.51f:1)&&b.car.hp==(second==1?.51f:1))passed++;
   else Console.WriteLine(FormattableString.Invariant($"FORK_FAIL hz={hz} a={first} b={second} gap={gap} end={end} backing={backing} overlaps={contacts} hp={a.car.hp},{b.car.hp}"));
  }
  ai.Clear();
  RequireDrive(passed==36,$"shared pavement and opposing reverse {passed}/36");
 }
 void TestService(){
  int services=0,total=0;
  foreach(var station in world.pumps)foreach(int kind in new[]{1,2}){
   ai.Clear();Street road=streets[world.roads[station.id]];
   int direction=Sign(station.h);float s=station.w-53*direction;
   V p=road.At(s,direction,out var along,out _)+Right(along)*(road.path.width*.49f);
   var b=new Bot{road=road.path,index=road.Segment(s,direction),sign=direction,speed=14,lane=road.path.width*.49f,
    car=new(){x=p.X,z=p.Y,yaw=Yaw(along),hp=.15f,speed=14,kind=kind,id=--serial}};
   ai.Add(b);var all=Collect();float closest=999;
   for(int k=0;k<420;k++){
    DriveBot(b,all,1f/60,k/60d);
    closest=Min(closest,V.Distance(Pos(station),Pos(b.car)));
    if(b.car.hp>.15f)break;
   }
   total++;
   if(b.car.hp>.15f)services++;
   else Console.WriteLine($"BYPASSED_PUMP road={station.id} kind={kind} d={closest:F2} turning={b.trip.bending} v={b.car.speed:F2}");
  }
  ai.Clear();
  RequireDrive(services==total,$"repair visits {services}/{total}");
 }
 void TestShoulder(){
  ai.Clear();
  var road=TestStreet();
  var s=TestDriver(road,2,20,2.54f,0,25,true);
  for(int i=-2;i<=2;i++)TestDriver(road,1,75,i*2.35f,0,0).car.hp=0;
  var cars=Collect();
  int dirt=0;float lateral=0,minDistance=999,minSpeed=999;
  for(int k=0;k<600;k++){
   DriveBot(s,cars,1f/60,k/60d);
   if(s.skill.dirt)dirt++;
   minSpeed=Min(minSpeed,s.car.speed);lateral=Max(lateral,Abs(s.offset));
   foreach(var other in cars)if(other!=s.car){
    var a=Specs(s.car);var b=Specs(other);
    V d=Pos(s.car)-Pos(other);minDistance=Min(minDistance,d.Length());
    if(BoxesMeet(d,Dir(s.car.yaw),a.half,a.width,Dir(other.yaw),b.half,b.width))
     throw new Exception($"Dirt bypass contact k={k} x={s.car.x:F2} z={s.car.z:F2} v={s.car.speed:F2} desired={s.avoid} yaw={s.car.yaw}");
   }
   if(s.car.z>15220)break;
  }
  RequireDrive(s.car.z>15140&&minSpeed>1&&dirt>0&&!s.skill.dirt&&Abs(s.offset-s.lane)<.55f,
   $"race shoulder vMin={minSpeed:F2} dirt={dirt} distance={s.car.z-15020:F2} closest={minDistance:F2} side={lateral:F2} lane={s.offset:F2}");
  ai.Clear();
 }
 // On the two short blocks just beyond the waterfront a stopped car
 // marks the exit of the second crossing. The free arm may be used only
 // after looking through the entire corner. A closed box must stay empty.
 void TestAlternate(){
  var road=world.roads[21];
  var arm=road.options.First(t=>t.target==35);
  var here=streets[road];var across=streets[world.roads[arm.target]];
  foreach(bool sealedBox in new[]{true,false})foreach(int kind in new[]{1,2}){
   ai.Clear();
   Bot Lane(Street on,float s,int direction,bool wreck){
    float lane=on.path.width*.49f;
    var pos=on.At(s,direction,out var f,out _)+Right(f)*lane;
    var driver=new Bot{car=new(){kind=kind,hp=wreck?0:kind==1?.51f:1,id=--serial,x=pos.X,z=pos.Y,yaw=Yaw(f)},
      road=on.path,index=on.Segment(s,direction),speed=16,lane=lane,offset=lane,sign=direction};
    ai.Add(driver);return driver;
   }
   var b=Lane(here,arm.enter-24,1,false);
   Navigate(b,Pos(b.car));
   b.trip.next=null;b.trip.node=-1;
   Lane(here,arm.enter+10,1,true);
   if(sealedBox)foreach(int side in new[]{-1,1})Lane(across,arm.exit+side*12,side,true);
   float dwell=0,fastest=0;
   for(int i=0;i<60*19;i++){
    Tick(1/60f,(i+1)/60d);
    if(b.car.speed<.1f)dwell+=1/60f;
    fastest=Max(fastest,b.car.speed);
    if(b.road==across.path&&Abs(b.trip.metres-arm.exit)>25)break;
   }
   bool did=sealedBox?b.road==road&&b.car.speed<.15f&&b.approach.toGate>10:b.road==across.path;
   RequireDrive(did&&b.car.wear==null&&fastest>2&&dwell>1.2f,
    $"alternate exit closed={sealedBox} class={kind} road={b.trip.road.id} wait={dwell:F2} pos={Pos(b.car)}");
  }
  ai.Clear();
 }
 void TestPinnedLamp(){
  var road=TestStreet();
  foreach(bool passing in new[]{false,true})foreach(int kind in new[]{1,2}){
   ai.Clear();
   var b=TestDriver(road,kind,20,passing?-2.55f:2.55f,0,0);
   if(passing){b.passing=true;b.avoid=-2.55f;b.clear=12;}
   var others=Collect();
   var part=new RRPoint{id=int.MaxValue,kind="lamp",x=14995,z=15023.5f};
   Topple(part,V.UnitX,8,new RRCar{id=-15},-2);
   DebrisStep(.2f,0);
   var shaft=broken[part.id];var initial=shaft.centre;
   for(int i=0;i<480;i++){
    DriveBot(b,others,1/60f,i/60d);DebrisStep(1/60f,i/60d);
    if(i==120)RequireDrive(b.car.z<15020.3f,"no instant pole push class "+kind);
   }
   float disp=V.Distance(initial,shaft.centre);
   RequireDrive(kind==1?disp<.01f:disp>.2f&&b.car.z>15030,$"boxed pole class {kind} passing={passing} shift={disp:F2} z={b.car.z}");
   broken.Remove(part.id);movingParts.Remove(shaft);debrisCells[shaft.cell].Remove(shaft);changes.Remove(shaft);
  }
  ai.Clear();
 }
 // Reconstruct the vectors at Costa Verde from a cancelled-race soak.
 // No private player data. Unknown models use the default model here.
 void TestBlockedWreck(){
  (int id,float x,float z,float yaw,float life)[] spots=[
   (3,-814.55f,543.33f,-51,0),(183,-809.75f,540.64f,-83.1f,.844f),
   (203,-819.95f,531.03f,17.4f,.713f),(204,-802.15f,526.24f,-50.6f,1),
   (205,-807.02f,532.85f,-48.8f,.843f),(209,-797.68f,519.63f,-62.6f,1),
   (216,-805.41f,528.68f,-3.8f,.843f),(217,-794.68f,514.70f,-57,1),
   (218,-801,521.11f,10,.74f),(223,-789.48f,516.83f,-9.9f,1)];
  var road=world.roads[7];
  int failures=0;
  foreach(int count in new[]{2,10})foreach(int hz in new[]{10,30,90}){
   ai.Clear();impacts.Clear();
   foreach(var row in spots.Take(count)){
    var p=new V(row.x,row.z);
    int index=Enumerable.Range(0,road.x.Length-1).MinBy(k=>V.DistanceSquared(p,Point(road,k)))+1;
    ai.Add(new Bot{road=road,lane=road.width*.49f,index=index,speed=23,
     car=new(){id=-row.id,x=row.x,z=row.z,yaw=row.yaw,hp=row.life,kind=row.life>0?2:3,burnUntil=row.life==0?20:0}});
   }
   var group=ai.ToArray();
   int passed=0;bool backed=false;int ticks=0;
   for(int i=1;i<=60*hz;i++){
    Tick(1f/hz,i/(double)hz);
    ticks=i;backed|=group[1].car.reverse;
    passed=group.Count(b=>b.car.z>560&&b.car.hp>0);
    if(passed==count-1)break;
   }
   float losses=group.Select((b,i)=>Max(0,spots[i].life-b.car.hp)).Sum();
   Console.WriteLine(FormattableString.Invariant($"RETURN_QUEUE hz={hz} released={passed}/{count-1} seconds={ticks/(double)hz:F2} reversed={backed} leadHp={group[1].car.hp:F3} damaged={losses:F3}"));
   if(passed!=count-1||!backed||losses>0){
    foreach(var b in group.Skip(1).Where(x=>x.car.z<=560))DescribeApproach(b,hz,ticks/(double)hz);
    failures++;
   }
  }
  ai.Clear();impacts.Clear();
  RequireDrive(failures==0,"recover space in front of a disabled car");
 }
 internal void RunDriving(){
  TestSwitches();TestContacts();TestPinned();TestEscape();TestShoulder();TestService();TestFork();TestAlternate();TestPinnedLamp();TestBlockedWreck();
 }
}
static partial class NetChecks {
 public static void ConflictChecks(){
  Sandbox("Conflict");
  using var host=new Host(new Options{port=0,bind="127.0.0.1",civilians=0,racers=0,emptyServer="always"});
  host.RunDriving();
  Console.WriteLine("CONFLICT_PASS");
 }
}
