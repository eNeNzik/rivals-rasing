#if RR_BOT
using UnityEngine;
using System.Linq;
using V=UnityEngine.Vector3;
public partial class Rivals {
 void ExportGeometry(){
  RRPoint Pt(V p)=>new RRPoint{x=p.x,z=p.z};
  RRPath Road(V[] v,float width)=>new RRPath{width=width,x=v.Select(p=>p.x).ToArray(),z=v.Select(p=>p.z).ToArray()};
  var data=new RRWorld{
   roads=routes.Select(r=>Road(r.path,r.width)).ToArray(),
   courses=meets.Select(m=>{
    var r=Road(m.path,routes[m.route].width);
    r.title=m.name;r.need=m.need;r.deadline=m.seconds;
    r.gates=Enumerable.Range(0,m.gates+1).Select(m.Gate).ToArray();return r;
   }).ToArray(),
   garages=garages.Select(Pt).ToArray(),doors=doors.Select(Pt).ToArray(),exits=exits.Select(Pt).ToArray(),
   pumps=stations.Select(a=>new RRPoint{x=a.point.x,z=a.point.z,yaw=Quaternion.LookRotation(a.forward).eulerAngles.y}).ToArray(),
   objects=barriers.Select((o,i)=>new RRPoint{x=o.p.x,z=o.p.z,w=o.w,h=o.h,yaw=Quaternion.LookRotation(o.forward).eulerAngles.y,
    kind=loose.ContainsKey(i)?o.kind:null,id=i}).ToArray(),
   speed=Fleet.Select(c=>c.speed).ToArray(),price=Fleet.Select(c=>c.price).ToArray()
  };
  Ensure(data.roads.Length>100&&data.objects.Length>10000&&data.courses.Length==6,"online geometry");
  System.IO.File.WriteAllText("Valdoria.json",JsonUtility.ToJson(data));
  Debug.Log("WORLD_EXPORT_PASS "+data.roads.Length+" roads "+data.objects.Length+" solids");
 }
}
#endif
