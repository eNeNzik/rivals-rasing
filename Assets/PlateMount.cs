using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Rivals {
 // Each model shares vertex indices across its instances, never the deformed positions.
 // Only the first dent on a model needs to locate the four corners of each rubber seat.
 sealed class PlateSeat {
  public readonly int[] corner={-1,-1,-1,-1};
  public readonly List<int> backing=new List<int>();
  public PlateSeat(V[] original,Matrix4x4 toCar,V center){
   for(int i=0;i<original.Length;i++){
    V d=toCar.MultiplyPoint3x4(original[i])-center;
    float depth=-Sign(center.z)*d.z;
    if(Abs(d.x)>.256f||Abs(d.y)>.081f||depth<.004f||depth>.205f)continue;
    backing.Add(i);
    // Tools/cars.py: 484 x 139 mm mount with an 8 mm bevel. Its flat face is
    // 6 mm behind the plate centre. Use geometry, independent of FBX vertex order.
    if(Abs(Abs(d.x)-.234f)<.0007f&&Abs(Abs(d.y)-.0615f)<.0007f&&Abs(depth-.006f)<.0007f)
     corner[(d.x>0?1:0)+(d.y>0?2:0)]=i;
   }
  }
 }
 readonly PlateSeat[] plateSeats=new PlateSeat[2*Fleet.Length];
 static V PlateCenter(int type,int end){
  Fit fit=coachFit[type];
  float d=Fleet[type].half+fit.seatDepth;
  return end==0?new V(0,fit.tail,-d):new V(0,fit.chin,d);
 }
 static Matrix4x4 PlateSpace(Vehicle v,Transform shell)=>
  Matrix4x4.Rotate(v.correction)*Matrix4x4.TRS(shell.localPosition,shell.localRotation,shell.localScale);
 static void SetPlatePose(Vehicle v,int end,V center,Q tilt){
  // The unscaled text rows are siblings of the thin plate, in rear/front order.
  int size=v.plates.childCount/2,first=end*size;
  Q rotation=end==0?tilt:tilt*Q.Euler(0,180,0);
  v.plates.GetChild(first).SetLocalPositionAndRotation(center,rotation);
  for(int row=1;row<size;row++){
   float y=size==2?0:(row==1?.026f:-.026f);
   v.plates.GetChild(first+row).SetLocalPositionAndRotation(center+rotation*new V(.017f,y+.003f,-.010f),rotation);
  }
 }
 static void ResetPlates(Vehicle v){
  if(!v.plates)return;
  for(int end=0;end<2;end++)SetPlatePose(v,end,PlateCenter(v.type,end),Q.identity);
 }
 void FitPlates(Vehicle v,Transform shell,V[] original,V[] bent,bool fitBacking=true){
  if(!v.plates)return;
  // Stay in local space even when the car is many kilometres from world origin.
  Matrix4x4 toCar=PlateSpace(v,shell),toMesh=toCar.inverse;
  for(int end=0;end<2;end++){
   V center=PlateCenter(v.type,end);
   var seat=plateSeats[v.type*2+end]??=new PlateSeat(original,toCar,center);
   int[] index=seat.corner;
   if(index[0]<0||index[1]<0||index[2]<0||index[3]<0)continue;
   V a=toCar.MultiplyPoint3x4(bent[index[0]]),b=toCar.MultiplyPoint3x4(bent[index[1]]);
   V c=toCar.MultiplyPoint3x4(bent[index[2]]),d=toCar.MultiplyPoint3x4(bent[index[3]]);
   V right=(b-a+d-c)*.5f,up=(c-a+d-b)*.5f;
   // A hard fold may invert a triangle. Keep the rigid plate facing outwards.
   right.x=Max(.2f,right.x);up.y=Max(.055f,up.y);
   V normal=V.Cross(right,up);
   Q tilt=normal.z>.001f?Q.RotateTowards(Q.identity,Q.LookRotation(normal,V.Cross(normal,right)),45):Q.identity;
   V target=(a+b+c+d)*.25f+tilt*new V(0,0,Sign(center.z)*.006f);
   SetPlatePose(v,end,target,tilt);
   if(!fitBacking)continue;
   // Keep the small bolted patch planar. Independent sine folds here would
   // otherwise push individual corners and grille slats through the lettering.
   foreach(int i in seat.backing){
    V delta=toCar.MultiplyPoint3x4(original[i])-center;
    bent[i]=toMesh.MultiplyPoint3x4(target+tilt*delta);
   }
  }
 }
#if RR_VERIFY
 void CheckPlateMount(){
  // Run in the garage with a named, undamaged car. Test the live Dent, HitBot
  // and Repair paths, including both long player tags and short bot tags.
  void Check(Vehicle v,Mesh mesh,bool rear,bool front){
   V[] points=mesh.vertices;
   Matrix4x4 toCar=PlateSpace(v,v.rig.panels.transform);
   int size=v.plates.childCount/2;
   for(int end=0;end<2;end++){
    Transform plate=v.plates.GetChild(end*size);
    Q inv=Q.Inverse(plate.localRotation);
    float travel=(plate.localPosition-PlateCenter(v.type,end)).magnitude;
    bool hit=end==0?rear:front;
    Ensure(hit?travel>.1f:travel<.0002f,"plate travel "+v.type+"/"+end+" "+travel);
    var seat=plateSeats[v.type*2+end];
    foreach(int i in seat.corner){
     Ensure(i>=0,"plate seat missing "+v.type+"/"+end);
     V p=inv*(toCar.MultiplyPoint3x4(points[i])-plate.localPosition);
     Ensure(Abs(Abs(p.x)-.234f)<.0008f&&Abs(Abs(p.y)-.0615f)<.0008f&&Abs(p.z-.006f)<.0008f,"plate detached "+v.type+"/"+end);
    }
    for(int row=1;row<size;row++){
     Transform ink=v.plates.GetChild(end*size+row);
     V d=inv*(ink.localPosition-plate.localPosition);
     Ensure(Abs(d.z+.010f)<.0001f&&Abs(d.x-.017f)<.0001f&&Q.Angle(ink.localRotation,plate.localRotation)<.1f,"detached driver tag");
    }
   }
  }
  Dent(car,ref panel,ref undamaged,V.forward,V.forward,-CarSpec.axle,.75f,.34f);
  Check(car,panel,true,false);
  Dent(car,ref panel,ref undamaged,new V(.3f,0,-1).normalized,V.forward,CarSpec.axle,.85f,.7f);
  Check(car,panel,true,true);
  Repair();Check(car,panel,false,false);
  var b=Make((car.type+1)%Fleet.Length,0);
  b.Show(new V(8132,32,-1003),Q.Euler(8,90,-5),0,0);
  HitBot(b,V.left,V.right,13,true);Check(b,b.bent,false,true);
  b.cool=0;HitBot(b,V.right,V.right,14,true);Check(b,b.bent,true,true);
  b.body.gameObject.SetActive(false);Destroy(b.bent);Destroy(b.body.gameObject);
  Debug.Log("PLATE_MOUNT_PASS front rear player rival repair");
 }
#endif
}
