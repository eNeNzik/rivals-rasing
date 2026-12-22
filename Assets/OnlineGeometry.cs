#if RR_BOT
using UnityEngine;
using System.Linq;
using V=UnityEngine.Vector3;
public partial class Rivals {
 void ExportGeometry(){
  RRPoint Pt(V p)=>new RRPoint{x=p.x,z=p.z};
  RRPath Road(V[] v,float width)=>new RRPath{width=width,x=v.Select(p=>p.x).ToArray(),y=v.Select(p=>p.y).ToArray(),z=v.Select(p=>p.z).ToArray()};
  RRSpec SpecOf(int i,string civil=null){
   var spec=Fleet[i];
   var box=new RRSpec{width=spec.width,half=spec.half+.06f,wheelbase=2*spec.axle,
    accel=spec.accel,brake=BaseBrake(i),speed=spec.speed,handling=spec.handling};
   if(civil!=null){
    var model=Resources.Load<GameObject>(civil).transform;
    V size=model.Find("Shell").GetComponent<MeshRenderer>().bounds.size;
    // Mirrors are separate breakaway pieces and excluded from Shell.
    box.half=size.z*.5f;box.width=size.x*.5f;
    box.wheelbase=Mathf.Abs(model.Find("WheelFL").localPosition.z-model.Find("WheelRL").localPosition.z);
   }
   Ensure(box.wheelbase>2&&box.width>.75f&&box.half>1.78f,"vehicle footprint "+civil);
   return box;
  }
  var forest=new System.Collections.Generic.List<float>();
  foreach(var g in groves.Values)foreach(var p in g.trees)if(p.trunk>0){
   forest.Add(p.p.x);forest.Add(p.p.z);forest.Add(p.trunk);
  }
  RRMould FormOf(string kind){
   var shapes=fallenKits[kind];
   var ends=new int[shapes.Length];
   var points=new System.Collections.Generic.List<float>();
   for(int i=0;i<shapes.Length;i++){
    foreach(var pt in shapes[i]){points.Add(pt.x);points.Add(pt.y);points.Add(pt.z);}
    ends[i]=points.Count;
   }
   return new RRMould{name=kind,ends=ends,xyz=points.ToArray()};
  }
  var data=new RRWorld{
   moulds=loose.Keys.Select(k=>barriers[k].kind).Distinct().Select(FormOf).ToArray(),
   version=RRPacket.Map,forest=forest.ToArray(),
   racers=Fleet.Select((_,i)=>SpecOf(i)).ToArray(),traffic=civilianNames.Select((name,i)=>SpecOf(civilTypes[i],name)).ToArray(),
   roads=routes.Select(r=>{
    var road=Road(r.path,r.width);
    road.approach=r.sharedApproach;road.gravel=r.gravel;
    road.options=r.choices.Select(t=>new RRTurn{signal=SignalCode(t.gate,r.id),target=t.route,node=junctions.IndexOf(t.gate),enter=t.enter,exit=t.exit}).ToArray();
    return road;
   }).ToArray(),
   courses=meets.Select(m=>{
    var r=Road(m.path,m.width.Min());
    r.breadth=m.width;r.pace=m.pace;r.prize=m.purse;r.laps=m.laps;
    r.loose=m.path.Select(p=>LooseRoad(p)?1:0).ToArray();
    r.title=m.name;r.need=m.need;r.deadline=m.seconds;
    r.gates=Enumerable.Range(0,m.gates+1).Select(m.Gate).ToArray();return r;
   }).ToArray(),
   garages=garages.Select(Pt).ToArray(),doors=doors.Select(Pt).ToArray(),exits=exits.Select(Pt).ToArray(),
   pumps=stations.Select(a=>new RRPoint{id=a.road,w=a.along,h=a.offset*a.sign,x=a.point.x,z=a.point.z,yaw=Quaternion.LookRotation(a.forward).eulerAngles.y}).ToArray(),
   objects=barriers.Select((o,i)=>new RRPoint{x=o.p.x,z=o.p.z,w=o.w,h=o.h,yaw=Quaternion.LookRotation(o.forward).eulerAngles.y,
    kind=loose.ContainsKey(i)?o.kind:null,id=i,level=o.level}).ToArray(),
   speed=Fleet.Select(c=>c.speed).ToArray(),price=Fleet.Select(c=>c.price).ToArray()
  };
  Ensure(data.roads.Length>100&&data.objects.Length>10000&&data.courses.Length==EventCount,"online geometry");
  System.IO.File.WriteAllText("Valdoria.json",JsonUtility.ToJson(data));
  Debug.Log("WORLD_EXPORT_PASS "+data.courses.Length+" courses "+data.roads.Length+" roads "+data.objects.Length+" solids "+forest.Count/3+" trees "+data.traffic.Length+" civilian models "+junctions.Count+" crossings");
 }
}
#endif
