using static System.MathF;
using V=System.Numerics.Vector2;

sealed partial class Host {
 // A city grid and a winding road may describe the same asphalt between
 // two successive nodes. Sending traffic down both centrelines produces
 // a head-on lane in the middle of the block. Use the through road as the
 // guide in both directions, without changing either surface or a course.
 readonly record struct BlockGuide(Street street,int start,int end,float a,float b) {
  public float Length=>Abs(b-a);
  public int Direction=>b>a?1:-1;
  public V Sample(float u,out V f)=>street.At(a+(b-a)*u,Direction,out f,out _);
 }
 readonly HashSet<(Street,int,int)> redundantTurns=new();
 readonly Dictionary<Street,List<(float from,float to)>> overlappingStreets=new();
 bool DuplicateArm(Street road,int node,int sign)=>redundantTurns.Contains((road,node,sign));
 bool DuplicateGuide(Street route,float at){
  if(overlappingStreets.TryGetValue(route,out var intervals))
   foreach(var range in intervals)if(at>=range.from&&at<=range.to)return true;
  return false;
 }
 static bool Overlap(BlockGuide a,BlockGuide b){
  if(Abs(a.Length-b.Length)>12)return false;
  int shared=0;
  for(int i=0;i<=10;i++){
   V pa=a.Sample(i*.1f,out var f),pb=b.Sample(i*.1f,out var g);
   if(V.Dot(f,g)<.93f)return false;
   var lateral=Abs(V.Dot(pa-pb,Right(f)));
   if(lateral<(a.street.path.width+b.street.path.width)*.5f+3)shared++;
  }
  return shared>=6;
 }
 void IndexSharedBlocks(){
  var links=new Dictionary<(int,int),BlockGuide>();
  foreach(var r in world.roads){
   var road=streets[r];
   var turns=r.options.DistinctBy(t=>t.node).ToArray();
   for(int i=1;i<turns.Length;i++){
    var a=turns[i-1];var b=turns[i];
    if(a.node>b.node)(a,b)=(b,a);
    var link=new BlockGuide(road,a.node,b.node,a.enter,b.enter);
    if(link.Length<40||link.Length>180)continue;
    var pair=(a.node,b.node);
    if(!links.TryGetValue(pair,out var other)){links[pair]=link;continue;}
    if(!Overlap(link,other))continue;
    if(road.length>other.street.length){links[pair]=link;link=other;}
    redundantTurns.Add((link.street,link.start,link.Direction));
    redundantTurns.Add((link.street,link.end,-link.Direction));
    if(!overlappingStreets.TryGetValue(link.street,out var runs))overlappingStreets[link.street]=runs=new();
    runs.Add((Min(link.a,link.b),Max(link.a,link.b)));
   }
  }
 }
}
