using V=System.Numerics.Vector2;
sealed partial class Host {
 // Separate human-vs-human rules from civilian, AI and wreck overrides.
 // These are normal contacts with the production separation/impulse solver.
 void TestSwitches(){
  int n=0;
  for(int scenario=0;scenario<4;scenario++){
   foreach(bool physical in new[]{false,true})
   foreach(bool damage in new[]{false,true}){
    int u=2*n+1,v=u+1;
    using var left=new Link();using var right=new Link();
    var a=new RRCar{id=u,x=15000,z=15010,speed=10,race=scenario>0?1:0};
    var b=new RRCar{id=v,x=15000,z=15014,race=scenario==1?1:scenario==2?2:0};
    foreach(var c in new[]{a,b}){
     peers[c.id]=new(){car=c,p=new(){id=c.id},link=c==a?left:right,driving=true};
     if(c.race>0)games[c.race]=new(){id=c.race,rules=new(){allowRamming=false}};
    }
    cfg.playerCollision=cfg.sameRaceCollision=cfg.crossRaceCollision=cfg.roamRaceCollision=!physical;
    cfg.damageFree=cfg.damageSame=cfg.damageCross=cfg.damageMixed=!damage;
    switch(scenario){
     case 0:cfg.playerCollision=physical;cfg.damageFree=damage;break;
     case 1:cfg.sameRaceCollision=physical;cfg.damageSame=damage;break;
     case 2:cfg.crossRaceCollision=physical;cfg.damageCross=damage;break;
     case 3:cfg.roamRaceCollision=physical;cfg.damageMixed=damage;break;
    }
    bool touched=Crash(a,b,100+n);
    if(touched!=physical||(a.hp<1)!=(physical&&damage)||(b.hp<1)!=(physical&&damage)||
       (a.speed<10)!=physical||(b.speed>0)!=physical||(b.z-a.z>4.01f)!=physical)
     throw new Exception($"Contact flags scene={scenario} collision={physical} damage={damage} hp={a.hp}/{b.hp} v={a.speed}/{b.speed} gap={b.z-a.z}");
    games.Clear();peers.Clear();n++;
   }
  }
  cfg.playerCollision=cfg.sameRaceCollision=cfg.crossRaceCollision=cfg.roamRaceCollision=true;
  cfg.damageFree=cfg.damageCross=cfg.damageMixed=false;cfg.damageSame=true;
  RequireDrive(n==16,"human collision and independent damage switches "+n+"/16");
 }
 void TestPinned(){
  ai.Clear();var road=TestStreet();
  var lead=TestDriver(road,2,20,0,0,24);var other=TestDriver(road,2,24,0,0,0);
  var p=Pos(other.car);var spec=Specs(other.car);
  var wall=new RRPoint{id=-1,x=p.X,z=p.Y+spec.wheelbase*.5f+.95f+.5f,w=12,h=.5f};
  var at=Cell(p);
  var previous=solids.GetValueOrDefault(at);
  solids[at]=[wall];
  var list=Collect();
  for(int i=0;i<6;i++)ResolveCars(list,20+i/60d);
  float gap=other.car.z-lead.car.z;
  RequireDrive(other.car.z<=p.Y+.025f&&gap>=Specs(lead.car).half+spec.half-.01f&&lead.car.hp<1&&other.car.hp<1,
   $"pinned to wall gap={gap:F3} moved={other.car.z-p.Y:F3}");
  if(previous==null)solids.Remove(at);else solids[at]=previous;
  ai.Clear();
 }
}
