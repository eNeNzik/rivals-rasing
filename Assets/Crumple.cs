using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 // Work in metres, independently of frame rate, camera and network interpolation.
 // The same pressure field is replayed by a late joiner from the server's marks.
 readonly struct Crush {
  public readonly V at,into;
  readonly V across;
  readonly float pressure,span,travel,depth,axle,tyre;
  public Crush(V direction,float station,float amount,Vehicle v){
   into=Flat(direction).normalized;
   across=V.Cross(V.up,into);
   float half=Fleet[v.type].half;
   axle=Fleet[v.type].axle;
   tyre=v.radius;
   at=new V(-into.x*Fleet[v.type].width,.57f,Clamp(station-into.z*(half-axle),-half,half));
   pressure=Clamp01(amount);
   float nose=Abs(into.z);
   span=1/(.49f+pressure*.559f+.29f*nose);
   depth=1/(.612f+pressure*.723f+.23f*nose);
   travel=(.027f+.347f*pressure+.052f*pressure*pressure)*Lerp(.58f,1,nose);
  }
  public V Push(V p){
   V delta=p-at;
   float inwards=V.Dot(delta,into);
   float sideways=V.Dot(delta,across);
   float d=sideways*span;
   float intrusion=Max(0,inwards-.163f)*depth;
   float h=delta.y*1.156f;
   float t=1-d*d-h*h-intrusion*intrusion;
   if(t<=0||inwards<-.68f)return V.zero;
   // Wheel housings, the floor rail and the passenger cell are stiffer than
   // the outer fenders, bumper skin and the centre of the bonnet.
   float circle=Sqrt(Sqr(Abs(p.z)-axle)+Sqr(p.y-tyre))-tyre;
   float tyreGap=SmoothStep(.17f,1,InverseLerp(0,.198f,circle));
   float wheel=Lerp(1,tyreGap,InverseLerp(.48f,.756f,Abs(p.x)));
   float rail=Lerp(.43f,1,InverseLerp(.102f,.478f,p.y));
   float cabin=Lerp(1,.263f,InverseLerp(.764f,1.092f,p.y));
   float absorb=t*t*(2-t)*rail*wheel*cabin;
   float crease=Sin((inwards-.044f)*18+1.8f*sideways+1.94f*delta.y);
   float ripple=Sin(39*inwards+18*delta.y-1.6f*sideways);
   float buckle=(.16f+.42f*crease+.121f*ripple)*InverseLerp(.293f,.735f,p.y);
   float roll=Abs(into.z)>.58f?1:.434f;
   V move=into*(.881f-.122f*crease)+V.up*roll*buckle+across*(.228f*d+.096f*ripple);
   return move*travel*absorb;
  }
  static float Sqr(float v)=>v*v;
 }
 sealed class Attachment {
  public readonly Transform part;
  public readonly V seat;
  public readonly Q pose;
  public readonly MeshRenderer skin;
  public bool loose;
  public float strain;
  public Attachment(Transform t){
   part=t;seat=t.localPosition;pose=t.localRotation;skin=t.GetComponent<MeshRenderer>();
  }
  public void Reset(){
   if(!part)return;
   part.SetLocalPositionAndRotation(seat,pose);
   if(loose)part.gameObject.SetActive(true);
   loose=false;strain=0;
  }
 }
 void MountPieces(Vehicle v,Crush stamp,float force,bool repeat){
  var g=v.rig;
  foreach(var a in g.mounts){
   if(a==null||a.loose)continue;
   V push=stamp.Push(a.seat);
   bool mirror=Abs(a.seat.x)>.21f;
   // Rear wings transmit the impact through the mounts and hatch below.
   // Measure from the base of this structure, not the top of the blade.
   V foot=a.seat;
   if(!mirror)foot.y=Min(.897f,foot.y);
   float range=V.Distance(foot,stamp.at);
   float proximity=Clamp01(1-(range-.4f)/(mirror?1.09f:1.02f));
   if(proximity<=.01f&&push.sqrMagnitude<.000001f)continue;
   a.strain+=proximity*force;
   if(a.strain>(mirror?.492f:.73f)&&force>.325f){
    if(repeat)DropFitting(v,a,stamp.into,force);
    a.loose=true;a.part.gameObject.SetActive(false);
   }else{
    a.part.localPosition+=push;
    float twist=Min(a.strain,1)*(mirror?64:20);
    a.part.localRotation=Q.Euler(twist*.621f,twist*Sign(a.seat.x),twist*.34f)*a.pose;
   }
  }
 }
 void Dent(Vehicle subject,ref Mesh panel,ref V[] undamaged,V normal,V f,float axle,float force,float damage,bool effects=true){
  if(!panel){
   var mf=subject.rig.panels.transform.GetComponent<MeshFilter>();
   // Impacts are discrete. An unchanged dynamic buffer is exceptionally
   // expensive to reuse across depth, reflection and cascaded shadow passes.
   panel=mf.mesh;undamaged=panel.vertices;
  }
  var g=subject.rig;
  V n=Q.Inverse(Q.LookRotation(f))*normal;
  if(!subject.forwardZ)n=Q.Euler(0,180,0)*n;
  Crush stamp=new Crush(n,axle,force,subject);
  var shell=subject.rig.panels.transform;
  // Authoring and QA enforce an unscaled, zero-origin Shell. Only child parts
  // have non-zero pivots. No world-position subtraction at map boundaries.
  V[] working=g?.distorted;
  if(working==null||working.Length!=undamaged.Length){
   working=panel.vertices;
   if(g!=null)g.distorted=working;
  }
  for(int i=0;i<working.Length;i++){
   V original=undamaged[i];
   V move=stamp.Push(original);
   if(move.sqrMagnitude<.00000000001f)continue;
   float limit=Lerp(.298f,.597f,InverseLerp(.66f,1.57f,Abs(original.z)));
   V dent=V.ClampMagnitude(working[i]-original+move,limit);
   dent.y=Max(-original.y*.613f,dent.y);
   working[i]=original+dent;
  }
  FitPlates(subject,shell,undamaged,working);
  panel.vertices=working;panel.RecalculateBounds();panel.RecalculateNormals();
  if(g==null)return;
  g.hit2=g.hit1;g.hit1=g.hit;
  g.hit=new Vector4(stamp.at.x,stamp.at.y,stamp.at.z,force);
  g.wear=damage;
  MountPieces(subject,stamp,force,effects);ShiftExhaust(g,stamp);ShiftLights(g,stamp);g.Sync();
  if(effects)CollisionFX(subject,stamp,force,damage);
 }
}
