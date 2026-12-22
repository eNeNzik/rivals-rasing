using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals{
 readonly List<Vehicle> commuters=new List<Vehicle>();
 public static readonly string[] civilianNames={"Metro","Estate","Delivery","Saloon","Trail","Pickup","Compact","Shuttle","Coupe","Taxi",
  "Sportback","Roadster","Wagon","Tourer","Retro","Electric","Courier","Utility","Ranger","Limo"};
 static readonly int[] civilTypes={1,5,0,3,8,0,2,0,4,7,8,1,2,0,7,2,2,0,2,0};
 readonly string[] fleetColors={"D1D4D9","30434B","A83D34","849290","CEE0DD","515865","307688","E9DAAE"};
 int spawnIndex,skill;
 float spawnTimer,skillTime;
 bool Lane(V pos,out Edge hit,out V mid){
  hit=default;mid=pos;pos.y=0;float best=999;
  if(!ways.TryGetValue(Cell(Tile(pos.x),Tile(pos.z)),out var ids))return false;
  foreach(int i in ids){
   Edge e=edges[i];V near=e.Nearest(pos);float d=(pos-near).sqrMagnitude;
   if(d>=best)continue;
   hit=e;mid=near;best=d;
  }
  return best<hit.width*hit.width;
 }
 void Reward(int reason,float amount){
  if(boost||nitro>=1)return;
  if(skillTime<=0)skillAt=Time.unscaledTime;
  nitro=Min(1,nitro+amount);skill=reason;skillTime=.67f;
 }
 void ChargeBySkill(float dt,float gas,float turn,bool brake,bool dirt,V f,float lateral,float speed){
  skillTime=Max(0,skillTime-dt);
  if(dirt||speed<9||V.Dot(vel,f)<8||boost)return;
  bool drift=Abs(lateral)>3.05f&&Abs(lateral)>speed*.153f&&Abs(lateral)<speed*2.3f;
  if(drift)Reward(1,dt*Lerp(.078f,.17f,InverseLerp(3,16,Abs(lateral))));
  if(Lane(loc,out var roadEdge,out V mid)){
   float along=V.Dot(f,roadEdge.dir);
   float side=V.Dot(Flat(loc)-mid,V.Cross(V.up,roadEdge.dir));
   if(Abs(along)>.86f&&side*Sign(along)<-1.16f&&speed>14)Reward(drift?1:2,dt*.044f);
  }
 }
 void NearPass(Vehicle b,float dt,V f){
  if(b.hp<=0)return;
  b.passTime=Max(0,b.passTime-dt);
  V d=Flat(b.body.position-loc);V heading=b.body.rotation*Q.Inverse(b.correction)*V.forward;
  float gap=V.Dot(f,d),offset=Abs(V.Dot(V.Cross(V.up,f),d));
  if(b.cool>0||d.sqrMagnitude>19*19||actual<14||V.Dot(vel,f)<12||V.Dot(heading,f)<.6f){b.passSide=0;return;}
  if(gap>1&&gap<8&&offset>1.95f&&offset<4.75f)b.passSide=1;
  if(b.passSide==1&&gap<0&&offset>=1.91f&&offset<4.1f)b.passSide=2;
  if(b.passSide==2&&gap< -4.6f&&gap> -12&&offset<2.15f&&b.passTime==0){
   b.passSide=0;b.passTime=5;Reward(3,b.civil?.073f:.155f);Record("cut_in",b.civil?"traffic":"rival");
  }
 }
 void ClearTraffic(){
  foreach(var b in commuters){if(b.bent)Destroy(b.bent);Destroy(b.body.gameObject);}
  commuters.Clear();spawnTimer=0;
 }
 void SpawnTraffic(){
  if(commuters.Count>=civilLimit)return;
  Edge e;int sign;float offset;V p,dir;
  if(!TrySpot(out e,out sign,out offset,out p,out dir))return;
  int model=modelIndex++%civilianNames.Length;
  var b=Make(civilTypes[model],spawnIndex++%fleetColors.Length,civilianNames[model]);
  b.hp=.51f;b.pace=11+(spawnIndex*7)%9;
  Place(b,e,sign,offset,p,dir);commuters.Add(b);
 }
 void TrafficStep(float dt,V f,V r){
  spawnTimer-=dt;
  if(commuters.Count<CivilTarget&&spawnTimer<=0){
   spawnTimer=.048f;
   int batch=Min(3,CivilTarget-commuters.Count);
   for(int i=0;i<batch;i++)SpawnTraffic();
  }
  for(int i=commuters.Count-1;i>=0;i--){
   var b=commuters[i];
   if(b.hp>0&&Flat(loc-b.position).sqrMagnitude>Max(1600,lotsRadius)*Max(1600,lotsRadius)&&!InTrafficView(b.position)&&Flat(b.origin-loc).sqrMagnitude>370*370){
    if(TrySpot(out var edge,out int sign,out float offset,out V p,out V dir))Place(b,edge,sign,offset,p,dir);
   }
   if(b.hp>0)Civilian(dt,b,f,r);
   // Move the actual damaged object out of the respawn pool. The same
   // wreck simulation as retired racers runs even when traffic is disabled.
   if(b.hp<=0){commuters.RemoveAt(i);salvage.Add(b);}
  }
 }
 void SkillTag(){
  if(skillTime<=0||!driving)return;
  SignalPanel(1393,549,298,43,Bolt,Ice,"+ N₂O   /   "+(skill==1?T("Дрифт","Drift"):skill==2?T("Зустрічна","Oncoming"):T("Підрізання","Cut-in")),Time.unscaledTime-skillAt,skillTime,.67f);
 }
}
