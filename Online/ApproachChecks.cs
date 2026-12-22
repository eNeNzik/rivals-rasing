using static System.MathF;
using V=System.Numerics.Vector2;
sealed partial class Host {
 void TestArrival(){
  using var link1=new Link();using var link2=new Link();
  int checkedCars=0,stages=0;float shortest=99,peak=0;
  for(int i=0;i<world.courses.Length+2;i++){
   ai.Clear();games.Clear();available.Clear();
   int n=1+i%world.courses.Length;
   var route=world.courses[n-1];var rule=new RaceRules();
   bool hazard=i==world.courses.Length;
   rule.animateGrid=i!=world.courses.Length+1;
   var g=games[n]=new(){id=n,rules=rule,close=5,start=5+(rule.animateGrid?RRGrid.Duration:0)+3};
   for(int slot=0;slot<2;slot++){
    int id=91+slot;var spot=Grid(route,slot);
    var guest=peers[id]=new Peer{link=slot==0?link1:link2,p=new(){id=id,mask=long.MaxValue},driving=true,
     car=new(){id=id,kind=0,model=slot,race=n,yaw=spot.yaw}};
    Place(guest.car,spot.pos);g.players.Add(id);
    g.rows.Add(new(guest.car,slot));
   }
   if(hazard){
    var place=Grid(route,0,18);
    ai.Add(new(){car=new(){id=--serial,x=place.pos.X,z=place.pos.Y,kind=3,hp=0,yaw=place.yaw}});
   }
   AdvanceRaces(g.close);
   float duration=rule.animateGrid?RRGrid.Duration:0;
   if(g.rows.Count!=6)throw new Exception($"Line-up {n}: {g.rows.Count}");
   var start=g.rows.Select(row=>Pos(row.car)).ToArray();
   var prev=start.ToArray();int hz=30;
   for(int k=1;k<=(int)((duration+.72f)*hz);k++){
    AdvanceRaces(g.close+k/(double)hz);
    for(int j=0;j<g.rows.Count;j++){
     var row=g.rows[j];var car=row.car;var p=Pos(car);var spec=Specs(car);
     float step=V.Distance(prev[j],p);prev[j]=p;peak=Max(peak,step*hz);
     if(!float.IsFinite(p.X+p.Y+car.yaw+car.speed+car.steering)||step>.53f||car.speed>14.1f||car.hp<1)
      throw new Exception($"Line-up speed course={n} car={j} m={step} speed={car.speed}");
     for(int l=0;l<j;l++){
      var other=g.rows[l].car;var shape=Specs(other);
      if(BoxesMeet(p-Pos(other),Dir(car.yaw),spec.half,spec.width,Dir(other.yaw),shape.half,shape.width))
       throw new Exception($"Entry overlap {j}/{l} course={n}");
     }
    }
   }
   float minimum=99;
   for(int k=0;k<g.rows.Count;k++){
    var row=g.rows[k];var car=row.car;
    float movement=V.Distance(start[k],Pos(car));
    minimum=Min(minimum,movement);
    if(car.speed!=0||car.steering!=0||!rule.animateGrid&&movement>.001||
     row.bot==null&&(peers[car.id].p.x!=car.x||peers[car.id].p.z!=car.z))
     throw new Exception("Line-up final pose "+n);
    checkedCars++;
   }
   if(rule.animateGrid){
    if(hazard){
     RequireDrive(g.run>6&&g.run<16&&minimum>=5,"obstructed approach shortens safely");
    }else{
     shortest=Min(shortest,minimum);stages++;
     if(minimum<5)Console.WriteLine($"SHORT_ROLL {n} m={minimum:F2} run={g.run:F2}");
    }
    if(GridStripe(n)*.1f>streets[route].distance[route.gates[1]]-8)throw new Exception("beyond gate "+n);
   }
   peers.Remove(91);peers.Remove(92);
  }
  ai.Clear();games.Clear();
  RequireDrive(shortest>=5,$"GRID_ROLL_PASS courses={stages} bodies={checkedCars} minTravel={shortest:F2} peak={peak:F1}");
 }
}
