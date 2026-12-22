using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Rivals {
 // Each solid has its own footprint. A single box around a sign or a curved
 // lamp would also block the empty space between the pole and the head.
 readonly Dictionary<string,V[][]> fallenKits=new Dictionary<string,V[][]>();
 readonly Dictionary<int,List<int>> fallenCells=new Dictionary<int,List<int>>();
 readonly List<FallenBody> fallenBodies=new List<FallenBody>();
 ulong fallenQuery;

 sealed class FallenPiece {
  readonly V[] source,points,hull;
  int count;
  public FallenPiece(V[] shape){
   source=shape;points=new V[shape.Length];hull=new V[2*shape.Length];
  }
  static float Cross(V a,V b)=>a.x*b.z-a.z*b.x;
  static readonly System.Comparison<V> Order=(a,b)=>a.x==b.x?a.z.CompareTo(b.z):a.x.CompareTo(b.x);
  void Add(V p,int limit){
   while(count>=limit&&Cross(hull[count-1]-hull[count-2],p-hull[count-2])<=0)count--;
   hull[count++]=p;
  }
  public void Project(Matrix4x4 matrix,ref Bounds bounds){
   // Orthogonal ground projection of the actual mesh at its current pose.
   for(int i=0;i<source.Length;i++){
    points[i]=Flat(matrix.MultiplyPoint3x4(source[i]));
    bounds.Encapsulate(points[i]);
   }
   System.Array.Sort(points,Order);
   count=0;
   for(int i=0;i<points.Length;i++)Add(points[i],2);
   int start=count+1;
   for(int i=points.Length-2;i>=0;i--)Add(points[i],start);
   if(count>1)count--;
  }
  public void Translate(V delta){
   for(int i=0;i<count;i++)hull[i]+=delta;
  }
  public bool Hits(V center,V f,V r,float half,float width){
   // Separating axes of both the projected polygon and the oriented vehicle.
   int outside=15;
   for(int i=0;i<count;i++){
    V d=center-hull[i],edge=hull[(i+1)%count]-hull[i];
    if(Cross(edge,d)+half*Abs(Cross(edge,f))+width*Abs(Cross(edge,r))<0)return false;
    float x=V.Dot(d,r),z=V.Dot(d,f);
    outside&=(x>width?1:x< -width?2:0)|(z>half?4:z< -half?8:0);
   }
   return outside==0;
  }
 }
 sealed class FallenBody {
  public FallenPiece[] parts;
  public Bounds bounds;
  public ulong query;
  public Prop owner;
  public Vehicle driver;
  public bool heavy;
  public float cool,radius;
  public V shift,velocity,indexed;
  public bool Hits(V center,V f,V r,float half,float width){
   foreach(var part in parts)if(part.Hits(center,f,r,half,width))return true;
   return false;
  }
  public void Project(Matrix4x4 matrix){
   bounds=new Bounds(Flat(matrix.MultiplyPoint3x4(V.zero)),V.zero);
   foreach(var part in parts)part.Project(matrix,ref bounds);
  }
 }
 void RegisterFallen(Prop prop,string kind){
  if(!fallenKits.TryGetValue(kind,out var shapes)){
   // Loungers and the umbrella use combined meshes below a common pivot.
   // Keep each material batch separate, including its child transform.
   var filters=prop.t.GetComponentsInChildren<MeshFilter>(true);
   shapes=new V[filters.Length][];
   for(int i=0;i<filters.Length;i++){
    var filter=filters[i];
    var local=prop.t.worldToLocalMatrix*filter.transform.localToWorldMatrix;
    var points=shapes[i]=filter.sharedMesh.vertices;
    for(int j=0;j<points.Length;j++)points[j]=local.MultiplyPoint3x4(points[j]);
   }
  }
  var body=prop.debris=new FallenBody{owner=prop,heavy=kind.EndsWith("lamp"),parts=new FallenPiece[shapes.Length]};
  float reach=0;
  for(int i=0;i<shapes.Length;i++){
   body.parts[i]=new FallenPiece(shapes[i]);
   foreach(V v in shapes[i])reach=Max(reach,v.sqrMagnitude);
  }
  // Leave slack for small pushes without re-indexing every physics tick.
  body.radius=Sqrt(reach)+prop.arc*2.8f+6;
  body.indexed=Flat(prop.t.position);
  Insert(fallenCells,fallenBodies.Count,body.indexed,body.radius);
  fallenBodies.Add(body);
  body.Project(prop.t.localToWorldMatrix);
 }
 bool FallenAt(V center,V forward,float half,float width){
  if(fallenBodies.Count==0)return false;
  center=Flat(center);
  V f=Flat(forward).normalized;if(f.sqrMagnitude<.5f)f=V.forward;
  V r=V.Cross(V.up,f);
  float dx=half*Abs(f.x)+width*Abs(r.x),dz=half*Abs(f.z)+width*Abs(r.z);
  Bounds box=new Bounds(center,new V(2*dx,0,2*dz));
  ulong query=++fallenQuery;
  for(int x=Tile(center.x-dx);x<=Tile(center.x+dx);x++)
   for(int z=Tile(center.z-dz);z<=Tile(center.z+dz);z++){
    if(!fallenCells.TryGetValue(Cell(x,z),out var ids))continue;
    foreach(int id in ids){
     FallenBody body=fallenBodies[id];
     if(body.query==query)continue;
     body.query=query;
     if(!body.bounds.Intersects(box))continue;
     if(body.Hits(center,f,r,half,width))return true;
    }
   }
  return false;
 }
 // Only committed motion moves debris. Speculative lane and spawn queries
 // stay read-only. Translation preserves the convex hull of every mesh part.
 void ShiftDebris(int id,FallenBody body,V delta){
  var p=body.owner;
  body.shift+=delta;
  V to=p.t.position+delta;
  p.t.position=p.time<p.fall?to:Ground(to,.11f);
  body.bounds.center+=delta;
  foreach(var piece in body.parts)piece.Translate(delta);
  if((Flat(to)-body.indexed).sqrMagnitude<25)return;
  V old=body.indexed;float size=body.radius;
  for(int x=Tile(old.x-size);x<=Tile(old.x+size);x++)
   for(int z=Tile(old.z-size);z<=Tile(old.z+size);z++){
    var key=Cell(x,z);
    var list=fallenCells[key];list.Remove(id);
    if(list.Count==0)fallenCells.Remove(key);
   }
  body.indexed=Flat(to);Insert(fallenCells,id,body.indexed,size);
 }
 void SlideDebris(float dt){
  for(int i=0;i<fallenBodies.Count;i++){
   var body=fallenBodies[i];
   body.cool=Max(0,body.cool-dt);
   if(body.cool==0)body.driver=null;
   if(body.velocity==V.zero)continue;
   V next=V.MoveTowards(body.velocity,V.zero,dt*(body.heavy?9:12));
   ShiftDebris(i,body,(next+body.velocity)*(.5f*dt));
   body.velocity=next;
  }
 }
 void PushDebris(Vehicle driver,V start,V end,V f,float half,float width,float speed){
  if(online||fallenBodies.Count==0)return;
  V step=Flat(end-start);
  if(step.sqrMagnitude<1e-9f||speed<.01f)return;
  end=Flat(end);
  f=Flat(f).normalized;
  if(!FallenAt(end,f,half,width))return;
  V r=V.Cross(V.up,f),dir=step.normalized,side=V.Cross(V.up,dir);
  for(int i=0;i<fallenBodies.Count;i++){
   var body=fallenBodies[i];
   if(body.bounds.SqrDistance(end)>12||!body.Hits(end,f,r,half,width))continue;
   if(body.driver==driver&&body.owner.time<body.owner.fall&&body.cool>0)continue;
   // Do not pull a pole back when the bumper reverses out of contact.
   V relative=body.bounds.center-end;
   if(V.Dot(relative,dir)<0&&body.Hits(end-step,f,r,half,width))continue;
   bool impact=body.driver!=driver||body.cool<=0;
   body.driver=driver;body.cool=.28f;
   float sideways=Clamp(V.Dot(relative,side)*.48f,-1,1);
   // Spend the forward step on the pole until it clears the bumper.
   ShiftDebris(i,body,step+side*(sideways*step.magnitude*.6f));
   if(!impact)continue;
   float kick=Min(speed*(body.heavy?.44f:.67f),body.heavy?12:17);
   body.velocity=(dir+side*(sideways*.92f)).normalized*kick;
   if(driver==car){
    vel*=body.heavy?.83f:.94f;
    shake=Max(shake,Min(.085f,speed*.003f));
    Cue(0,Clamp01(speed/32)*(body.heavy?.85f:.48f));
    Record("debris_hit",body.owner.t.name);
   }else driver.roadSpeed*=body.heavy?.91f:.97f;
  }
 }
 void ClearFallen(){
  fallenBodies.Clear();fallenCells.Clear();
#if RR_VERIFY || RR_BOT
  foreach(var obj in fallenFixtures){obj.SetActive(false);Destroy(obj);}
  fallenFixtures.Clear();
#endif
 }
#if RR_VERIFY || RR_BOT
 readonly List<GameObject> fallenFixtures=new List<GameObject>();
 // The midpoint of the full post is p. The arrow panel lies toward +dir.
 void FallenFixture(V p,V dir){
  dir=Flat(dir).normalized;if(dir.sqrMagnitude<.5f)dir=V.forward;
  var go=new GameObject("Fallen sign",typeof(MeshFilter),typeof(MeshRenderer));
  go.layer=9;go.transform.SetParent(world,false);
  go.GetComponent<MeshFilter>().sharedMesh=Prefab("sign");
  go.GetComponent<MeshRenderer>().sharedMaterial=Mat("FFFFFF");
  go.transform.SetPositionAndRotation(Ground(p,.13f)-dir*1.37f,Q.LookRotation(V.up,dir));
  fallenFixtures.Add(go);
  RegisterFallen(new Prop{t=go.transform},"sign");
 }
 void CheckFallen(){
  V savedVelocity=vel;
  float savedShake=shake,savedDelay=impactDelay;
  V f=new V(.6f,0,.8f),r=V.Cross(V.up,f);
  RestoreProps();
  try{
   foreach(var kind in new[]{"sign","marker","lamp","citylamp","loungers","bend","speed","trafficlamp","bench","bin"}){
    int id=-1;
    foreach(var kv in loose)if(barriers[kv.Key].kind==kind){id=kv.Key;break;}
    Ensure(id>=0,"missing breakable "+kind);
    var prop=loose[id];
    impactDelay=1;vel=f*23;
    Ensure(Topple(id,-f),"topple "+kind);
    V sample=V.up*(kind switch{"sign"=>2.31f,"marker"=>.81f,"loungers"=>1,"bend"=>1.87f,
     "speed"=>2.421f,"trafficlamp"=>3.45f,"bench"=>.49f,"bin"=>.61f,_=>4});
    for(int i=0;i<=10;i++){
     if(i>0)Fall(prop.fall*.102f);
     Ensure(FallenAt(prop.t.TransformPoint(sample),r,.035f,.035f),"moving footprint "+kind+" "+i);
    }
    V rest=prop.t.TransformPoint(sample);
    Ensure(falling.Count==0&&FallenAt(rest,r,.035f,.035f),"resting footprint "+kind);
    if(kind!="loungers"&&kind!="bench"&&kind!="bin")Ensure(!FallenAt(prop.basePos,f,.03f,.03f),"stale pivot "+kind);
    RestoreProps();
    Ensure(!FallenAt(rest,r,2,1)&&!broken.Contains(id)&&prop.t.position==prop.basePos,"restored "+kind);
   }
   V p=XZ(32,32);
   FallenFixture(p,f);
   V alongside=p-f*.94f+r*.46f;
   Ensure(FallenAt(p+f*.94f+r*.49f,f,.04f,.04f),"fallen sign face");
   Ensure(!FallenAt(alongside,f,.58f,.04f)&&FallenAt(alongside,r,.58f,.04f),"post clearance and orientation");
   Ensure(!FallenAt(p+f*1.62f,f,.04f,.04f),"past fallen sign");
  }finally{
   RestoreProps();vel=savedVelocity;shake=savedShake;impactDelay=savedDelay;
  }
  Ensure(!FallenAt(XZ(32,32),f,3,1),"fixture cleanup");
  Debug.Log("FALLEN_PASS sign marker lamp citylamp loungers bend speed trafficlamp bench bin moving resting restore");
  Record("fallen_pass","topple, bounce, settle, oriented footprint and cleanup");
 }
#endif
}
