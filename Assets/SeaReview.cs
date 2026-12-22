#if RR_VERIFY
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using System.Collections;
public partial class Rivals{
 IEnumerator ReviewShore(){
  BeginFrameSet("Maritime",1600,900,2);
  SelectCar(1);Drive();EmptyStreet();
  CheckLevels();
  int count=0,approaches=0;
  var track=new Keel[48];
  for(int m=0;m<180;m++){
   for(int i=0;i<track.Length;i++){
    double time=m*31.073f;
    var ship=track[i]=Shipping(i,time);
    V p=ship.point;
    if(Abs(p.z)>10300)continue;
    var after=Shipping(i,time+.04);
    Ensure((after.point-p).magnitude<.73f,"boat position jump");
    Ensure(Shore(p.z)-p.x>40,"ship on coast");
    for(int j=0;j<i;j++){
     V delta=Flat(track[j].point-p);
     if(Abs(delta.x)<(track[j].beam+ship.beam)*.54f&&Abs(delta.z)<(track[j].length+ship.length)*.56f)
      Ensure(false,"ship lane intrusion "+i+" and "+j);
    }
    count++;
   }
  }
  Debug.Log($"SAILING tracks={count}");
  foreach(var dock in wharves){
   int id=System.Array.IndexOf(wharves,dock);
   float last=0;
   for(int j=0;j<87;j++){
    V p=XZ(Lerp(dock.entry,dock.end+4,j/86f),dock.z);
    Ensure(!OccupiedPlot(p,1.159f)&&!LooseRoad(p),"deck intrusion "+id+" at "+p);
    if(j>0)Ensure(Abs(last-SurfaceHeight(p))<.181f,"deck slope "+id);
    last=SurfaceHeight(p);
   }
   for(int lane=-1;lane<=1;lane++){
    for(int k=0;k<=54;k++){
     V p=XZ(Lerp(dock.street,dock.entry-1,k/54f),dock.z+lane*2.74f);
     Ensure(!OccupiedPlot(p,1.238f)&&!LooseRoad(p),"driveway "+id+" "+p);
     if(k==0)Ensure(Clearance(p)<0,"driveway misses road "+id);
     if(k>0)Ensure(Abs(last-SurfaceHeight(p))<.219f,"abrupt jetty approach "+id+" "+p);
     last=SurfaceHeight(p);approaches++;
    }
   }
   var spot=XZ(dock.end+9,dock.z);
   yield return SetScene(spot,V.left,id%2,13);
   vel=V.left*4;Sim(.02f,0,0,false,false);
   Ensure(!drowned&&damage==0,"pier above water "+id);
   FrameAt(new V(dock.entry+18.4f,11,dock.z+9.3f),AtPaving(spot,2.12f),60);
   ReviewCapture("jetty"+id);
   FrameAt(new V(dock.end-27,43,dock.z+91),AtPaving(XZ(dock.street-6,dock.z),5.417f),51);
   ReviewCapture("inlet"+id);
   FrameAt(AtPaving(XZ(dock.street,dock.z-49),2.537f),AtPaving(XZ(dock.street-5,dock.z),4.28f),63);
   ReviewCapture("street"+id);
   FrameAt(new V(dock.end-22,5.8f,dock.z-14),AtPaving(spot,1.22f),55);
   ReviewCapture("port"+id);
   float testZ=dock.z+dock.half+4.871f;
   PutCar(Ground(XZ(Shore(testZ)-9.451f,testZ)),V.left);
   vel=V.left*12;Sim(.02f,0,0,false,false);
   Ensure(drowned,"water beyond rail "+id);
   Repair();wrecked=false;
  }
  for(int qualityLevel=0;qualityLevel<3;qualityLevel++){
   quality=range=qualityLevel;ApplyGraphics();
   int start=coastRenders;
   for(int k=0;k<4;k++){
    int mode=k==0?0:k==1?1:k==2?3:4;
    yield return SetScene(XZ(Shore(52)+10,52),new V(-1,0,.1f),mode,22);
    scenicClock=10;
    var eye=AtPaving(XZ(Shore(51)+15,51),2.67f);
    FrameAt(eye,new V(Shore(51)-13,1.373f,53),59);
    ReviewCapture("sea"+qualityLevel+"-"+k);
    FrameAt(new V(Shore(22)-8,2.35f,24),new V(Shore(18)+9,1.35f,11),58);
    ReviewCapture("shore"+qualityLevel+"-"+k);
   }
   Ensure(quality==2?coastRenders>=start+7:coastRenders==start,"reflection preset "+quality);
  }
  for(int index=0;index<5;index++){
   int patrol=0;
   for(int j=16;j<29;j++)if(Shipping(j,0).model==index){patrol=j;break;}
   V q=Shipping(patrol,0).point;
   yield return SetScene(XZ(Shore(q.z)+7,q.z),V.left,0,11);
   scenicClock=0;
   var boat=Shipping(patrol,0);
   V cross=V.Cross(V.up,boat.forward);
   FrameAt(q+(cross*.92f+boat.forward*1.18f+V.up*.397f)*boat.length,q+V.up*(boat.length*(index==1?.572f:.177f)),index==1?55:39);
   ReviewCapture("craft"+index);
   FrameAt(q+(-cross*.92f-boat.forward*1.56f+V.up*.337f)*boat.length,q+V.up*(boat.length*(index==1?.432f:.124f)),46);
   ReviewCapture("astern"+index);
  }
  Ensure(palms>145&&pennants>=16&&guards>=8&&shadesAtSea>141&&rockPools>160,"shoreline variety");
  foreach(var bar in barriers)if(bar.kind=="loungers"||bar.kind=="palm"||bar.kind=="guard"){
   Ensure(!Jetty(bar.p,out _)&&Clearance(bar.p)>1.6f,"resort obstructs road or wharf "+bar.p);
  }
  for(int time=0;time<3;time++){
   int mode=time==0?0:time==1?3:4;
   yield return SetScene(XZ(Shore(22)+21,22),V.left,mode,21);
   FrameAt(AtPaving(XZ(Shore(19)+6.5f,19),1.59f),AtPaving(XZ(Shore(12)+27,12),2.715f),62);
   ReviewCapture("beach"+time);
   FrameAt(AtPaving(XZ(Shore(5)+34,5),3.18f),AtPaving(XZ(Shore(4)+14,4),1.436f),59);
   ReviewCapture("shade"+time);
   FrameAt(new V(Shore(16)-14,18.73f,71),AtPaving(XZ(Shore(13)+18,13),1.93f),53);
   ReviewCapture("club"+time);
  }
  yield return SetScene(XZ(Shore(1864)+3,1864),V.left,0,15);
  FrameAt(new V(Shore(1868)-7.79f,2.77f,1897),AtPaving(XZ(Shore(1868)+5,1868),.71f),48);
  ReviewCapture("tidepools");
  for(int k=0;k<quayside.Count;k++){
   var p=quayside[k];
   yield return SetScene(p+V.right*12,V.left,k%2==0?3:0,24);
   FrameAt(p+new V(27.4f,10.54f,-26.538f),p+V.up*13.761f,54);
   ReviewCapture("beacon"+k);
  }
  Ensure(quayside.Count>=3&&slewingCranes>=4&&containers>=58&&hotels>=14,"seaport detail");
  Debug.Log($"PORT_PASS entries={approaches} beacons={beacons} cranes={slewingCranes} warehouses={containers} hotels={hotels}");
  int poses=0;
  float clearance=999,peak=0;
  for(int i=0;i<rookeries.Count;i++){
   var flock=rookeries[i];
   for(int k=0;k<213;k++){
    double t=65536+k*.532884;
    int id=k%flock.count;
    flock.Pose(id,t,out V p,out Q q,out float u,out float bend);
    clearance=Min(clearance,p.y-Max(-.51f,Height(p.x,p.z)));
    var next=flock.Trace(id,t+.025);
    peak=Max(peak,(p-next).magnitude*40);
    Ensure(float.IsFinite(p.y+q.y+u+bend)&&Abs(bend)<58&&Abs(u)<56,"flight state");
    poses++;
   }
  }
  Debug.Log($"FLYWAYS groups={rookeries.Count} poses={poses} minAltitude={clearance:F2} peak={peak:F1}");
  Ensure(clearance>3&&peak<32,"avian terrain and trajectory");
  for(int kind=0;kind<3;kind++){
   var patch=rookeries.Find(v=>v.species==kind);
   V spot=patch.center;
   yield return SetScene(spot+V.right*(kind==0?179:0),V.forward,0,31);
   for(int k=0;k<4;k++){
    scenicClock=47.03+k*.112;
    patch.Pose(2,scenicClock,out V bird,out Q rot,out _,out _);
    V ahead=rot*V.forward;
    FrameAt(bird+(ahead*1.27f+rot*V.right*1.63f+V.up*.48f)*(kind==2?1.54f:1),bird,38);
    ReviewCapture("wing"+kind+"-"+k);
    FrameAt(bird+(ahead*1.13f-rot*V.right*1.566f-V.up*1.041f)*(kind==2?1.54f:1),bird,37);
    ReviewCapture("below"+kind+"-"+k);
   }
   FrameAt(spot+XZ(3,-1),patch.Trace(3,scenicClock),36);
   ReviewCapture("flock"+kind);
  }
  Debug.Log($"SEA_PASS fleet={floating} reflected={coastRenders}");
 }
}
#endif
