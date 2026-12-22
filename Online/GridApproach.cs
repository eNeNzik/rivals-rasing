using static System.MathF;
using V=System.Numerics.Vector2;

sealed partial class Host {
 sealed class Entrant(RRCar car,int slot,Bot bot=null){
  public readonly RRCar car=car;
  public readonly int slot=slot;
  public readonly Bot bot=bot;
  public float travel,goal;
  public V target;
  public float yaw;
 }
 // Stagger departure by row. The lead pair reaches the stripe first.
 // The distance between successive rows in either lane never decreases
 // below the original grid spacing.
 static float ApproachFraction(int slot,float seconds){
  float lag=.82f*(1-Exp(-slot*.38f));
  return Ease((seconds-lag)/4.05f);
 }
 void FormGrid(Race g,RRPath course,double t){
  if(g.formed||!g.rules.animateGrid)return;
  // Test fixtures may fast-forward directly into the running phase.
  double rollEnd=g.start-g.rules.startCountdown;
  if(rollEnd-g.close<RRGrid.Duration-.01||t>=g.start){
   g.formed=true;return;
  }
  float elapsed=System.Math.Clamp((float)(t-g.close),0,RRGrid.Duration);
  if(g.rollStamp==0){
   g.rollStamp=g.close;
   float room=streets[course].distance[course.gates[1]]-12-GridMetres(course,0)-g.gridShift;
   // Reserve a common forward run. A single parked car or fallen mast
   // can shorten the run without sending a row off the actual road.
   for(float d=.6f;d<=Min(25.3f,room);d+=.6f){
    bool safe=true;
    foreach(var entry in g.rows){
     var cell=Grid(course,entry.slot,g.gridShift+d);
     if(!Vacant(entry.car,cell.pos,Dir(cell.yaw),.22f,convoy:g.id)||
        entry.bot==null&&!Allowed(peers[entry.car.id],cell.pos)){safe=false;break;}
    }
    if(!safe)break;
    g.run=d;
   }
   Log($"grid approach route={g.id} cars={g.rows.Count} run={g.run:F1}");
  }
  float dt=Max(.0001f,(float)(t-g.rollStamp));g.rollStamp=t;
  bool stop=elapsed>=RRGrid.Duration;
  for(int i=0;i<g.rows.Count;i++){
   var row=g.rows[i];var c=row.car;
   row.goal=g.run*ApproachFraction(row.slot,elapsed);
   var goal=Grid(course,row.slot,g.gridShift+row.goal);
   row.target=goal.pos;row.yaw=goal.yaw;
   // New traffic may enter during the approach. A stationary, protected
   // field is preferable to a forced displacement or a missed collision.
   var size=Specs(c);
   for(float d=row.travel;d<row.goal;){
    d=Min(d+.46f,row.goal);
    var next=Grid(course,row.slot,g.gridShift+d);
    if(!Vacant(c,next.pos,Dir(next.yaw),.15f,convoy:g.id)){
     HaltGrid(g);return;
    }
   }
   for(int k=i-1;k>=0;k--){
    var other=g.rows[k];
    if(V.DistanceSquared(goal.pos,other.target)>81)continue;
    var body=Specs(other.car);
    if(BoxesMeet(goal.pos-other.target,Dir(goal.yaw),size.half+.18f,size.width+.1f,Dir(other.yaw),body.half,body.width)){
     HaltGrid(g);return;
    }
   }
  }
  foreach(var row in g.rows){
   var c=row.car;
   float moved=V.Distance(row.target,Pos(c));
   float delta=Turn(row.yaw,c.yaw);
   row.travel=row.goal;c.yaw=row.yaw;
   c.steering=moved>.003f?System.Math.Clamp(Atan(Specs(c).wheelbase*delta*PI/(180*moved))*(180/PI),-29,29):0;
   c.speed=Min(14,moved/dt);c.braking=elapsed>2.8f;
   Place(c,row.target);
   if(row.bot!=null)row.bot.index=streets[course].Segment(GridMetres(course,row.slot)+g.gridShift+row.travel,1);
   else{
    var a=peers[c.id];a.p.yaw=c.yaw;a.heading=Dir(c.yaw);a.lastMove=a.lastInput=t;
   }
  }
  if(stop)HaltGrid(g);
 }
 void HaltGrid(Race g){
  g.formed=true;
  g.run=g.rows.Count>0?g.rows.Max(row=>row.travel):0;
  foreach(var row in g.rows){
   var c=row.car;c.speed=c.steering=0;c.braking=false;
  }
 }
}
