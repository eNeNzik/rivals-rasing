using System.Net;
using System.Text.Json;
using System.Numerics;
sealed partial class Host {
 public void Stage(int id,int course){
  lock(gate){
   var a=peers[id];a.shield=0;var q=Point(world.courses[course-1],0);
   Jump(a,q.X,q.Y,0,"test");
  }
 }
 // Set up a trip at the garage without relying on a long manual drive.
 public void StageTrip(int id,int cash){
  lock(gate){
   var a=peers[id];var q=world.doors[0];a.shield=0;a.p.hp=.59f;a.p.cash=cash;
   Jump(a,q.x,q.z,0,"test");
  }
 }
 public void FinishFixture(int id){
  lock(gate){
   var a=peers[id];var game=games[a.car.race];var r=world.courses[game.id-1];game.start=Now-.1;
   while(a.car.race!=0){
    var q=Point(r,r.gates[a.gate]);CheckGate(a,q-Vector2.UnitX,q+Vector2.UnitX);
   }
  }
 }
 public bool Running(int n){lock(gate)return games.ContainsKey(n);}
}
static class NetChecks {
 static void Check(bool ok,string label){if(!ok)throw new Exception("CHECK FAILED "+label);Console.WriteLine("PASS "+label);}
 static async Task<RRPacket> Until(Link link,string kind,Func<RRPacket,bool> filter=null){
  using var end=new CancellationTokenSource(6000);
  while(true){var msg=await link.Receive(end.Token,2097152);if(msg.op==kind&&(filter==null||filter(msg)))return msg;}
 }
 static async Task<(Link link,RRPacket hello)> Join(Host host,Vault vault,int n=0){
  using var end=new CancellationTokenSource(8000);
  var link=await Link.Dial("127.0.0.1",host.Port,end.Token);
  var greet=await link.Receive(end.Token);
  var auth=vault.Sign(link.Pin,greet,new(){name="Pilot"+n});
  if(n==-1)auth.protocol++;
  await link.Write(auth);
  return(link,await link.Receive(end.Token));
 }
 static async Task<RRPacket> Drive(Link a){
  await a.Write(new(){op="drive",home=0,n=0});
  return await Until(a,"jump");
 }
 public static async Task Run(){
  var folder=Path.Combine(Path.GetTempPath(),"ValdoriaTest-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(folder);Directory.SetCurrentDirectory(folder);
  var opt=new Options{port=0,bind="127.0.0.1",maxPlayers=0,civilians=5,racers=2};
  var vault=new Vault();var vault2=new Vault();
  int first;
  using(var host=new Host(opt)){
   var running=host.Run();
   var (a,w)=await Join(host,vault);
   using var a0=a;
   first=w.id;
   Check(w.op=="welcome"&&w.shared&&!w.savePosition,"hybrid intro");
   var (dup,d)=await Join(host,vault);dup.Dispose();Check(d.text=="ALREADY CONNECTED","duplicate key refused");
   var (old,v)=await Join(host,new(),-1);old.Dispose();Check(v.text=="VERSION","incompatible protocol");
   var (b,second)=await Join(host,vault2,1);using var b0=b;
   await Drive(a);await Drive(b);host.Stage(first,1);host.Stage(second.id,1);
   var at=await Until(a,"jump");var bt=await Until(b,"jump");
   await a.Write(new(){op="admin",text="stop"});Check((await Until(a,"text")).text=="Denied","unauthorized command");
   await a.Write(new(){op="begin",seq=1,epoch=at.epoch});
   await a.Write(new(){op="end",seq=1,epoch=at.epoch,x=999});
   Check((await Until(a,"reset")).sec>1,"early reset refused");
   await a.Write(new(){op="abort",seq=1,epoch=at.epoch});
   await a.Write(new(){op="end",seq=1,epoch=at.epoch});
   Check((await Until(a,"reset")).cool==0,"release has no cooldown");
   await a.Write(new(){op="begin",seq=2,epoch=at.epoch});await Task.Delay(3170);
   await a.Write(new(){op="end",seq=2,epoch=at.epoch,x=999,z=999});
   var reset=await Until(a,"jump");
   Check(reset.cool>4&&reset.epoch>at.epoch&&Math.Abs(reset.x-at.x)<10,"server selects road and cooldown");
   await a.Write(new(){op="begin",seq=3,epoch=reset.epoch});
   Check((await Until(a,"reset")).cool>3,"cooldown enforced");
   await a.Write(new(){op="move",seq=5,epoch=reset.epoch,x=5000,z=0,speed=1000,hp=1});
   var correction=await Until(a,"jump");
   Check(correction.x==reset.x&&correction.text=="correction","movement rollback");
   await a.Write(new(){op="create",n=1,epoch=correction.epoch});
   var grid=await Until(a,"jump");await Until(a,"grid");await Until(b,"invite");
   await b.Write(new(){op="inviteStart",n=1,epoch=bt.epoch});await Task.Delay(3170);
   await b.Write(new(){op="join",n=1,epoch=bt.epoch});await Until(b,"grid");
   await a.Write(new(){op="cancel",epoch=grid.epoch});await Until(a,"cancel");
   Check(host.Running(1),"rival remains after host cancellation");
   host.FinishFixture(second.id);
   var won=await Until(b,"finish");
   Check(won.amount>0&&(won.mask&1)!=0,"race award and immediate map progress");
   b.Dispose();
   host.StageTrip(first,215);var atDoor=await Until(a,"jump");
   await a.Write(new(){op="depot",flag=true,epoch=atDoor.epoch});
   var receipt=await Until(a,"garage");
   Check(receipt.flag&&receipt.n==215&&receipt.garage==null,"hybrid deposit followed by disconnect");
   await a.Write(new(){op="bye"});await Task.Delay(250);
   var (again,afterLoss)=await Join(host,vault2,1);
   var fresh=await Drive(again);
   Check(!afterLoss.flag&&(afterLoss.mask&1)!=0&&fresh.amount==0&&fresh.hp==1,"abrupt exit drops trip only and keeps race");
   again.Dispose();await Task.Delay(200);
   var many=new List<Link>();
   for(int i=0;i<32;i++){var (peer,hi)=await Join(host,new(),i);if(hi.op!="welcome")throw new Exception("load");many.Add(peer);}
   Check(host.Command("status").Contains("online 32"),"32 concurrent TLS connections");
   foreach(var peer in many)peer.Dispose();
   host.Stop();await running;
  }
  opt.savePosition=true;opt.economy="dedicated";
  using(var host=new Host(opt)){
   var running=host.Run();
   var (a,w)=await Join(host,vault);
   Check(w.id==first&&!w.flag&&!w.shared&&w.garage!=null,"persistent ID and separate garage");
   var j=await Drive(a);host.Stage(first,1);var stage=await Until(a,"jump");
   await a.Write(new(){op="move",epoch=stage.epoch,seq=1,x=stage.x,z=stage.z,hp=.63f,nos=1});
   await Until(a,"frame",x=>x.hp<.7f);
   await a.Write(new(){op="bye"});await Task.Delay(200);a.Dispose();
   var (r,hi)=await Join(host,vault);var spawn=await Until(r,"jump");
   Check(hi.flag&&spawn.text=="resume"&&spawn.hp==.63f,"resume position and damage");
   host.StageTrip(first,410);var atDoor=await Until(r,"jump");
   await r.Write(new(){op="depot",flag=true,epoch=atDoor.epoch});
   var receipt=await Until(r,"garage");
   Check(!receipt.flag&&receipt.garage.bank==410,"dedicated deposit retains connection");
   await r.Write(new(){op="shop",n=0,text="tune",k=0});
   var shop=await Until(r,"shop");Check(shop.garage.bank==60&&shop.garage.tune[0]==1,"dedicated upgrades debit server only");
   r.Dispose();host.Stop();await running;
  }
  opt.economy="hybrid";
  using(var host=new Host(opt)){
   var running=host.Run();var (u,w)=await Join(host,vault);
   await Drive(u);host.StageTrip(w.id,304);await Until(u,"jump");u.Dispose();await Task.Delay(260);
   var (v,w2)=await Join(host,vault);var resumed=await Until(v,"jump");
   Check(w2.flag&&w2.shared&&resumed.hp==.59f&&resumed.amount==304,"hybrid retained trip after reconnect");
   await v.Write(new(){op="depot",epoch=resumed.epoch,flag=true});
   var receipt=await Until(v,"garage");
   Check(!receipt.flag&&receipt.n==304,"hybrid with position enabled stays online");
   v.Dispose();host.Stop();await running;
  }
  Console.WriteLine("NET_TEST_PASS");
 }
}
