#if RR_VERIFY
using System.Collections;
using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Rivals {
 void CheckLevels(){
  float max=0,worst=0,gap=100;int count=0;
  foreach(var r in routes){
   for(int k=1;k<r.path.Length;k++){
    V p=r.path[k];
    float run=Flat(p-r.path[k-1]).magnitude;
    if(run>.32f)max=Max(max,Abs(p.y-r.path[k-1].y)/run);
    float water=landform.Level(p.x,p.z);
    if(water> -10)gap=Min(gap,p.y-water);
    Ensure(!Submerged(p,out _),"wet route "+r.id+" "+p);
    worst=Max(worst,Abs(SurfaceHeight(p)-p.y-.015f));count++;
   }
  }
  Debug.Log($"GRADE_CHECK max={max:F4} levelError={worst:F3} clearance={gap:F2} spans={landform.spans.Length} nodes={count}");
  Ensure(max<.18f&&gap>3&&worst<.19f,"road slope, bridge headroom or tyre height");
  foreach(var a in landform.spans){
   var way=routes[a.route];
   V p=way.path[a.mid],d=way.Side(a.mid);
   for(int s=-1;s<=1;s+=2){
    V edge=p+d*s*(way.width+.13f);
    Ensure(!Submerged(edge,out _)&&SurfaceHeight(edge)>landform.Level(p.x,p.z)+3,"deck width "+a.route);
   }
  }
  foreach(V p in new[]{XZ(4520,6900),XZ(7300,7900),XZ(7660,3650),XZ(2000,-6760),XZ(4220,-5980),XZ(8990,-3410),XZ(3600,4620),XZ(7060,-8580),XZ(978,3595)}){
   Ensure(Submerged(p,out float y),"dry lake "+p);
   V saved=loc;loc=Ground(p);
   MoveVehicle(V.forward,.012f);
   Ensure(drowned&&damage>=1&&loc.y<y,"water contact "+p);
   loc=saved;Repair();
  }
  Debug.Log("RIVER_PASS lakes=9 twoSided="+landform.spans.Length);
 }
 void VerifyFlyovers(){
  int tests=0;
  foreach(var r in RRGrade.Links){
   V center=XZ(r.x,r.z);
   var upper=routes[r.major];var lower=routes[r.minor];
   Ensure(!upper.choices.Exists(t=>t.route==r.minor)&&!lower.choices.Exists(t=>t.route==r.major),"flyover shortcut");
   foreach(int sign in new[]{1,-1})foreach(bool above in new[]{false,true}){
    var axis=sign*(above?V.right:V.forward);
    V prev=DrivenPoint(center-axis*146,axis);
    for(int j=-288;j<=288;j++){
     V at=DrivenPoint(center+j*.5f*axis+V.Cross(V.up,axis)*3.38f,axis);
     if(!above&&Abs(j)>124)continue;
     if(j> -287&&Flat(at-prev).sqrMagnitude<.5f)Ensure(Abs(at.y-prev.y)<.067f,"flyover rise "+r.major+" "+j);
     Ensure(!Penetration(at,axis,out _,out _,out string hit),"flyover blocked "+r.major+" "+j+" "+hit);
     Ensure(Abs(SurfaceHeight(at)-at.y-.015f)<.037f,"flyover tyre contact "+r.major);
     if(Abs(j)<25)Ensure(PlaneId(at,axis)==(above?1:-1),"flyover route");
     prev=at;tests++;
    }
   }
   Ensure(Penetration(DrivenPoint(center+V.forward*(r.width+.56f),V.right),V.right,out _,out _,out _),"flyover railing "+r.major);
   Ensure(Penetration(DrivenPoint(center+V.right*14.02f,V.forward),V.forward,out _,out _,out _),"abutment "+r.major);
  }
  Debug.Log("FLYOVER_PASS samples="+tests);
 }
 IEnumerator ReviewForest(){
  BeginFrameSet("Forests",1600,900,2);
  SelectCar(1);Drive();EmptyStreet();
  int [] count=new int[17];
  int solid=0;
  foreach(var g in groves.Values)foreach(var tree in g.trees){
   count[tree.species]++;
   if(tree.trunk<=0)continue;
   solid++;
   Ensure(Clearance(tree.p)>=7.96f,"remote tree on road");
  }
  Debug.Log("BIOMES "+string.Join(" ",count)+" remote="+solid);
  Ensure(solid>110000,"too few trunks");
  for(int k=0;k<12;k++){
   Ensure(count[k]>20,"absent cultivar "+k);
   Plant chosen=default;float best=9999999;
   foreach(var g in groves.Values)foreach(var plant in g.trees){
    if(plant.species!=k||plant.height<6)continue;
    float cost=Abs(plant.height-11)+Abs(k==3?plant.p.x+912:plant.p.x-1520)*.006f+Abs(plant.p.z-301)*.004f;
    if(cost>=best||Clearance(plant.p)<8||plant.trunk==0)continue;
    best=cost;chosen=plant;
   }
   Ensure(best<999999,"specimen");
   V p=chosen.p;
   V axis=V.forward;
   yield return SetScene(p-axis*19,axis,0,12);
   Ensure(Penetration(p,axis,out _,out _,out _),"forest collision "+k);
   FrameAt(Ground(p-axis*16,2.43f),p+V.up*chosen.height*.45f,49);
   if(k==6||k==0||k==4){
    sampleBare=true;
    ReviewCapture("bare"+k);
    sampleBare=false;
    var a=reviewImage.GetPixels32();
    yield return null;
    FrameAt(Ground(p-axis*16,2.43f),p+V.up*chosen.height*.45f,49);
    ReviewCapture("proof"+k);
    var b=reviewImage.GetPixels32();
    int pixels=0;
    for(int j=0;j<a.Length;j++)
     if(Abs(a[j].r-b[j].r)+Abs(a[j].g-b[j].g)+Abs(a[j].b-b[j].b)>43)pixels++;
    Debug.Log($"WOOD_PIXELS species={k} pixels={pixels}");
    Ensure(pixels>a.Length*.029f,"missing forest in frame");
    yield return null;
    FrameAt(Ground(p-axis*16,2.43f),p+V.up*chosen.height*.45f,49);
   }
   ReviewCapture("cultivar"+k);
   Ensure(treesInView>100,"vegetation submission");
   FrameAt(Ground(p-axis*5.9f,2.41f),p+V.up*chosen.height*.43f,60);
   ReviewCapture("bark"+k);
  }
  foreach(int q in new[]{0,1,2}){
   quality=range=q;ApplyGraphics();
   foreach(int i in new[]{0,258,771,1103}){
    yield return SetScene(road[i],Forward(i),0,15);
    ReviewCapture("road"+i+"-"+q);
   }
  }
  foreach(int k in new[]{40,141,183}){
   var r=routes[k];var b=bores.Find(t=>t.route==r);
   V f=V.Cross(r.Side(b.from),V.up);
   yield return SetScene(r.path[b.from-8],f,0);
   ReviewCapture("rock"+k);
  }
  foreach(int w in new[]{0,1,3,4}){
   yield return SetScene(road[1098],Forward(1098),w,8);
   FrameAt(loc+V.up*11-Forward(1098)*12,loc+Forward(1098)*26,64);
   ReviewCapture("woodland"+w);
  }
  Debug.Log("VEGETATION_PASS");
 }
 IEnumerator ReviewGalleries(){
  BeginFrameSet("Tunnels",1600,900,2);
  SelectCar(1);Drive();Ensure(driving,"tunnel drive");EmptyStreet();int tested=0;
  foreach(var g in bores){
   var road=g.route;
   for(int i=g.from;i<=g.to;i++){
    V f=V.Cross(road.Side(i),V.up);
    for(int side=-1;side<=1;side+=2){
     V pt=g.Point(i,side*(road.width-1.2f),0);
     if(Penetration(pt,f,out _,out _,out string kind))Ensure(false,g.label+" blocked at "+i+" by "+kind);
     Ensure(Penetration(g.Point(i,side*(g.width-.25f),0),f,out _,out _,out _),g.label+" rail miss");
     tested++;
    }
   }
   int n=road.id;
   foreach(int s in new[]{1,-1}){
    int j=s>0?g.from:g.to;
    V p=road.path[j],forward=V.Cross(road.Side(j),V.up)*s;
    yield return SetScene(road.path[j-s*6],forward,s==1?0:1);
    ReviewCapture("entry"+n+"-"+s);
    FrameAt(p-forward*73+road.Side(j)*23+V.up*30,g.Middle+V.up*4,47);
    ReviewCapture("cover"+n+"-"+s);
   }
   V middle=V.Cross(road.Side((g.from+g.to)/2),V.up);
   yield return SetScene(g.Middle,middle,n%2==1?3:0);
   Ensure(insidePass>.99f&&InShelter(loc)&&rain.particleCount==0,"dry interior "+n);
   ReviewCapture("mid"+n);
   cameraMode=2;lookPitch=62;lookYaw=angle+106;zoom=10;
   yield return null;yield return null;
   ReviewCapture("orbit"+n);cameraMode=0;
  }
  Debug.Log("TUNNEL_PASS bores="+bores.Count+" samples="+tested);
 }
 IEnumerator ReviewFlyovers(){
  BeginFrameSet("Ramps",1600,900,2);
  SelectCar(0);Drive();EmptyStreet();CheckLevels();VerifyFlyovers();
  foreach(var r in RRGrade.Links){
   V center=XZ(r.x,r.z);
   foreach(bool high in new[]{false,true}){
    V f=high?V.right:V.forward;
    V start=DrivenPoint(center-f*(high?44:33)+V.Cross(V.up,f)*3,f,.04f);
    yield return SetScene(start,f,0);
    ReviewCapture("road"+(high?r.major:r.minor));
    FrameAt(Ground(center)+new V(36,27,56),Ground(center)+V.up*2,54);
    ReviewCapture("bridge"+(high?r.major:r.minor));
    if(high){
     FrameAt(Ground(center)+new V(212,392,255),Ground(center),59);
     ReviewCapture("aerial"+r.major);
    }else{
     FrameAt(Ground(center)+new V(0,2,-4),Ground(center)+new V(3,2,50),66);
     ReviewCapture("tunnel"+r.minor);
    }
   }
  }
 }
 IEnumerator ReviewValleys(){
  BeginFrameSet("Valleys",1600,900,2);
  SelectCar(0);Drive();EmptyStreet();CheckLevels();
  foreach(var a in landform.spans){
   var way=routes[a.route];
   V pt=way.path[a.mid],f=Flat(way.path[a.mid+1]-pt).normalized,d=way.Side(a.mid);
   yield return SetScene(pt,f,0);
   var at=pt-52*d-24*f;
   FrameAt(new V(at.x,Max(pt.y+15,Height(at.x,at.z)+8),at.z),pt-V.up*5,54);
   ReviewCapture("span"+a.route+"-"+a.mid);
   if(a.route==40||a.route==127||a.route==184){
    FrameAt(pt-f*7.1f+V.up*2.16f,pt+f*7+V.up*.31f,56);
    ReviewCapture("deck"+a.route+"-"+a.mid);
   }
  }
  foreach(var p in new[]{XZ(4520,6900),XZ(7300,7900),XZ(7660,3650),XZ(2000,-6760),XZ(4220,-5980),XZ(8990,-3410),XZ(3600,4620),XZ(7060,-8580),XZ(978,3595),
    XZ(4132,6950),XZ(3486,4327),XZ(7060,5330),XZ(8750,-3080),XZ(1105,3392),XZ(-1165,4490),XZ(2626,-6618)}){
   float level=landform.Level(p.x,p.z);V center=new V(p.x,level,p.z);
   bool lake=level-Height(p.x,p.z)>4.3f&&!(p.z>6800&&p.x<4210);
   var river=landform.Lookup(p.x,p.z,out int k,out _,out _);
   float angle=(river.flow[k]-1)*(PI/127)-PI;
   var downstream=new V(Cos(angle),0,Sin(angle));
   V at=center+(lake?new V(330,198,-212):downstream*39+V.up*5f);
   at.y=Max(at.y,Height(at.x,at.z)+3.05f);
   weather=0;LightSetup();loc=at;
   for(int j=0;j<5;j++)yield return null;
   FrameAt(at,center,58);ReviewCapture("basin"+(int)p.x+"-"+(int)p.z);
  }
 }
}
#endif
