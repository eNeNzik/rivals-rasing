using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 class Prop {
  // Standalone pivots are needed only for custom assemblies and impacts.
  Transform pivot;
  public Transform owner;
  public string label;
#if !RR_BOT
  public PlantDraw batch;
#endif
  public Transform t{
   get{
    if(!pivot){
     pivot=new GameObject(label).transform;pivot.gameObject.layer=9;
     pivot.SetParent(owner,false);pivot.SetPositionAndRotation(basePos,rest);
    }
    return pivot;
   }
   set{pivot=value;}
  }
  public V basePos,dir;public Q rest;public float time,fall,arc;
  public FallenBody debris;
 }
 Dictionary<string,Mesh> kits=new Dictionary<string,Mesh>();
 Dictionary<int,Prop> loose=new Dictionary<int,Prop>();
 HashSet<int> broken=new HashSet<int>();
 List<Prop> falling=new List<Prop>();
 Mesh Prefab(string key){
  if(kits.TryGetValue(key,out Mesh old))return old;
  var v=new List<V>();var tr=new List<int>();var colors=new List<Color>();
  var shapes=new List<V[]>();
  void Piece(string hex,V a,V b,float d,bool round=true,float depth=0){
   var m=round?pipe:cube;var q=Q.FromToRotation(V.up,b-a);
   int start=v.Count;var matrix=Matrix4x4.TRS((a+b)*.5f,q,new V(d,(a-b).magnitude,depth==0?d:depth));
   ColorUtility.TryParseHtmlString("#"+hex,out var c);
   var points=m.vertices;
   for(int j=0;j<points.Length;j++){points[j]=matrix.MultiplyPoint3x4(points[j]);v.Add(points[j]);colors.Add(c);}
   shapes.Add(points);
   foreach(var i in m.triangles)tr.Add(i+start);
  }
  V U(float h)=>V.up*h;
  if(key=="bench"){
   void Slat(string color,float x,float y,float z,float w,float h,float d){
    var p=new V(x,y,z);
    Piece(color,p-U(h*.5f),p+U(h*.5f),w,false,d);
   }
   for(int j=-2;j<=2;j++)Slat("B6763D",0,.49f,j*.117f,2.13f,.063f,.102f);
   for(int j=0;j<4;j++)Slat("AD6632",0,.63f+.132f*j,-.28f-.026f*j,2.13f,.106f,.06f);
   for(int s=-1;s<=1;s+=2){
    Slat("283841",s*.81f,.269f,0,.1f,.56f,.52f);
    Slat("283841",s*.81f,.711f,-.362f,.065f,.84f,.074f);
    Slat("283841",s*.943f,.694f,0,.072f,.05f,.51f);
    Slat("283841",s*.943f,.581f,.226f,.072f,.22f,.069f);
   }
  }else if(key=="bin"){
   Piece("273C45",V.zero,U(.981f),.592f);
   Piece("B7C9B5",U(.84f),U(.891f),.64f);
  }else if(key=="speed"){
   Piece("7C898E",U(-.097f),U(2.382f),.095f);
   var center=U(2.429f)+V.forward*.07f;
   Piece("657477",center-V.forward*.024f,center+V.forward*.024f,.847f);
  }else if(key=="trafficlamp"){
   Piece("333D40",U(-.15f),U(.812f),.351f);
   Piece("52605D",U(.722f),U(4.32f),.175f);
   Piece("E5A936",U(.823f),U(.945f),.313f);
   Piece("E6DDBC",U(3.032f),U(4.589f),.566f,false,.171f);
   Piece("1F2827",U(3.079f)+V.forward*.098f,U(4.533f)+V.forward*.098f,.494f,false,.198f);
   for(int k=-1;k<=1;k++){
    var shade=U(3.996f+.454f*k)+V.forward*.307f;
    Piece("202B29",shade,shade+U(.047f),.382f,false,.232f);
   }
   Piece("404342",U(1.323f)+V.forward*.087f,U(1.722f)+V.forward*.087f,.178f,false,.154f);
  }else if(key=="lamp"||key=="citylamp"){
   float h=key=="lamp"?8.7f:6.5f;
   Piece("323D45",U(-.18f),U(1.14f),.42f);Piece("939DA3",U(1),U(h),.194f);Piece("E89F31",U(.82f),U(.99f),.442f);
   V last=U(h);
   for(int j=1;j<=5;j++){
    V b=U(h+.94f*Sin(j*.31416f))+V.forward*(1-Cos(j*.31416f))*1.45f;
    Piece("637585",last,b,.154f);last=b;
   }
   last+=V.forward*.45f;
   Piece("293743",last-U(.08f),last+U(.08f),.52f,false,1.48f);
   Piece("FFF3D6",last-U(.15f),last-U(.08f),.41f,false,1.2f);
  }else if(key=="bend"){
   Piece("7A8688",U(-.152f),U(1.968f),.104f);
   Piece("EAECDE",U(1.316f),U(2.389f),1.134f,false,.096f);
   Piece("222930",U(1.365f),U(2.34f),1.04f,false,.139f);
   for(int s=-1;s<=1;s+=2)for(int j=-1;j<=1;j+=2)
    Piece("FFCE34",new V(-.227f,1.851f+j*.369f,s*.087f),new V(.252f,1.851f,s*.087f),.169f,false,.029f);
  }else if(key=="marker"){
   Piece("F9F9E7",U(-.12f),U(.92f),.18f,false);
   Piece("282D36",U(.66f),U(.99f),.2f,false);
   Piece("FF9B1D",U(.75f),U(.9f),.219f,false);
  }else{
   Piece("798994",U(-.15f),U(2.38f),.134f);
   Piece("1E2832",U(1.72f),U(2.89f),1.22f,false,.13f);
   for(int i=-1;i<=1;i+=2)Piece("FFBD2A",new V(-.36f,2.32f+i*.451f,.013f),new V(.26f,2.32f,.013f),.19f,false,.17f);
  }
  Mesh mesh=new Mesh{vertices=v.ToArray(),triangles=tr.ToArray(),colors=colors.ToArray()};
  mesh.RecalculateNormals();kits[key]=mesh;fallenKits[key]=shapes.ToArray();return mesh;
 }
 void Roadside(string key,V at,V dir,float radius){
  if(Clearance(at)<radius+.18f||Reserved(at))return;
  PlaceProp(key,Ground(at,-.1f),dir,radius);
 }
 void PlaceProp(string key,V p,V dir,float radius,float depth=0){
  int id=barriers.Count;
  Block(p,key,radius,depth,Q.LookRotation(Flat(dir)).eulerAngles.y);if(id==barriers.Count)return;
  var yaw=Q.LookRotation(Flat(dir));
  var prop=loose[id]=new Prop{owner=root,label=key,basePos=p,rest=yaw};
  var shape=Prefab(key);
#if !RR_BOT
  if(key=="speed"||key=="trafficlamp"||!SystemInfo.supportsInstancing){
   var go=prop.t.gameObject;
   go.AddComponent<MeshFilter>().sharedMesh=shape;
   go.AddComponent<MeshRenderer>().sharedMaterial=Mat("FFFFFF");
  }else StorePost(id,prop,key,shape);
  if(key=="lamp"||key=="citylamp"){
   V aim=yaw*V.forward;
   var bulb=p+V.up*((key=="lamp"?8.7f:6.5f)+.78f)+aim*1.9f;
   RegisterLight(id,bulb,p+aim*3.19f,key=="citylamp");
  }
#endif
 }
 bool KnockDown(int id,V normal,V incoming,Vehicle driver){
  if(!loose.TryGetValue(id,out var prop)||broken.Contains(id))return false;
  float speed=incoming.magnitude;
  bool heavy=barriers[id].kind.EndsWith("lamp");
  if(driver==car&&speed<(heavy?3.8f:1.2f))return false;
  broken.Add(id);Record(driver==car?"topple":"racer_topple",barriers[id].kind);
  prop.time=0;prop.dir=(incoming.normalized-normal*.28f).normalized;
  prop.fall=heavy?1.06f:.65f;prop.arc=heavy?.4f:Min(2,speed*.063f);
  RegisterFallen(prop,barriers[id].kind);
  Scatter(prop.basePos+V.up*.65f,normal,incoming*.19f,Clamp01(speed/31),heavy,true);
  prop.debris.driver=driver;
  prop.debris.cool=.45f;
  falling.Add(prop);
  return true;
 }
 bool Topple(int id,V normal){
  if(online||!KnockDown(id,normal,vel,car))return false;
  bool heavy=loose[id].debris.heavy;
  float speed=vel.magnitude;
  vel*=heavy?.79f:.95f;shake=heavy?.088f:.04f;
  if(heavy)Impact(speed*.42f,normal,Q.Euler(0,angle,0)*V.forward,1.4f,"lamp");
  return true;
 }
 void Fall(float dt){
  if(online)return;
  SlideDebris(dt);
  for(int i=falling.Count-1;i>=0;i--){
   var p=falling[i];p.time+=dt;float u=Clamp01(p.time/p.fall);
   V axis=V.Cross(V.up,p.dir);
   V ground=Ground(p.basePos+p.debris.shift+p.dir*(u*(2-u)*p.arc*2.8f));
   float slope=V.SignedAngle(V.up,V.ProjectOnPlane(p.dir,Up(ground)),axis);
   float angle=Min(1,u*u*1.7f)*slope-Abs(Sin(Max(0,u-.7669f)*27))*(1-u)*42;
   p.t.SetPositionAndRotation(ground+V.up*(.11f+p.arc*4*u*(1-u)),Q.AngleAxis(angle,axis)*p.rest);
   p.debris.Project(p.t.localToWorldMatrix);
   if(u==1)falling.RemoveAt(i);
  }
 }
 void RestoreProps(){
  foreach(int i in broken){var p=loose[i];p.t.SetPositionAndRotation(p.basePos,p.rest);p.debris=null;}
  ClearFallen();
  broken.Clear();falling.Clear();
 }
}
