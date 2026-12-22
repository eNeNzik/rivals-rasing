using static System.MathF;
using V=System.Numerics.Vector2;
sealed partial class Host {
 sealed class Loose {
  public RRDebris state;
  public V root,tip,centre;
  public float width,half;
  public (int,int) cell;
  public int driver;
  public double cool;
  public bool moving;
 }
 // At most one body per destructible placement. Sleeping bodies have no
 // integration work and stay in the broad phase so they can be hit again.
 readonly Dictionary<int,Loose> broken=new();
 readonly Dictionary<(int,int),List<Loose>> debrisCells=new();
 readonly List<Loose> movingParts=new();
 readonly HashSet<Loose> changes=new();
 readonly List<RRDebris> page=new(256);
 RRSpec Specs(RRCar car)=>car.kind==1?world.traffic[car.model]:world.racers[car.model];
 static V Pos(RRDebris body)=>new(body.x,body.z);
 static float Extent(V f,float half,float width,V axis)=>half*Abs(V.Dot(axis,f))+width*Abs(V.Dot(axis,Right(f)));
 static bool BoxesMeet(V delta,V f,float half,float width,V g,float length,float radius){
  foreach(var axis in (ReadOnlySpan<V>)[f,Right(f),g,Right(g)])
   if(Abs(V.Dot(delta,axis))>Extent(f,half,width,axis)+Extent(g,length,radius,axis))return false;
  return true;
 }
 static bool BodyMeets(V p,V f,RRSpec box,RRPoint obj){
  if(obj.level!=0&&RRGrade.Different(obj.level,RRGrade.Floor(p.X,p.Y,f.X,f.Y)))return false;
  if(obj.h>0)return BoxesMeet(p-Pos(obj),f,box.half,box.width,Dir(obj.yaw),obj.h,obj.w);
  V d=p-Pos(obj);
  float x=Max(0,Abs(V.Dot(d,Right(f)))-box.width);
  float z=Max(0,Abs(V.Dot(d,f))-box.half);
  return x*x+z*z<=obj.w*obj.w;
 }
 static bool BodyMeets(V p,V f,float half,float width,Loose body)=>
  BoxesMeet(p-body.centre,f,half,width,body.tip,body.half,body.width);
 bool FallenAt(V p,V f,float half,float width){
  if(broken.Count==0)return false;
  var (x,y)=Cell(p);
  for(int i=x-1;i<=x+1;i++)for(int j=y-1;j<=y+1;j++){
   if(!debrisCells.TryGetValue((i,j),out var list))continue;
   foreach(var part in list)if(BodyMeets(p,f,half,width,part))return true;
  }
  return false;
 }
 void UpdatePart(Loose body,double now,bool fresh=false){
  var s=body.state;
  float t=System.Math.Clamp((float)((now-s.born)/s.duration),0,1);
  float span=Min(1,t*t*1.7f)*PI/2;
  body.root=Pos(s);body.tip=Dir(s.yaw);
  float length=s.kind switch{"lamp"=>9.64f,"citylamp"=>7.44f,"trafficlamp"=>4.591f,"speed"=>2.86f,"marker"=>.99f,"sign"=>2.89f,"loungers"=>2.36f,_=>1.08f};
  body.width=s.kind switch{"lamp" or "citylamp" or "trafficlamp"=>.24f,"speed"=>.418f,"marker"=>.11f,"sign"=>.54f,"bench"=>1.05f,"bin"=>.32f,_=>1.52f};
  body.half=Max(.15f,length*.5f*Sin(span));
  body.centre=body.root+body.half*body.tip;
  (int,int) key=Cell(body.centre);
  if(fresh||key!=body.cell){
   if(!fresh){
    var list=debrisCells[body.cell];list.Remove(body);if(list.Count==0)debrisCells.Remove(body.cell);
   }
   body.cell=key;
   if(!debrisCells.TryGetValue(key,out var cell))debrisCells[key]=cell=new();
   cell.Add(body);
  }
  s.stamp=now;s.revision++;
  changes.Add(body);
 }
 void Wake(Loose item){
  if(item.moving)return;
  item.moving=true;item.state.sleeping=false;movingParts.Add(item);
 }
 void Topple(RRPoint obj,V dir,float speed,RRCar driver,double now){
  bool heavy=obj.kind.EndsWith("lamp",StringComparison.Ordinal);
  var state=new RRDebris{id=obj.id,kind=obj.kind,x=obj.x,z=obj.z,yaw=Yaw(dir),born=now,
   duration=heavy?1.06f:.65f,arc=heavy?.4f:Min(2,speed*.063f)};
  var body=new Loose{driver=driver.id,cool=now+.45,state=state};
  broken.Add(obj.id,body);Wake(body);UpdatePart(body,now,true);
 }
 void DebrisStep(float dt,double now){
  for(int i=movingParts.Count-1;i>=0;i--){
   var body=movingParts[i];var s=body.state;
   double time=System.Math.Max(s.stamp,now);
   float step=Min(dt,(float)(time-s.stamp));
   if(step<=0)continue;
   float u=System.Math.Clamp((float)((time-s.born)/s.duration),0,1);
   float old=System.Math.Clamp((float)((s.stamp-s.born)/s.duration),0,1);
   V v=new(s.vx,s.vz);
   float speed=v.Length();
   V next=speed<.001f?V.Zero:v*Max(0,1-step*(s.Heavy?9:12)/speed);
   V delta=(v+next)*(.5f*step)+Dir(s.yaw)*((u-old)*(2-u-old)*s.arc*2.8f);
   V dest=Pos(s)+delta;
   if(delta.LengthSquared()>.00001f&&Solid(dest)&&!Solid(Pos(s))){
    delta=V.Zero;next=V.Zero;s.omega*=-.25f;
   }
   s.x+=delta.X;s.z+=delta.Y;s.vx=next.X;s.vz=next.Y;
   float dy=s.omega*step;
   s.yaw+=dy;s.twist+=dy;
   s.omega=CopySignSafe(Max(0,Abs(s.omega)-step*95),s.omega);
   if(next==V.Zero&&Abs(s.omega)<.05f&&u>=1){
    s.sleeping=true;s.omega=0;
    body.moving=false;movingParts.RemoveAt(i);
   }
   UpdatePart(body,time);
  }
 }
 static float CopySignSafe(float value,float sign)=>sign<0?-value:value;
 // Apply the same braking impulse as the single-player object. Only the
 // server changes damage. The notification is for the local velocity/cue.
 void PropImpact(RRCar car,V normal,bool heavy,bool upright,float speed){
  float factor=upright?(heavy?.79f:.95f):car.id>0?(heavy?.83f:.94f):(heavy?.91f:.97f);
  car.speed*=factor;
  float loss=heavy&&upright&&speed*.42f>=3.8f?TrafficPhysics.ImpactLoss(speed*.42f):0;
  if(loss>0)Stamp(car,normal,Specs(car).wheelbase*.5f,Min(1,speed/68),Max(0,car.hp-loss));
  if(car.id>0){
   var a=peers[car.id];
   a.Send(new(){op="loose",x=normal.X,z=normal.Y,amount=factor,speed=speed,hp=Max(0,a.p.hp-loss),epoch=a.epoch});
   if(loss>0)Hurt(a,loss,true);
  }else if(loss>0)car.hp=Max(0,car.hp-loss);
 }
 void PushParts(V p,V f,V dir,float speed,RRCar c,RRSpec spec,double now){
  if(broken.Count==0)return;
  var (x,y)=Cell(p);
  for(int i=x-1;i<=x+1;i++)for(int j=y-1;j<=y+1;j++){
   if(!debrisCells.TryGetValue((i,j),out var list))continue;
   foreach(var body in list){
    var s=body.state;
    if((body.driver==c.id&&now<body.cool)||!BodyMeets(p,f,spec.half,spec.width,body))continue;
    V rel=body.centre-p;
    if(V.Dot(rel,dir)<-.1f)continue;
    float sideways=System.Math.Clamp(V.Dot(rel,Right(dir))*.48f,-1,1);
    V kick=Unit(dir+Right(dir)*(sideways*.92f))*Min(speed*(s.Heavy?.44f:.67f),s.Heavy?12:17);
    body.driver=c.id;body.cool=now+.28;
    s.vx=kick.X;s.vz=kick.Y;
    s.omega=System.Math.Clamp((sideways+V.Dot(Right(body.tip),dir))*speed*3,-140,140);
    Wake(body);s.stamp=now;s.revision++;changes.Add(body);
    PropImpact(c,-dir,s.Heavy,false,speed);
    if(c.parked)return;
   }
  }
 }
 void Props(V from,V to,RRCar c,double now){
  float dist=V.Distance(from,to);
  if(dist<.0001f)return;
  var box=Specs(c);
  int n=(int)Ceiling(dist/.65f);
  V f=Dir(c.yaw),dir=Unit(to-from);
  for(int i=1;i<=n;i++){
   var pt=V.Lerp(from,to,i/(float)n);
   float speed=c.hp>0?c.speed:Velocity(c).Length();
   if(speed<.05f)return;
   foreach(var o in Obstacles(pt)){
    if(string.IsNullOrEmpty(o.kind)||broken.ContainsKey(o.id)||speed<RRDebris.MinSpeed(o.kind)||!BodyMeets(pt,f,box,o))continue;
    V normal=Unit(pt-Pos(o));
    Topple(o,Unit(dir-normal*.28f),speed,c,now);
    PropImpact(c,normal,broken[o.id].state.Heavy,true,speed);
    if(c.parked)return;
   }
   PushParts(pt,f,dir,speed,c,box,now);
   if(c.parked)return;
  }
 }
 void SendChanges(Peer peer,double t){
  if(!peer.driving||broken.Count==0)return;
  page.Clear();
  V at=Pos(peer.car);
  // An original placement must disappear even if it has been dragged away.
  // A survey on entering an area also repairs any stale cached positions.
  void SendPage(){
   if(page.Count==0)return;
   peer.Send(new(){op="prop",stamp=t,props=page.ToArray()});page.Clear();
  }
  void Note(Loose part){
   var s=part.state;
   if(peer.revisions.GetValueOrDefault(s.id)==s.revision)return;
   if(V.DistanceSquared(Pos(s),at)>810*810&&V.DistanceSquared(Pos(world.objects[s.id]),at)>810*810)return;
   peer.revisions[s.id]=s.revision;
   page.Add(s);
   if(page.Count==256)SendPage();
  }
  if(peer.nextSurvey<=t){
   foreach(var part in broken.Values)Note(part);
   peer.nextSurvey=t+.5;
  }else foreach(var part in changes)Note(part);
  SendPage();
 }
}
