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
   // Lungomare turns south beyond the wreck. Record each distinct
   // crossing once, even after a released driver takes the next exit.
   HashSet<int> released=new();
   int passed=0;bool backed=false;int ticks=0,traceTick=0;
   for(int i=1;i<=60*hz;i++){
    Tick(1f/hz,i/(double)hz);
    ticks=i;backed|=group[1].car.reverse;
    if(group[1].car.hp<spots[1].life&&ticks>1&&traceTick==0){
     traceTick=i;
     foreach(var vehicle in group.Where(b=>V.Distance(Pos(b.car),Pos(group[1].car))<9))
      Console.WriteLine($"QUEUE_CONTACT tick={i} hz={hz} car={vehicle.car.id} pos={Pos(vehicle.car)} speed={vehicle.car.speed:F2} yaw={vehicle.car.yaw:F1} side={vehicle.offset:F2} aim={vehicle.avoid:F1} leader={vehicle.response.leader} limit={vehicle.limit:F2} phase={vehicle.passing}");
    }
    foreach(var b in group)if(b.car.z>560&&b.car.hp>0&&V.Distance(Pos(b.car),Pos(group[0].car))>23)released.Add(b.car.id);
    passed=released.Count;
    if(passed==count-1)break;
   }
   float losses=group.Select((b,i)=>Max(0,spots[i].life-b.car.hp)).Sum();
   Console.WriteLine(FormattableString.Invariant($"RETURN_QUEUE hz={hz} released={passed}/{count-1} seconds={ticks/(double)hz:F2} reversed={backed} leadHp={group[1].car.hp:F3} damaged={losses:F3}"));
   if(passed!=count-1||!backed||losses>0){
    foreach(var b in group.Skip(1).Where(x=>!released.Contains(x.car.id)))DescribeApproach(b,hz,ticks/(double)hz);
    failures++;
   }
  }
  ai.Clear();impacts.Clear();
  RequireDrive(failures==0,"recover space in front of a disabled car");
 }
 // Aim the first two substeps at the near and far edges of a bumper.
 // A minimum-penetration normal alone selects the side after a deep
 // frontal overlap at 60 Hz. A low outer tick must not mask that error.
 void TestSpeedPairs(){
  var street=TestStreet();
  var models=world.racers.Select((s,i)=>(spec:s,model:i,kind:2))
    .Concat(world.traffic.Select((s,i)=>(spec:s,model:i,kind:1))).ToArray();
  int failures=0,attempt=0;
  foreach(int hz in new[]{10,30,90}){
   int cases=0,through=0,missed=0,light=0;float step=1f/hz;
   foreach(var a in models)foreach(var b in models)foreach(int yaw in new[]{0,90,180}){
    ai.Clear();impacts.Clear();cases++;attempt++;
    float reach=a.spec.half+(yaw==90?b.spec.width:b.spec.half);
    var first=TestDriver(street,a.kind,20,0,0,a.spec.speed);
    var second=TestDriver(street,b.kind,20+reach+2.25f,0,yaw,yaw==180?b.spec.speed:0);
    var u=first.car;var v=second.car;
    u.model=a.model;v.model=b.model;
    if(yaw!=180)second.start=double.MaxValue;
    float left=u.hp,right=v.hp;
    for(int stepNo=1;stepNo<=Ceiling(hz*.14f);stepNo++){
     Tick(step,attempt+stepNo/(double)hz);
     if(u.hp<left||v.hp<right)break;
    }
    if(u.z>=v.z)through++;
    if(u.hp>=left||v.hp>=right||u.wear==null||v.wear==null||
      (u.hp==0&&u.burnUntil<=0)||(v.hp==0&&v.burnUntil<=0))missed++;
    if(yaw==180&&a.spec.speed+b.spec.speed>80&&(u.hp>0||v.hp>0))light++;
   }
   Console.WriteLine($"SPEED_PAIRS hz={hz} pairs={cases} crossed={through} missed={missed} glancing={light}");
   failures+=through+missed+light;
  }
  ai.Clear();impacts.Clear();
  RequireDrive(failures==0&&attempt>0,"classify fast frontal, rear and side contacts for every body");
 }
 // Recorded poses after the twentieth pair of overlapping events.
 // Rebuild the same exit intent for the two cars against the stop line.
 // The recording did not include cosmetic details or original body IDs.
 void TestReturnFlow(){
  (int id,int guide,float x,float z,float yaw,float hp)[] captured=[
   (184,0,-801.97f,488.91f,101.9f,.783f),(185,0,-798.89f,487.91f,20.8f,.783f),
   (186,0,-803.85f,485.81f,38.6f,1),(195,0,-809.74f,482.28f,56.2f,1),
   (196,0,-816.29f,477.88f,54.2f,1),(197,0,-820.76f,474.80f,53,1),
   (198,0,-827.63f,469.96f,56,1),(1,0,-834.21f,465.19f,54.4f,.51f),
   (268,7,-815.97f,551.06f,-89.5f,.848f),(270,7,-816.67f,545.64f,-35.9f,1),
   (272,7,-813.81f,536.93f,10.2f,1),(273,7,-809.11f,532,10.6f,.841f),
   (274,7,-810.93f,539.66f,-62.7f,1),(275,7,-805.69f,531.63f,-65.7f,.841f)];
  int errors=0;
  foreach(int body in new[]{0,1,2,3})foreach(int guide in new[]{0,7})foreach(int hz in new[]{10,30,90}){
   ai.Clear();impacts.Clear();
   foreach(var row in captured.Where(u=>u.guide==guide)){
    var road=world.roads[guide];
    var p=new V(row.x,row.z);
    int k=Enumerable.Range(1,road.x.Length-1).MinBy(i=>V.DistanceSquared(Point(road,i),p));
    var bot=new Bot{index=k,road=road,lane=road.width*.49f,speed=22,
     car=new(){id=-row.id,model=row.id==1?0:(row.id-1+body)%4,kind=row.id==1?1:2,x=row.x,z=row.z,yaw=row.yaw,hp=row.hp}};
    ai.Add(bot);
    Navigate(bot,p);
    var j=bot.trip;
    if(guide==0&&row.id is 184 or 185){
     // Use the captured 0 -> 7 fork, even when a new street earlier on
     // the loop changes the runtime numbering of junctions.
     var turn=road.options.First(o=>o.target==7);
     j.next=streets[world.roads[7]];j.node=turn.node;j.direction=1;
     j.entry=turn.enter-11.5f;
     j.exit=10.7f;BuildCorner(bot);
    }
   }
   var members=ai.ToArray();
   int freed=0;float before=members.Sum(b=>b.car.hp);
   int ktime=0;float last=before;
   for(int i=1;i<=60*hz;i++){
    Tick(1f/hz,i/(double)hz);
    float health=members.Sum(b=>b.car.hp);
    if(last-health>.001f){
     foreach(var b in members)DescribeApproach(b,i,i/(double)hz);
     last=health;
    }
    freed=members.Count(b=>b.car.hp>0&&(guide==0?b.car.z>514||b.car.x>-770:b.car.z>570));
    ktime=i;
    if(freed==members.Length)break;
   }
   float loss=before-members.Sum(b=>b.car.hp);
   Console.WriteLine(FormattableString.Invariant($"PAIRED_EXIT guide={guide} body={body} hz={hz} freed={freed}/{members.Length} damage={loss:F3} time={ktime/(double)hz:F2}"));
   if(freed!=members.Length||loss>.001f){
    foreach(var b in members)DescribeApproach(b,hz,ktime/(double)hz);
    errors++;
   }
  }
  ai.Clear();impacts.Clear();
  RequireDrive(errors==0,"clear both crowded exits after a cancellation");
 }
 // Timed replay of the 20th withdrawal at the second course. The
 // outer car yielded to its own follower. Move the follower forward
 // in the same lane to exercise different clearances, with and
 // without the other lane available.
 void TestStalledShoulder(){
  (int id,int kind,int model,int index,float x,float z,float yaw,float hp)[] captured=[
   (32,1,1,11,-801.09f,523.70f,-393.8f,.510f),
   (290,2,0,9,-796.65f,517.01f,-32.3f,.781f),
   (294,2,0,15,-811.23f,529.30f,-24.5f,.639f),
   (295,2,1,12,-808.61f,520.66f,-17.7f,.540f),
   (296,2,2,14,-805.84f,530.45f,-29.0f,1),
   (297,2,3,16,-805.95f,536.99f,-88.7f,1),
   (298,2,0,6,-793.62f,510.82f,-31.3f,1),
   (299,2,1,8,-800.50f,513.21f,-32.6f,.628f),
   (300,2,2,3,-790.55f,505.58f,-28.4f,1),
   (301,2,3,4,-795.02f,504.68f,-31.9f,1)];
  int errors=0;
  foreach(bool opposite in new[]{false,true})foreach(int hz in new[]{10,30,90})foreach(float creep in new[]{0,.3f,.75f,1.15f}){
   ai.Clear();impacts.Clear();stored.Clear();storedCount=0;
   var road=world.roads[7];
   foreach(var x in captured){
    var bot=new Bot{index=x.index,road=road,lane=road.width*.49f,speed=x.kind==1?16:22,
     car=new(){id=-x.id,kind=x.kind,model=x.model,x=x.x,z=x.z,yaw=x.yaw,hp=x.hp}};
    if(x.id==296)Place(bot.car,Pos(bot.car)+Dir(x.yaw)*creep);
    bot.response.stopped=6;
    bot.response.frustration=6;
    bot.response.attempts=x.id is 299 or 301?2:0;
    ai.Add(bot);
    Navigate(bot,Pos(bot.car));
   }
   var members=ai.ToArray();
   if(opposite)ai.Add(new(){road=road,car=new(){id=-44,kind=1,model=3,x=-819.10f,z=538.95f,yaw=-212.6f,hp=0}});
   int freed=0,step=0;
   float health=members.Sum(b=>b.car.hp);
   for(step=1;step<=hz*60;step++){
    Tick(1f/hz,step/(double)hz);
    freed=members.Count(b=>b.car.hp>0&&b.car.z>570);
    if(freed==members.Length)break;
   }
   float loss=health-members.Sum(b=>b.car.hp);
   Console.WriteLine(FormattableString.Invariant($"SHOULDER_EXIT wreck={opposite} hz={hz} advance={creep:F2} freed={freed}/{members.Length} damage={loss:F3} time={step/(double)hz:F2}"));
   if(freed!=members.Length||loss>.001f){
    foreach(var b in members)DescribeApproach(b,hz,step/(double)hz);
    errors++;
   }
  }
  ai.Clear();impacts.Clear();
  RequireDrive(errors==0,"clear the shoulder in front of a waiting follower");
 }
 void TwoLevels(){
  int count=0;
  foreach(var site in RRGrade.Links){
   var p=new V(site.x,site.z);
   var high=new RRCar{kind=1,id=-301,model=0,yaw=90};
   var low=new RRCar{kind=2,id=-304,model=0,yaw=0};
   for(int j=-68;j<68;j++){
    V a=p+V.UnitX*(j*.5f),b=p+V.UnitY*(j*.5f);
    Place(high,a);Place(low,b);
    if(high.level!=1||low.level!=-1||Collision(high,low))
     throw new Exception($"flyover floor pair {site.major}/{site.minor} at {j}");
    if(WallContact(a,a+V.UnitX*.5f,V.UnitX,Specs(high),out _,out _,high.level)||
       WallContact(b,b+V.UnitY*.5f,V.UnitY,Specs(low),out _,out _,low.level))
     throw new Exception($"blocked passage {site.major}/{site.minor} at {j}");
    count++;
   }
   Place(high,p-V.UnitX*18);high.yaw=4;Place(high,p);
   if(high.level!=1)throw new Exception("Spin must stay on deck");
   Place(low,p-V.UnitY*22);low.yaw=99;Place(low,p);
   if(low.level!=-1||Collision(high,low))throw new Exception("Spun-through collision");
   var edge=p+V.UnitY*site.width;
   if(!WallContact(edge-V.UnitY,edge+V.UnitY*.47f,V.UnitX,Specs(high),out _,out _,1))
    throw new Exception("Missing flyover guard");
  }
  RequireDrive(count==272,"separate flyovers and lower roads through "+count+" simultaneous passes");
 }
 void TestSignalCycle(){
  var main=world.roads[1];var street=streets[main];
  var gate=main.options.First(t=>t.signal!=0&&Abs(street.At(t.enter,1,out _,out _).X-520)<1);
  foreach(int hz in new[]{10,30,90}){
   ai.Clear();float s=gate.enter-51;
   var p=street.At(s,1,out var f,out _)+Right(f)*main.width*.49f;
   var b=new Bot{road=main,index=street.Segment(s,1),sign=1,speed=14,lane=main.width*.49f,offset=main.width*.49f,
    car=new(){x=p.X,z=p.Y,yaw=Yaw(f),hp=.51f,speed=14,kind=1,id=--serial}};
   ai.Add(b);
   float max=0;double start=24.15-(gate.signal-1);
   for(int i=0;i<7*hz;i++){
    Tick(1f/hz,start+(i+1d)/hz);max=Max(max,b.car.x);
   }
   RequireDrive(max<508.18f&&max>501.2f&&b.car.speed<.25f,$"red light hz={hz} x={max} speed={b.car.speed}");
   for(int i=0;i<7*hz;i++)Tick(1f/hz,start+7+(i+1d)/hz);
   // A turn into either cross street is a departure as well. Require the
   // rear to clear the entire crossing on the actual outbound heading.
   var outlet=Pos(b.car)-street.At(gate.enter,1,out _,out _);
   RequireDrive(V.Dot(outlet,Dir(b.car.yaw))>16&&b.car.hp==.51f,$"green departure hz={hz} p={Pos(b.car)}");
  }
  ai.Clear();
 }
 internal void RunDriving(){
  TestSignalCycle();
  TwoLevels();
  TestSwitches();TestContacts();TestPinned();TestEscape();TestShoulder();TestService();TestFork();TestAlternate();TestPinnedLamp();TestBlockedWreck();TestSpeedPairs();TestReturnFlow();TestStalledShoulder();TestFerrovia();TestArrival();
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
