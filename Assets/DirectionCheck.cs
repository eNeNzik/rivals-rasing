#if RR_BOT || RR_VERIFY
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Rivals {
 void CheckBackOut(){
  // Isolate a single broad-phase cell without changing the generated map.
  // Via Isola now uses the former (16,16) patch. Keep the fixture on open grass.
  V at=XZ(-304,336),f=V.forward,r=V.right;
  int cell=Cell(Tile(at.x),Tile(at.z)),first=barriers.Count,priorId=contactId;
  blocks.TryGetValue(cell,out var old);
  var walls=new List<int>();
  blocks[cell]=walls;
  float oldDamage=damage,oldWear=frontWear;
  void Wall(float x,float z,float width,float depth){
   walls.Add(barriers.Count);
   barriers.Add(new Obstacle(at+XZ(x,z),"wall",width,depth,0));
  }
  void ResetMotion(float speed){
   loc=at;vel=f*speed;boost=false;
   angle=slip=slide=steer=spin=spinOut=breakaway=damage=frontWear=0;
  }
  void Step(float dt,int pedal,bool dirt=false,float grade=0,bool handbrake=false){
   float along=vel.z,side=vel.x;
   Tyres(dt,pedal,0,handbrake,dirt,grade,f,r,ref along,ref side);
   MoveVehicle(f,dt);
  }
  try{
   foreach(int hz in new[]{30,50,60,120}){
    float dt=1f/hz;
    ResetMotion(0);
    Ensure(Clearance(loc)>.45f,"reverse fixture on grass");
    for(int i=0;i<hz/2;i++)Step(dt,-1,true,0,true);
    Ensure(vel==V.zero&&loc==at,"handbrake holds on grass");
    for(int i=0;i<hz;i++)Step(dt,-1,Clearance(loc)>.45f);
    float flat=at.z-loc.z;
    Ensure(flat>1.58f&&flat<1.68f&&vel.z< -3.15f&&vel.z> -3.23f,"reverse from rest on grass "+hz);
    for(int i=0;i<hz/2;i++)Step(dt,0,true);
    Ensure(vel==V.zero,"reverse keeps grass drag");

    ResetMotion(0);
    for(int i=0;i<4*hz;i++){
     float v=vel.z,x=vel.x;
     Tyres(dt,-1,0,false,false,0,f,r,ref v,ref x);
    }
    Ensure(Abs(vel.z+12.5f)<.01f,"reverse limit at 45 km/h");
    ResetMotion(8);
    int braking=0;
    while(vel.z>0&&braking<hz){Step(dt,-1,true);braking++;}
    Ensure(vel.z==0&&braking<hz,"grass braking stops before reverse");
    float stop=loc.z;
    for(int i=0;i<hz;i++)Step(dt,-1,true);
    Ensure(Abs(stop-loc.z-flat)<.01f,"held brake engages reverse on grass");

    ResetMotion(0);damage=.84f;frontWear=.75f;
    for(int i=0;i<hz*2;i++)Step(dt,-1,true,.35f);
    float climb=at.z-loc.z;
    Ensure(climb>4&&vel.z< -3.5f,"sustained uphill reverse on grass "+hz);
    ResetMotion(0);
    for(int i=0;i<hz;i++)Step(dt,-1,true,-.25f);
    Ensure(at.z-loc.z>flat&&vel.z> -6,"downhill reverse on grass");
    Debug.Log($"GRASS_REVERSE_PASS hz={hz} flat1s={flat:F2} uphillDamaged2s={climb:F2} braking={braking*dt:F3}");
   }
   foreach(int hz in new[]{30,50,60,120})foreach(int sign in new[]{1,-1}){
    float dt=1f/hz;
    walls.Clear();
    ResetMotion(sign*.03f);
    Step(dt,-sign);
    Ensure(vel.sqrMagnitude<1e-7f,"opposite pedal stops first");
    Step(dt,-sign);
    Ensure(sign*vel.z<0,"gear changes on hold");

    ResetMotion(2*sign);
    Wall(0,sign*(CarSpec.axle+1.58f+.03f),7,.5f);
    for(int i=0;i<hz;i++)Step(dt,sign);
    Ensure(Abs(loc.z-at.z)<.04f&&damage==0,"solid front/rear wall");
    for(int i=0;i<hz;i++)Step(dt,-sign);
    Ensure((loc.z-at.z)*sign< -1.7f&&damage==0,"drive away from wall");

    // A new contact must still block forward movement even when two
    // existing side contacts cannot both be projected out of the car.
    Wall(-1.54f,0,.5f,7);Wall(1.54f,0,.5f,7);
    ResetMotion(0);
    for(int i=0;i<hz;i++)Step(dt,sign);
    Ensure(Abs(loc.z-at.z)<.04f&&Abs(loc.x-at.x)<.001f,"wedged forward stop");
    damage=.84f;frontWear=.75f;
    for(int i=0;i<hz;i++)Step(dt,-sign,true,sign*.25f);
    Ensure((loc.z-at.z)*sign< -.5f&&Abs(loc.x-at.x)<.001f,"uphill release "+hz+" "+sign);

    walls.Clear();Wall(1.58f,0,.5f,7);
    ResetMotion(3*sign);vel.x=.4f;
    MoveVehicle(f,dt);
    Ensure(Abs(vel.z-3*sign)<.001f&&Abs(vel.x)<.001f,"tangent speed");
    walls.Clear();ResetMotion(-3*sign);
    var wreck=new Vehicle{type=0,hp=0,civil=true};
    ContactBot(wreck,-sign*f*(CarSpec.half+Fleet[0].half),f,r,f,V.zero);
    Ensure(vel.z==-3*sign&&wreck.drift==V.zero&&damage==0,"separating vehicle contact");
   }
  }finally{
   barriers.RemoveRange(first,barriers.Count-first);
   if(old!=null)blocks[cell]=old;else blocks.Remove(cell);
   contactId=priorId;damage=oldDamage;frontWear=oldWear;
   ResetAt(80);
  }
  Debug.Log("BACK_OUT_PASS hz=30/50/60/120 front rear squeeze uphill scrape wreck");
  Record("grass_reverse_pass","30 50 60 120 Hz, rest, braking into reverse, coasting, handbrake, damaged uphill, downhill");
  Record("back_out_pass","both gears, walls, narrow gap, hill start, glancing contact and wreck");
 }
}
#endif
