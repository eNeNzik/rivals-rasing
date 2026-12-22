sealed partial class Host {
 internal bool WaitingInGarage(int id){
  lock(gate)return !peers[id].driving&&peers[id].car.parked;
 }
 internal void DepotProgress(int id,long mask){
  lock(gate){
   if(cfg.sharedMap)store.mask=mask;
   else peers[id].p.mask=mask;
  }
 }
}
static partial class NetChecks{
 static async Task CheckRegionalGarages(){
  foreach(bool shared in new[]{false,true}){
   Sandbox(shared?"DepotTeam":"DepotDriver");
   var opt=new Options{bind="127.0.0.1",port=0,racers=0,civilians=0,sharedMap=shared,
    savePosition=true,economy=shared?"hybrid":"dedicated"};
   var vault=new Vault();
   int accepted=0,denied=0;
   using(var host=new Host(opt)){
    var running=host.Run();
    try{
     var (link,w)=await Join(host,vault);
     using var owner=link;
     foreach(int mask in new[]{0,1,7}){
      host.DepotProgress(w.id,mask);
      for(int i=-1;i<=RRWorld.Garages;i++){
       bool unlocked=i>=0&&i<RRWorld.Garages&&(i<4||mask==7||mask==1&&i!=7&&i!=9);
       await owner.Write(new(){op="drive",home=i,n=0});
       if(!unlocked){
        await owner.Write(new(){op="ping",seq=637});
        await Until(owner,"pong",p=>p.seq==637);
        if(!host.WaitingInGarage(w.id))throw new Exception("Locked garage "+i+" mask="+mask);
        denied++;continue;
       }
       var jump=await Until(owner,"jump");
       if(jump.home!=i||jump.text!="drive")throw new Exception("Unexpected start "+i);
       await Until(owner,"frame",m=>m.cars.Any(c=>c.id==w.id&&c.door==i+1));
       host.StageTrip(w.id,5,i);
       var arrival=await Until(owner,"jump");
       await owner.Write(new(){op="depot",epoch=arrival.epoch,flag=true});
       var receipt=await Until(owner,"garage");
       if(receipt.home!=i||receipt.n!=5||receipt.mask!=mask||receipt.flag||!host.WaitingInGarage(w.id))
        throw new Exception("Invalid garage deposit "+i);
       accepted++;
      }
     }
     // A once unlocked depot must not survive a map reset on login.
     host.DepotProgress(w.id,0);
    }finally{host.Stop();await running;}
   }
   using var restarted=new Host(opt);
   var task=restarted.Run();
   try{
    var (again,w)=await Join(restarted,vault);using var conn=again;
    Check(w.home==0&&!w.flag&&w.mask==0&&accepted==28&&denied==17,"garage gates "+opt.economy+" restored after reset");
    Console.WriteLine($"DEPOT_NET_PASS shared={shared} opened={accepted} denied={denied}");
   }finally{restarted.Stop();await task;}
  }
 }
}
