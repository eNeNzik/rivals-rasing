using System.Text.Json;
using System.Text;

// This is a reliable delta over the same ordered stream as the replaceable
// frames. A slow reader may skip frames but never a cache transition.
// The garage, loss of interest and the first impulse all evict a body.
sealed class WreckStream {
 readonly record struct Pose(int model,int paint,int kind,int race,int warp,string name,string wear,
  double burn,float x,float z,float yaw,float steering,bool ghost,bool parked){
  public Pose(RRCar c):this(c.model,c.paint,c.kind,c.race,c.warp,c.name,c.wear,c.burnUntil,
   c.x,c.z,c.yaw,c.steering,c.ghost,c.parked){}
 }
 readonly Dictionary<int,Pose> sent=new();
 readonly HashSet<int> visible=new();
 readonly List<RRCar> changes=new();
 readonly List<int> wake=new();
 double next;
 bool survey;
 public void Begin(double time){
  visible.Clear();changes.Clear();wake.Clear();
  survey=time>=next;
  if(survey)next=time+15;
 }
 public void See(RRCar c){
  visible.Add(c.id);
  var pose=new Pose(c);
  if(!survey&&sent.TryGetValue(c.id,out var known)&&known==pose)return;
  sent[c.id]=pose;
  changes.Add(c);
 }
 public Outbox.Item Delta(){
  if(sent.Count!=visible.Count){
   foreach(var id in sent.Keys)if(!visible.Contains(id))wake.Add(id);
   foreach(var id in wake)sent.Remove(id);
  }
  if(changes.Count+wake.Count==0)return default;
  // Never coalesce this message with a subsequent incremental delta.
  var raw=Encoding.UTF8.GetBytes(Wire.Encode(new{op="rest",cars=changes,wake})+"\n");
  return new("rest",raw,raw.Length,false);
 }
}

// Receiver used only by authenticated client connections. The cache
// belongs to a single connection, not a server address or a user profile.
sealed class WreckReader {
 readonly Dictionary<int,RRCar> sleeping=new();
 public bool Deliver(RRPacket p){
  if(p.op=="rest"){
   if(p.cars==null||p.wake==null)throw new InvalidDataException("Incomplete rest update");
   foreach(int id in p.wake)sleeping.Remove(id);
   foreach(var car in p.cars){
    if(car==null||car.id>=0||car.kind is <1 or >3||car.hp!=0||car.speed!=0)
     throw new InvalidDataException("Invalid resting car");
    sleeping[car.id]=car;
   }
   if(sleeping.Count>8192)throw new InvalidDataException("Rest cache full");
   return false;
  }
  if(p.op=="frame"&&sleeping.Count>0){
   int count=p.cars.Length;
   Array.Resize(ref p.cars,count+sleeping.Count);
   sleeping.Values.CopyTo(p.cars,count);
  }
  return true;
 }
}
