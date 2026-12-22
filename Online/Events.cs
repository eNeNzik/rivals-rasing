using System.Numerics;
using static System.Math;
sealed partial class Host {
 sealed class Race {
  public int id,finished;
  public float gridShift;
  public RaceRules rules;
  public double close,start;
  public bool sealedGrid,formed;
  public float run;
  public double rollStamp;
  public readonly List<Entrant> rows=new();
  public HashSet<int> players=new();
 }
 readonly Dictionary<int,Race> games=new();
 readonly Dictionary<int,double> available=new();
 bool Waiting(Peer a)=>a.car.race!=0&&games[a.car.race].start>Now;
 void Create(Peer a,int id){
  if(id<1||id>world.courses.Length||a.car.race!=0||!perms.Has(a.p.id,"race.create"))return;
  var path=world.courses[id-1];var opts=rules[path.title];
  if(!opts.enabled){a.Tell("EVENT DISABLED");return;}
  if(games.ContainsKey(id)){a.Tell("EVENT BUSY");return;}
  double delay=available.GetValueOrDefault(id)-Now;
  if(delay>0){a.Send(new(){op="text",text="EVENT COOLDOWN",sec=(float)delay});return;}
  // The lead grid slot can lie ahead of the original trigger. Only the
  // server can grant a brief retry there after an empty pre-start grid.
  bool retry=a.retryCourse==id&&Now<a.retryUntil&&Vdist(a,a.retryGrid)<=7;
  if((Mask(a)&path.need)!=path.need){a.Tell("EVENT LOCKED");return;}
  if(!retry&&Vdist(a,Point(path,0))>27||Abs(a.car.speed)>2){a.Tell("STOP AT START");return;}
  var game=games[id]=new(){id=id,close=Now+opts.invitationTime,start=Now+opts.invitationTime+opts.startCountdown+(opts.animateGrid?RRGrid.Duration:0),rules=opts};
  game.gridShift=ReserveStart(path,a,opts);
  if(game.gridShift>0)Log($"grid shift route={id} metres={game.gridShift:F1}");
  Join(a,id,true);
  if(games[id].players.Count==0){Log($"race unavailable route={id} player=#{a.p.id}");games.Remove(id);return;}
  Log($"race create route={id} player=#{a.p.id}");
  foreach(var u in peers.Values.Where(x=>x.driving&&x.car.race==0&&!x.invited.Contains(id))){
   u.invited.Add(id);
   u.Send(new(){op="invite",name=a.p.name,n=id,k=Min(opts.maxParticipants,opts.maxPlayers),sec=opts.invitationTime});
  }
 }
 static float Vdist(Peer a,Vector2 point)=>Vector2.Distance(Pos(a.car),point);
 // On T junctions a line extended *behind* the start runs off the
 // asphalt. Use actual course metres, leaving the first gate clear.
 const float RowSpacing=6.4f;
 int GridRows(RRPath path){
  int roadRows=1+(int)(Max(0,streets[path].distance[path.gates[1]]-12)/RowSpacing);
  // Two spare rows for occupied slots. Configuration may be int.MaxValue.
  return (int)Min(roadRows,((long)rules[path.title].maxParticipants+1)/2+2);
 }
 float GridMetres(RRPath path,int slot)=>(GridRows(path)-1-slot/2)*RowSpacing;
 (Vector2 pos,float yaw) Grid(RRPath path,int slot,float shift=0){
  Vector2 mid=streets[path].At(GridMetres(path,slot)+shift,1,out var f,out _);
  return (mid+Right(f)*(slot%2==0?2.2f:-2.2f),Yaw(f));
 }
 int GridStripe(int race)=>(int)Round((GridMetres(world.courses[race-1],0)+games[race].gridShift+games[race].run+3.5f)*10);
 // Keep the original stripe whenever the regular rows have enough
 // room. Choose one shared offset BEFORE sending invitations. No one
 // already waiting is moved, even if another car arrives later.
 float ReserveStart(RRPath path,Peer owner,RaceRules rule){
  int eligible=peers.Values.Count(p=>p.driving&&p.car.race==0);
  int seats=Min(Min(rule.maxPlayers,rule.maxParticipants),Min(4,Max(1,eligible)));
  int seen=0,slots=GridRows(path)*2;
  for(int i=0;i<slots;i++){
   var cell=Grid(path,i);
   if(Vacant(owner.car,cell.pos,Dir(cell.yaw),.72f)&&++seen>=seats)return 0;
  }
  float best=0;
  float room=Min(96,streets[path].distance[path.gates[1]]-12-GridMetres(path,0));
  for(float shift=RowSpacing;shift<=room;shift+=RowSpacing){
   int free=0;
   // Look for adjacent free rows. Check both leading slots and
   // their paths up to the stripe, before accepting the new site.
   for(int i=0;i<Min(4,slots);i++){
    var cell=Grid(path,i,shift);
    var f=Dir(cell.yaw);
    if(!Allowed(owner,cell.pos)||!Vacant(owner.car,cell.pos,f,.72f)||
       i<2&&!Vacant(owner.car,cell.pos+3.5f*f,f,.72f))break;
    if(++free>seen){
     best=shift;seen=free;
     if(seen>=seats)return best;
    }
   }
  }
  return best;
 }
 // Back-pressure is per event, never a cap on human connections. Allow
 // several packs to leave normally. Don't keep feeding a blocked start.
 int GridFill(Race g,RRPath path){
  int requested=Min(g.rules.maxBots,g.rules.maxParticipants-g.players.Count);
  if(!g.rules.fillWithBots||requested<=0)return 0;
  int pack=Min(GridRows(path)*2,Min(g.rules.maxBots,g.rules.maxParticipants-g.rules.minPlayers));
  int outside=0,nearby=0;
  float area=GridMetres(path,0)+g.gridShift+35;
  foreach(var b in ai){
   if(b.origin!=g.id||b.retireAfter<=0||b.car.hp<=0)continue;
   outside++;
   if(b.car.speed<2&&Vector2.DistanceSquared(Pos(b.car),Point(path,0))<area*area)nearby++;
  }
  return Max(0,Min(requested,Min(6*pack-outside,2*pack-nearby)));
 }
 bool NextSpace(RRPath path,RRCar car,ref int cursor,out (Vector2 pos,float yaw) space,float shift=0){
  int last=GridRows(path)*2;
  while(cursor<last){
   space=Grid(path,cursor++,shift);
   if(Vacant(car,space.pos,Dir(space.yaw),.72f))return true;
  }
  space=default;return false;
 }
 void Join(Peer a,int n,bool owner=false){
  if(!games.TryGetValue(n,out var g)||a.car.race!=0||Now>=g.close||g.players.Count>=Min(g.rules.maxPlayers,g.rules.maxParticipants)||!owner&&!perms.Has(a.p.id,"race.join")){a.Tell("INVITATION CLOSED");return;}
  var path=world.courses[n-1];int slot=0;
  if(!NextSpace(path,a.car,ref slot,out var open,g.gridShift)){Log($"grid blocked route={n} player=#{a.p.id}");a.Tell("GRID BLOCKED");return;}
  var (pt,yaw)=open;
  if(!Allowed(a,pt))return;
  a.car.race=n;a.inviteHold=-1;a.invited.Clear();a.gate=1;g.players.Add(a.p.id);
  g.rows.Add(new(a.car,slot-1));
  if(g.rules.repairOnJoin){a.p.hp=a.car.hp=1;a.car.wear=a.p.wear=null;}
  Jump(a,pt.X,pt.Y,yaw,"grid");a.entryEpoch=a.epoch;
  a.Send(new(){op="grid",n=n,rank=g.players.Count,sec=(float)(g.start-Now),flag=g.rules.allowNitro});
 }
 void Cancel(Peer a,bool notify,bool finished=false,bool expired=false){
  if(a.car.race==0)return;
  int n=a.car.race;
  a.car.race=0;a.hold=-1;
  games.TryGetValue(n,out var g);
  bool reopen=notify&&!expired&&!finished&&g!=null&&g.players.Count==1&&Now<g.start;
  if(g!=null&&Now<g.start){a.car.speed=a.car.steering=0;a.car.braking=false;}
  if(reopen){
   a.retryCourse=n;a.retryUntil=Now+15;a.retryGrid=Pos(a.car);
  }
  if(notify){
   Log($"race cancel player=#{a.p.id} route={n} retry={reopen}");
   a.Send(new(){op="cancel",flag=expired,n=n,sec=reopen?15:0,listed=g!=null&&Now<g.start,x=a.car.x,z=a.car.z,yaw=a.car.yaw,tier=a.car.level});
  }
  if(g==null)return;
  g.players.Remove(a.p.id);g.rows.RemoveAll(row=>row.car==a.car);
  // Once nobody needs a result, the remaining drivers can follow their
  // current route independently. They never enter a later race's scores.
  if(g.players.Count==0)End(n,rollOut:finished);
 }
 void RevokeInvites(int n){
  foreach(var a in peers.Values){
   if(!a.invited.Remove(n))continue;
   if(a.invitedAt==n)a.inviteHold=-1;
   a.Send(new(){op="revoke",n=n});
  }
 }
 void End(int n,bool expired=false,bool rollOut=false){
  if(!games.Remove(n,out var g))return;
  bool started=g.finished>0||g.sealedGrid&&Now>=g.start;
  foreach(var id in g.players)Cancel(peers[id],true,expired:expired);
  RevokeInvites(n);
  int released=0;
  foreach(var b in ai)if(b.course==n){
   if(rollOut&&b.car.hp>0){
    b.course=b.car.race=0;b.start=0;b.finishing=true;b.planIn=0;
    b.retireAfter=Now+Max(180,streets[b.road].length/9);
   }else FreeDrive(b);
   released++;
  }
  // Closing invitations or a populated countdown is not a race start.
  // A real start (including a DNF) still honours the owner's cooldown.
  if(started&&g.rules.entryCooldown>0)available[n]=Now+g.rules.entryCooldown;
  else available.Remove(n);
  Log($"race close route={n} released={released} started={started} cooldown={(started?g.rules.entryCooldown:0)}");
 }
 void FreeDrive(Bot b){
  var car=b.car;
  b.course=car.race=0;b.finishing=false;b.start=0;b.retireAfter=Now+30;
  b.speed=21+(-car.id%9);b.passing=false;b.planIn=0;b.stuck=0;
  if(car.hp<=0)return;
  // Match the closest directed street and preserve each vehicle pose,
  // identity, speed and damage, including a car still on the grid.
  Vector2 p=Pos(car),forward=Dir(car.yaw);
  float best=float.MaxValue;
  foreach(var r in world.roads)for(int j=1;j<r.x.Length;j++){
   Vector2 start=Point(r,j-1),span=Point(r,j)-start;
   float length=span.LengthSquared();if(length<.001f)continue;
   var pt=start+span*Clamp(Vector2.Dot(p-start,span)/length,0,1);
   float distance=Vector2.DistanceSquared(pt,p);if(distance>=best)continue;
   float align=Vector2.Dot(Unit(span),forward);
   // The old sprint finishes coincide with the last sample of one
   // street and the first sample of another. Prefer pavement ahead,
   // otherwise SelectBranch can enter an arc already 12 m behind us.
   var road=streets[r];
   float at=road.distance[j-1]+Vector2.Distance(start,pt);
   float left=align<0?at:road.length-at;
   bool end=left<12&&Vector2.DistanceSquared(Point(r,0),Point(r,r.x.Length-1))>1;
   float cost=distance+48*(1-Abs(align))+(end?80+(12-left)*2:0);
   if(cost>=best)continue;
   best=cost;b.road=r;b.sign=align<0?-1:1;b.index=align<0?j-1:j;
   b.lane=r.width*.49f;b.offset=Vector2.Dot(p-pt,Right(Unit(span)*b.sign));
  }
 }
 void AdvanceRaces(double now){
  foreach(var g in games.Values.ToArray()){
   if(now<g.close)continue;
   var route=world.courses[g.id-1];
   if(!g.sealedGrid){
    g.sealedGrid=true;nextStorage=0;
    RevokeInvites(g.id);
    var r=g.rules;
    if(g.players.Count==0||g.players.Count<r.minPlayers){End(g.id);continue;}
    int count=GridFill(g,route);
    int slot=0;
    float top=g.players.Select(id=>peers[id].p).Average(p=>world.speed[p.car]*(1+.035f*p.level));
    for(int j=0;j<count;j++){
     var entrant=new RRCar{race=g.id,id=--serial,kind=2,model=j%world.racers.Length,name="Apex"+(-serial)};
     if(!NextSpace(route,entrant,ref slot,out var free,g.gridShift))break;
     entrant.x=free.pos.X;entrant.z=free.pos.Y;entrant.yaw=free.yaw;
     ai.Add(new(){road=route,course=g.id,origin=g.id,index=streets[route].Segment(GridMetres(route,slot-1)+g.gridShift,1),start=g.start,offset=slot%2==1?2.2f:-2.2f,lane=slot%2==1?2.2f:-2.2f,speed=TrafficPhysics.RacePace(r.botDifficulty,j,top),
      car=entrant});
     g.rows.Add(new(entrant,slot-1,ai[^1]));
    }
   }
   FormGrid(g,route,now);
   bool expired=route.deadline>0&&now>g.start+route.deadline;
   if(expired||route.deadline<=0&&now>g.start+Max(900,streets[route].length/12)||
      g.players.Count==0&&!ai.Any(b=>b.car.race==g.id&&b.car.hp>0))End(g.id,expired);
  }
 }
 static bool ThroughGate(RRCar car,RRPath path,int number,Vector2 before,Vector2 after){
  int node=path.gates[number];
  var point=Point(path,node);
  var delta=point-Point(path,node-1);
  if(RRGrade.Different(car.level,RRGrade.Floor(point.X,point.Y,delta.X,delta.Y)))return false;
  Vector2 d=after-before;
  float length=d.LengthSquared();
  if(length<.00001f)return false;
  float radius=path.Breadth(node)+1.35f;
  return TrafficPhysics.GateSweep(before.X,before.Y,after.X,after.Y,point.X,point.Y,
    radius,number==path.gates.Length-1,delta.X,delta.Y);
 }
 void CheckGate(Peer a,Vector2 before,Vector2 after){
  var g=games[a.car.race];var r=world.courses[g.id-1];
  if(r.deadline>0&&Now>g.start+r.deadline){End(g.id,true);return;}
  if(!ThroughGate(a.car,r,a.gate,before,after))return;
  if(++a.gate<r.gates.Length)return;
  int rank=++g.finished;
  int award=(int)Round(r.prize*(r.deadline>0||rank==1?1:rank==2?.7:rank==3?.45:.12)*(Local?1:g.rules.rewardMultiplier));
  a.p.cash+=award;
  Log($"race finish route={g.id} player=#{a.p.id} rank={rank} earned={award}");
  if(cfg.sharedMap)store.mask|=1L<<(g.id-1);else a.p.mask|=1L<<(g.id-1);
  Cancel(a,false,true);Persist(a);
  a.Send(new(){op="finish",n=g.id,rank=rank,amount=award,mask=Mask(a),sec=(float)(Now-g.start)});
 }
 void RaceUpdate(Peer a,Race g,double t){
  var path=world.courses[g.id-1];
  int k=path.gates[a.gate];int rank=1+g.finished;
  foreach(int id in g.players){
   var u=peers[id];if(u.gate>a.gate||u.gate==a.gate&&Vdist(u,Point(path,k))<Vdist(a,Point(path,k)))rank++;
  }
  int bots=0;
  foreach(var b in ai.Where(b=>b.car.race==g.id&&b.car.hp>0)){bots++;if(b.checkpoint>a.gate||b.checkpoint==a.gate&&Vector2.Distance(Pos(b.car),Point(path,k))<Vdist(a,Point(path,k)))rank++;}
  a.Send(new(){op="race",n=g.id,gate=a.gate,rank=rank,k=g.players.Count+bots+g.finished,sec=(float)(t-g.start),amount=(float)Max(0,g.close-t),flag=g.rules.allowNitro,
   cool=g.rules.animateGrid&&g.sealedGrid?(float)Max(0,g.close+RRGrid.Duration-t):0,
   v=GridStripe(g.id),stamp=t});
 }
}
