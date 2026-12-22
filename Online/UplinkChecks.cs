using static System.MathF;
using V=System.Numerics.Vector2;
sealed partial class Host {
 internal (int epoch,float x,float hp,int seq) DriverState(int id){
  lock(gate){
   var a=peers[id];
   return (a.epoch,a.car.x,a.car.hp,a.seq);
  }
 }
}
static partial class NetChecks {
 // Hold traffic BEFORE writing the original ordered input sequence. This
 // tests the server budget on the same TLS connection as gameplay, while
 // --matrix exercises the opposite direction and rendering.
 public static async Task Uplink(){
  Sandbox("Uplink");
  using var host=new Host(new(){bind="127.0.0.1",port=0,civilians=0,racers=0,antiCheat="strict"});
  var loop=host.Run();
  try{
   var (wire,login)=await Join(host,new(),1);using var link=wire;
   await Drive(link);
   int seq=0,errors=0;
   foreach(int ms in new[]{500,1250,2500,5000}){
    host.StageLane(login.id,-925,-3.2f);
    var start=await Until(link,"jump",m=>m.text=="test");
    await Task.Delay(ms);
    const float speed=36;
    float x=start.x;
    int sent=ms/50;
    for(int i=0;i<sent;i++){
     x+=speed*.05f;
     await link.Write(new(){op="move",seq=++seq,epoch=start.epoch,x=x,z=start.z,yaw=start.yaw,
      speed=speed,hp=1,nos=.6f,boost=i<9,drift=7,steering=-4});
    }
    await link.Write(new(){op="ping",seq=++seq});
    await Until(link,"pong",m=>m.seq==seq);
    var state=host.DriverState(login.id);
    bool ok=state.epoch==start.epoch&&Abs(state.x-x)<.02f&&state.seq==seq-1;
    Metric("uplink",new{ms,sent,ok,corrections=state.epoch-start.epoch,shortfall=x-state.x});
    if(!ok)errors++;
   }
   host.StageLane(login.id,-925,-3.2f);
   var reset=await Until(link,"jump",m=>m.text=="test");
   await Task.Delay(1400);
   await link.Write(new(){op="move",seq=++seq,epoch=reset.epoch,x=reset.x+92,z=reset.z,yaw=reset.yaw,hp=1,speed=25});
   var reject=await Until(link,"jump");
   Check(reject.text=="correction"&&Abs(reject.x-reset.x)<.01f,"long silence does not authorize a single jump");
   for(int i=0;i<28;i++){
    await link.Write(new(){op="move",seq=++seq,epoch=reject.epoch,x=reject.x+(i+1)*.84f,z=reject.z,yaw=reject.yaw,hp=1,speed=36});
   }
   reject=await Until(link,"jump");
   Check(reject.text=="correction","movement budget spent once");
   Check(errors==0,"legitimate ordered samples after temporary upstream silence");
   Console.WriteLine("UPLINK_PASS");
  }finally{host.Stop();await loop;}
 }
}
