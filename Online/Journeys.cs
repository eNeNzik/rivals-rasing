using V=System.Numerics.Vector2;
using static System.MathF;

sealed partial class Host {
 // A road has a single horizontal arc-length table in both directions.
 // Vehicle poses are never copied from this table: it is a steering guide.
 sealed class Street {
  public readonly RRPath path;
  public readonly float[] distance;
  public readonly int id;
  public float length=>distance[^1];
  public Street(RRPath path,int id){
   this.id=id;this.path=path;
   distance=new float[path.x.Length];Index();
  }
  public void Index(){
   for(int i=1;i<distance.Length;i++)distance[i]=distance[i-1]+V.Distance(Point(path,i),Point(path,i-1));
  }
  public int Segment(float metres,int sign){
   int i=Array.BinarySearch(distance,metres);
   if(i<0)i=~i;
   else if(sign>0)i++;
   int j=Math.Clamp(i,1,distance.Length-1);
   return sign==1?j:j-1;
  }
  public float Project(int index,int sign,V p){
   var a=Point(path,index);
   return distance[index]+V.Dot(p-a,Unit(a-Point(path,index-sign)))*sign;
  }
  public V At(float metres,int sign,out V dir,out float height){
   int i=Segment(metres,1),j=i-1;
   float u=(metres-distance[j])/Max(.0001f,distance[i]-distance[j]);
   V a=Point(path,j),d=Point(path,i)-a;
   // Blend the tangents across the vertex and use actual lane offsets.
   int before=Math.Max(j-1,0),after=Math.Min(i+1,distance.Length-1);
   V f=Unit(Point(path,i)-Point(path,before));
   V g=Unit(Point(path,after)-Point(path,j));
   dir=sign*Unit(V.Lerp(f,g,Math.Clamp(u,0,1)));
   height=path.y?.Length>i?path.y[j]+u*(path.y[i]-path.y[j]):0;
   return a+d*u;
  }
 }
 sealed class Journey {
  public Street road,arc,next;
  public float metres,entry,exit,remaining,cornerLimit;
  public int itinerary,node=-1,direction,count;
  public bool bending=>road!=null&&road==arc;
  public int Roll(){
   itinerary=unchecked(itinerary*1664525+1013904223);
   return itinerary&int.MaxValue;
  }
 }
 readonly Dictionary<RRPath,Street> streets=new();
 void PrepareStreets(){
  for(int i=0;i<world.roads.Length;i++)streets[world.roads[i]]=new Street(world.roads[i],i);
  foreach(var path in world.courses)streets[path]=new Street(path,-1);
 }
 static float Room(Street route,float metre,int direction)=>direction>0?route.length-metre:metre;
 // Same decision policy as the local ChooseTurn: pick a route once, leave
 // enough space to brake, and favour a non-reversing outlet at a dead end.
 void SelectBranch(Bot b,int skip=-1){
  var j=b.trip;Street road=j.road;
  j.node=-1;j.next=null;j.cornerLimit=float.MaxValue;j.remaining=float.MaxValue;
  if(road==null||road.id<0||road.path.options==null)return;
  float s=j.metres,end=b.sign>0?road.length:0;
  var options=road.path.options;
  for(int i=0;i<options.Length;i++){
   var t=options[b.sign==1?i:options.Length-1-i];
   if(t.node==skip)continue;
   float distance=(t.enter-s)*b.sign;
   bool last=Abs(t.enter-end)<1.5f&&road.id!=0;
   bool merge=DuplicateArm(road,t.node,b.sign);
   if(!last&&distance<(merge?13:23)||distance< -1)continue;
   var next=streets[world.roads[t.target]];
   int roll=j.Roll();
   if(!last&&!merge&&(roll&255)>145)continue;
   road.At(t.enter,b.sign,out var forward,out _);
   for(int n=0;n<=1;n++){
    int side=((roll>>8&1)==n?1:-1);
    if(Room(next,t.exit,side)<19||DuplicateArm(next,t.node,side))continue;
    next.At(t.exit,side,out var outgoing,out _);
    float cos=V.Dot(forward,outgoing);
    if(cos<=-.6f||!last&&!merge&&cos>.98f)continue;
    j.direction=side;j.node=t.node;j.next=next;
    float extra=Max(0,-cos)*6;
    j.entry=Math.Clamp(t.enter-b.sign*(Min(11.5f,road.path.width+4.7f)+extra),0,road.length);
    j.exit=Math.Clamp(t.exit+side*(Min(11.5f,next.path.width+4.7f)+extra),0,next.length);
    BuildCorner(b);
    return;
   }
  }
 }
 // Cache a continuous cubic between the two lane centres. A change to
 // another street swaps only the reference, never a car's position/yaw.
 void BuildCorner(Bot b){
  var j=b.trip;var a=j.road;var d=j.next;
  V start=a.At(j.entry,b.sign,out var f,out float h0)+Right(f)*b.lane;
  V end=d.At(j.exit,j.direction,out var g,out float h1)+Right(g)*d.path.width*.49f;
  float handle=Math.Clamp(V.Distance(start,end)*.385f,2.4f,11f);
  const int n=24;
  j.arc??=new Street(new RRPath{x=new float[n+1],y=new float[n+1],z=new float[n+1]},-2);
  var arc=j.arc.path;arc.width=Min(a.path.width,d.path.width)*.64f;
  V left=start+f*handle,right=end-g*handle;
  for(int k=0;k<=n;k++){
   float t=k/(float)n,s=1-t;
   V at=s*s*s*start+3*s*s*t*left+3*s*t*t*right+t*t*t*end;
   arc.x[k]=at.X;arc.y[k]=h0+(h1-h0)*t;arc.z[k]=at.Y;
  }
  j.arc.Index();
  float curvature=0;
  for(int k=1;k<n;k++){
   V v=Point(arc,k)-Point(arc,k-1),u=Point(arc,k+1)-Point(arc,k);
   float rad=Abs(Turn(Yaw(u),Yaw(v)))*PI/180;
   curvature=Max(curvature,2*rad/Max(.1f,u.Length()+v.Length()));
  }
  bool civil=b.car.kind==1;
  j.cornerLimit=Min(civil?6.1f:8.35f,Min((civil?.92f:1.08f)/Max(.001f,curvature),Sqrt((civil?6.5f:8.4f)/Max(.001f,curvature))));
  j.cornerLimit=Max(2.25f,j.cornerLimit);
 }
 void Navigate(Bot b,V p){
  var j=b.trip;
  if(j.road?.path!=b.road){
   if(!streets.TryGetValue(b.road,out j.road))j.road=new Street(b.road,-1);
   j.metres=j.road.Project(b.index,b.sign,p);
   if(j.itinerary==0)j.itinerary=unchecked(214013*b.car.id+2531011);
   SelectBranch(b);
  }
  j.metres=j.road.Project(b.index,b.sign,p);
  if(j.next!=null&&!j.bending){
   j.remaining=(j.entry-j.metres)*b.sign;
   if(j.remaining<=.06f){
    j.road=j.arc;b.road=j.arc.path;b.index=1;b.sign=1;
    j.remaining=0;b.lane=0;b.passing=false;b.planIn=0;
   }
  }
  AdvancePath(b,p);
  if(b.road!=j.road.path){
   if(!streets.TryGetValue(b.road,out j.road))j.road=new Street(b.road,-1);
   j.metres=j.road.Project(b.index,b.sign,p);
   SelectBranch(b);
  }
  j.metres=j.road.Project(b.index,b.sign,p);
  if(j.next!=null&&!j.bending)j.remaining=(j.entry-j.metres)*b.sign;
 }
 static V Ahead(Bot b,V p,float distance,out V along){
  return Ahead(b,distance,out along,out _);
 }
 // Keep a consistent lateral coordinate as the reference curve changes:
 // the target lane on a connector maps to zero on the connector itself.
 static V Ahead(Bot b,float distance,out V along,out float elevation){
  var j=b.trip;
  if(j.next!=null&&distance>j.remaining){
   float past=distance-Max(0,j.remaining)+(j.bending?j.metres:0);
   if(past>=j.arc.length){
    var q=j.next.At(j.exit+(past-j.arc.length)*j.direction,j.direction,out along,out elevation);
    return q+Right(along)*(j.next.path.width*.49f-b.lane);
   }
   var v=j.arc.At(past,1,out along,out elevation);
   return v-Right(along)*b.lane;
  }
  return j.road.At(j.metres+b.sign*distance,b.sign,out along,out elevation);
 }
 void LeaveCorner(Bot b){
  var j=b.trip;
  var dest=j.next;
  b.index=dest.Segment(j.exit,j.direction);b.sign=j.direction;b.road=dest.path;
  b.lane=b.road.width*.49f;b.planIn=0;b.passing=false;
  j.next=null;j.count++;
 }
}
