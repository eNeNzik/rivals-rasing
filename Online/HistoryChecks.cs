using V=System.Numerics.Vector2;
sealed partial class Host {
 internal void CheckVisibleReport(){
  lock(gate){
   using var link=new Link();
   var a=new Peer{driving=true,link=link,p=new Profile{id=801},car=new RRCar{id=801,x=205,z=-286,yaw=90,speed=27},heading=V.UnitX};
   a.car.hp=a.p.hp=1;
   var b=new Bot{speed=18,car=new RRCar{id=-712,kind=2,z=-286,yaw=90,speed=11,warp=3}};
   b.car.x=a.car.x+Specs(a.car).half+Specs(b.car).half+.009f;
   peers[a.p.id]=a;ai.Add(b);Collect();
   var c=b.car;
   try{
    var time=Now+1;
    RememberPose(c,time);
    var pos=Pos(c);
    c.x+=2.2f;RememberPose(c,time+.2);
    V from=Pos(a.car)-.3f*V.UnitX;
    var msg=new RRPacket{op="touch",k=c.warp,n=c.id,stamp=time,contactX=pos.X,contactZ=pos.Y};
    bool Submit()=>ConfirmTouch(a,msg,from,time+.2);
    void Must(bool ok,string s){if(!ok)throw new Exception("Touch check "+s);}
    Must(!Crash(a.car,c,time+.2),"separated now");
    cfg.serverCollisionCheck=true;
    Must(!Submit(),"strict mode");
    cfg.serverCollisionCheck=false;
    msg.n=-601;Must(!Submit(),"unknown driver");msg.n=c.id;
    msg.k=2;Must(!Submit(),"before teleport");msg.k=c.warp;
    msg.contactX+=13;Must(!Submit(),"wrong sighting");msg.contactX=pos.X;
    msg.stamp-=.7;Must(!Submit(),"stale tick");msg.stamp=time;
    c.ghost=true;Must(!Submit(),"ghost flag");c.ghost=false;
    cfg.botCollision=false;Must(!Submit(),"disabled pair");cfg.botCollision=true;
    var before=Pos(c);
    Must(Submit()&&a.car.hp<1&&c.hp<1&&a.car.speed<26,"verified old crossing");
    float body=a.car.hp,other=c.hp;
    Must(!Submit()&&a.car.hp==body&&c.hp==other&&Pos(c)==before,"duplicate and no rewind");
    Console.WriteLine("VISIBLE_CONTACT_PASS delayed=200ms duplicate=0 disabled=1 ghost=1");
   }finally{
    peers.Remove(a.p.id);ai.Remove(b);Collect();
   }
  }
 }
}
