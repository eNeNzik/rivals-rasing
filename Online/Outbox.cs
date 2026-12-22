using System.Buffers;
using System.Text.Json;

// Control messages (teleports, damage, garage receipts, etc.) are reliable.
// Only complete, superseding pictures can move to the back of the queue.
// A replacement must never be sent before an older hit or jump.
sealed class Outbox:IDisposable {
 public readonly record struct Item(string Op,byte[] Bytes,int Length,bool Pooled) {
  public void Release(){if(Pooled)ArrayPool<byte>.Shared.Return(Bytes);}
 }
 const int Limit=64;
 readonly List<Item> pending=new(Limit+2);
 readonly SemaphoreSlim wake=new(0);
 bool closed;
 public int Replaced{get;private set;}
 public bool Offer(Item item){
  lock(pending){
   if(closed){item.Release();return false;}
   bool replace=item.Op is "frame" or "race";
   bool add=true;
   if(replace){
    for(int i=pending.Count-1;i>=0;i--){
     if(pending[i].Op!=item.Op)continue;
     pending[i].Release();pending.RemoveAt(i);Replaced++;add=false;break;
    }
   }
   if(pending.Count>=Limit+(replace?2:0)){
    item.Release();return false;
   }
   pending.Add(item);
   if(add)wake.Release();
   return true;
  }
 }
 public async ValueTask<Item> Take(){
  await wake.WaitAsync().ConfigureAwait(false);
  lock(pending){
   if(closed)return default;
   var item=pending[0];pending.RemoveAt(0);return item;
  }
 }
 public void Dispose(){
  lock(pending){
   if(closed)return;
   closed=true;
   foreach(var item in pending)item.Release();
   pending.Clear();wake.Release();
  }
 }
}

// Serialize car geometry once per tick. Personal data (e.g. whether a driver
// is a friend) is added only for its recipient. No JSON object allocation per
// car per viewer. Zero HP is always explicit, also for old JSON readers.
sealed class FrameBatch {
 readonly ArrayBufferWriter<byte> cars=new(65536),output=new(16384);
 readonly Utf8JsonWriter w;
 readonly List<(RRCar c,int start,int length)> rows=new(384);
 public FrameBatch(){w=new(cars);}
 public void Begin(){rows.Clear();cars.ResetWrittenCount();}
 public void Add(RRCar c,bool resting=false){
  if(resting){rows.Add((c,0,0));return;}
  int start=cars.WrittenCount;
  w.Reset(cars);w.WriteStartObject();
  w.WriteNumber("id",c.id);w.WriteNumber("kind",c.kind);
  w.WriteNumber("model",c.model);w.WriteNumber("hp",c.hp);
  if(c.paint!=0)w.WriteNumber("paint",c.paint);
  if(c.race!=0)w.WriteNumber("race",c.race);
  if(c.wear!=null)w.WriteString("wear",c.wear);
  if(c.burnUntil>0)w.WriteNumber("burnUntil",c.burnUntil);
  if(c.boost)w.WriteBoolean("boost",true);
  if(c.braking)w.WriteBoolean("braking",true);
  if(c.reverse)w.WriteBoolean("reverse",true);
  if(Math.Abs(c.steering)>.1f)w.WriteNumber("steering",MathF.Round(c.steering,1));
  if(Math.Abs(c.drift)>.1f)w.WriteNumber("drift",MathF.Round(c.drift,1));
  if(c.warp!=0)w.WriteNumber("warp",c.warp);
  if(c.level!=0)w.WriteNumber("level",c.level);
  if(c.ms!=0)w.WriteNumber("ms",c.ms);
  if(c.door!=0)w.WriteNumber("door",c.door);
  if(!string.IsNullOrEmpty(c.name))w.WriteString("name",c.name);
  if(c.ghost)w.WriteBoolean("ghost",true);
  if(c.protectedGrid)w.WriteBoolean("protectedGrid",true);
  if(c.parked)w.WriteBoolean("parked",true);
  w.WriteNumber("x",c.x);w.WriteNumber("z",c.z);w.WriteNumber("yaw",c.yaw);w.WriteNumber("speed",c.speed);
  w.WriteEndObject();w.Flush();
  rows.Add((c,start,cars.WrittenCount-start));
 }
 public Outbox.Item Build(Peer peer,double stamp,long mask,float cool,int weather,bool admin,bool friends){
  output.ResetWrittenCount();w.Reset(output);
  w.WriteStartObject();w.WriteString("op","frame");w.WriteNumber("stamp",stamp);
  w.WriteNumber("mask",mask);w.WriteNumber("cool",cool);w.WriteNumber("weather",weather);
  w.WriteNumber("hp",peer.p.hp);w.WriteNumber("amount",peer.p.cash);w.WriteBoolean("admin",admin);
  w.WriteStartArray("cars");peer.bodies.Begin(stamp);
  foreach(var row in rows){
   var c=row.c;
   float dx=c.x-peer.car.x,dz=c.z-peer.car.z;
   if(c.kind>0&&(!peer.driving||dx*dx+dz*dz>800*800))continue;
   if(row.length==0){peer.bodies.See(c);continue;}
   if(friends&&c.kind==0&&peer.p.friends.Contains(c.id)){
    c.friend=true;
    try{JsonSerializer.Serialize(w,c,Wire.Json);}finally{c.friend=false;}
   }else w.WriteRawValue(cars.WrittenSpan.Slice(row.start,row.length),skipInputValidation:true);
  }
  w.WriteEndArray();w.WriteEndObject();w.Flush();
  int length=output.WrittenCount+1;
  var buffer=ArrayPool<byte>.Shared.Rent(length);
  output.WrittenSpan.CopyTo(buffer);buffer[length-1]=10;
  return new("frame",buffer,length,true);
 }
}
