using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals{
 struct Obstacle {
  public V p,right,forward;public float w,h;public string kind;
  public Obstacle(V pos,string group,float radius,float depth,float yaw){
   p=Flat(pos);kind=group;w=radius;h=depth;
   right=Q.Euler(0,yaw,0)*V.right;forward=V.Cross(right,V.up);
  }
  public V Separation(V point,float radius){
   V d=point-p;
   if(h==0){
    float r=w+radius;if(d.sqrMagnitude>=r*r)return V.zero;
    return d.sqrMagnitude<.00001f?V.right*r:d.normalized*r-d;
   }
   float x=V.Dot(d,right),z=V.Dot(d,forward);
   if(Abs(x)>=w+radius||Abs(z)>=h+radius)return V.zero;
   V to=right*(x-Clamp(x,-w,w))+forward*(z-Clamp(z,-h,h));
   if(to.sqrMagnitude<.0000001f)return w-Abs(x)<h-Abs(z)?right*Sign(x)*(w-Abs(x)+radius):forward*Sign(z)*(h-Abs(z)+radius);
   if(to.sqrMagnitude>=radius*radius)return V.zero;
   return to.normalized*radius-to;
  }
 }
 readonly List<Obstacle> barriers=new List<Obstacle>();
 readonly Dictionary<int,List<int>> blocks=new Dictionary<int,List<int>>();
 void Block(V at,string kind,float radius,float depth=0,float yaw=0){
  if(reuse)return;
  if(Clearance(at)<radius+.12f&&kind!="rail")return;
  Insert(blocks,barriers.Count,at,Sqrt(radius*radius+depth*depth)+5);
  barriers.Add(new Obstacle(at,kind,radius,depth,yaw));
 }
 int contactId;
 bool Penetration(V center,V f,out V push,out float axle,out string kind,V? escapeFrom=null){
  push=V.zero;axle=0;kind=null;center.y=0;
  if(!blocks.TryGetValue(Cell(Tile(center.x),Tile(center.z)),out var ids))return false;
  float best=0;V from=Flat(escapeFrom.GetValueOrDefault());
  foreach(int id in ids){
   if(broken.Contains(id))continue;var b=barriers[id];
   // Online, the host tests the full swept path against the prop and
   // sends velocity loss and damage once. Keep blocking low-speed nudges.
   if(online&&loose.ContainsKey(id)&&vel.magnitude>=RRDebris.MinSpeed(b.kind))continue;
   for(int k=-1;k<=1;k++){
    float z=k*CarSpec.axle;V v=b.Separation(center+f*z,1.08f);
    if(v.sqrMagnitude<=Max(best,1e-10f))continue;
    // Only on a failed solve: an existing overlap can slide or shrink.
    // Test every axle independently so a second wall still stops the car.
    if(escapeFrom.HasValue&&V.Dot(center-from,v)>=0&&
       b.Separation(from+f*z,1.08f).sqrMagnitude>=v.sqrMagnitude)continue;
    best=v.sqrMagnitude;push=v;axle=z;kind=b.kind;contactId=id;
   }
  }
  return best>0;
 }
 float damage,impactDelay,shake,slip;
 Mesh panel;V[] undamaged;
 static float CrashLoss(float speed)=>TrafficPhysics.ImpactLoss(speed);
 void Impact(float amount,V normal,V f,float axle,string source="test",bool separatePair=false){
  if(amount<3.8f||impactDelay>0&&!separatePair)return;
  impactDelay=.45f;shake=Min(.2f,amount*.008f);
  float force=Clamp01((amount-2)/32);damage=Min(1,damage+CrashLoss(amount));
  Cue(0,Clamp01(amount/22));
  Incident(axle,normal,f,force);
  Record("impact",source+" "+RoundToInt(amount*3.6f)+" km/h");
  Dent(car,ref panel,ref undamaged,normal,f,axle,force,damage);
  Notify(T("УДАР    /    КУЗОВ ","IMPACT    /    BODY ")+CeilToInt(100*(1-damage))+"%");
 }
 void Dent(Vehicle car,ref Mesh panel,ref V[] undamaged,V normal,V f,float axle,float force,float damage){
  if(!panel){
   var mf=car.body.Find("Shell").GetComponent<MeshFilter>();
   panel=mf.mesh;undamaged=panel.vertices;panel.MarkDynamic();
  }
  var shell=car.body.Find("Shell");
  var verts=panel.vertices;
  var localToCar=car.body.worldToLocalMatrix*shell.localToWorldMatrix;
  var toMesh=localToCar.inverse;
  V n=Q.Inverse(Q.LookRotation(f))*normal;
  V point=V.forward*axle-n*.88f+V.up*.61f;
  if(!car.forwardZ){n=Q.Euler(0,180,0)*n;point=Q.Euler(0,180,0)*point;}
  for(int i=0;i<verts.Length;i++){
   V pos=localToCar.MultiplyPoint3x4(undamaged[i]);
   float falloff=Clamp01(1-(pos-point).sqrMagnitude/3.15f);
   if(falloff<=0)continue;
   V moved=localToCar.MultiplyPoint3x4(verts[i])-pos;
   float crease=Sin(pos.y*26+pos.x*8+pos.z*14);
   moved+=(n*(.047f+.49f*force)+V.up*((.024f+.049f*force)*crease+.09f*force))*falloff*falloff;
   float fold=Sin(15*pos.z+5*pos.y+pos.x*3)*force*falloff;
   moved+=new V(.052f*fold,Max(0,.18f*fold)*Clamp01(pos.y),-.04f*fold);
   if(pos.y<.23f)moved.y=Max(moved.y,-pos.y*.65f);
   verts[i]=toMesh.MultiplyPoint3x4(pos+V.ClampMagnitude(moved,.78f));
  }
  FitPlates(car,shell,undamaged,verts);
  panel.vertices=verts;panel.RecalculateBounds();panel.RecalculateNormals();
  var pb=new MaterialPropertyBlock();pb.SetFloat("_Damage",damage);pb.SetVector("_Hit",point);
  shell.GetComponent<Renderer>().SetPropertyBlock(pb);
 }
 void Repair(){
  if(panel){panel.vertices=undamaged;panel.RecalculateBounds();panel.RecalculateNormals();}
  car.body.Find("Shell").GetComponent<Renderer>().SetPropertyBlock(null);
  damage=shake=impactDelay=tipTime=frontWear=rearWear=leftWear=rightWear=0;drowned=wentOut=false;if(smoke)smoke.Clear();
  ResetPlates(car);
 }
 bool ResolveBarriers(V f,V? escapeFrom=null){
  for(int j=0;j<5;j++){
   if(!Penetration(loc,f,out V push,out float axle,out string kind,escapeFrom))return true;
   V n=push.normalized;
   float into=-V.Dot(vel,n);
   if(into>0){
    if(Topple(contactId,n))continue;
    Impact(into,n,f,axle,kind);
    // A light scrape cancels only the inward component. At impact speed
    // retain the original restitution and loss of tangential speed.
    float hit=InverseLerp(1.5f,6,into);
    vel=(vel+n*(into*(1+.17f*hit)))*(1-.18f*hit);
    spin*=1-.72f*hit;
   }
   loc+=push+n*.004f;
  }
  return !Penetration(loc,f,out _,out _,out _,escapeFrom);
 }
 void MoveVehicle(V f,float dt){
  int steps=Max(1,CeilToInt(vel.magnitude*dt/.34f));
  for(int s=0;s<steps;s++){
   V before=loc;
   loc+=vel*(dt/steps);
   V bounds=new V(Clamp(loc.x,-1265,11200),loc.y,Clamp(loc.z,-9800,9800));
   if(loc.x<Shore(loc.z)-9.5f){
    drowned=true;damage=1;loc=Ground(bounds,-.54f);car.Show(loc,Incline(loc,f)*Q.Euler(12,0,6),0,0);Record("sea");return;
   }
   if(loc!=bounds){
    V n=(bounds-loc).normalized;loc=Ground(bounds);wentOut=true;impactDelay=0;
    Impact(55,n,f,CarSpec.axle,"boundary");damage=1;
    Dent(car,ref panel,ref undamaged,-f,f,CarSpec.axle,1,1);
    Dent(car,ref panel,ref undamaged,f,f,-CarSpec.axle,1,1);
    car.Show(loc,Q.LookRotation(f),0,0);return;
   }
   if(!ResolveBarriers(f)){
    // Opposing normals can alternate forever in a tight gap. Retry only
    // the remaining motion, without erasing an outward or parallel speed.
    loc=before+vel*(dt/steps);
    if(!ResolveBarriers(f,before))loc=before;
   }
   PushDebris(car,before,loc,f,CarSpec.half,CarSpec.width,vel.magnitude);
  }
  // Defer height until all lateral contact corrections have been applied.
 }
 void ReturnToRoad(){
  Record("reset_request");Edge edge=ClosestRoad(loc,out V p);
  V f=edge.dir;
  if(V.Dot(f,Q.Euler(0,angle,0)*V.forward)<0)f=-f;
  V candidate=p;
  for(int i=0;i<12;i++){
   V option=p+f*(i==0?0:((i%2==1?1:-1)*((i+1)/2)*6));
   bool occupied=false;
   if(!Accessible(Zone(option))&&Accessible(Zone(loc)))continue;
   foreach(var c in commuters)if(Flat(c.body.position-option).sqrMagnitude<32)occupied=true;
   foreach(var w in salvage)if(Flat(w.body.position-option).sqrMagnitude<32)occupied=true;
   foreach(var bot in rivals)if(Flat(bot.body.position-option).sqrMagnitude<32)occupied=true;
   if(!occupied&&Clearance(option)<-1.4f&&!Penetration(option,f,out _,out _,out _)){candidate=option;break;}
  }
  if(!Accessible(Zone(candidate))&&Accessible(Zone(loc)))return;
  PutCar(Ground(candidate,.042f),f);
  cameraMode=0;Record("reset_result");
  Notify(T("ПОВЕРНЕННЯ НА ДОРОГУ","BACK ON ROAD"));
 }
 void PutCar(V p,V f){
  drawResidual=V.zero;yawResidual=0;
  chaseReady=false;tracking=false;trailPower=0;loc=p;index=Near(p);angle=Q.LookRotation(Flat(f)).eulerAngles.y;
  actual=slip=slide=steer=spin=spinOut=breakaway=0;vel=V.zero;boost=false;
  SettleRide(f,0,true);ShowOnWheels(0,0,0);
 }
}
