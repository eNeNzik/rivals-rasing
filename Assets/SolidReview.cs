#if RR_VERIFY
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Rivals {
 // Test the real client broadphase. Use the actual player separation
 // and AI collision queries rather than testing only exported bounds.
 IEnumerator ReviewContacts(){
  BeginFrameSet("Clearance",1280,720,2);
  owned=(1<<Fleet.Length)-1;SelectCar(11);Drive();EmptyStreet();
  yield return SetScene(road[1],Forward(1),0);
  V saved=loc;
  int objectCount=barriers.Count,expectedTrees=0,seen=0;
  foreach(var g in groves.Values){
   foreach(var plant in g.trees)if(plant.trunk>0){expectedTrees++;if(!g.active)seen++;}
  }
  foreach(var g in groves.Values){
   if(g.trees.Count==0||g.active)continue;
   loc=g.trees[0].p;NearTrunks();
  }
  loc=saved;
  Ensure(barriers.Count-objectCount==seen,"activated tree collision count");
  var groups=new SortedDictionary<string,int>();
  var faults=new List<string>();
  int shapes=0,failed=0,trafficWalls=0;
  void Fault(string message){failed++;if(faults.Count<30)faults.Add(message);}
  for(int id=0;id<barriers.Count;id++){
   var b=barriers[id];V f=b.forward,r=b.right;
   if(b.w<=0||b.h<0||!float.IsFinite(b.p.x+b.p.z+b.w+b.h)){Fault("shape "+id);continue;}
   groups.TryGetValue(b.kind,out int n);groups[b.kind]=n+1;
   for(int i=0;i<4;i++){
    V axis=i<2?r:f;
    float reach=i<2||b.h==0?b.w:b.h;
    V normal=i%2==0?axis:-axis;
    var at=b.p+normal*(reach+.814f);
    var push=b.Separation(at,1.08f);
    if(V.Dot(normal,push)<.251f||V.Dot(normal,push)>.28f||b.Separation(at+normal*.36f,1.08f).sqrMagnitude>.000001f)
     Fault($"player {id} {b.kind} at={at} push={push}");
    if(!blocks.TryGetValue(Cell(Tile(at.x),Tile(at.z)),out var ids)||!ids.Contains(id))
     Fault($"unindexed {id} {b.kind} at={at}");
    shapes++;
   }
   // A separate cross-floor check is needed for viaducts, where the
   // 2-D centre of an elevated rail can legally fall over another lane.
   if(b.level==0){
    var box=new TrafficBox{at=b.p,front=f,side=r,half=2.17f,width=.981f};
    if(!WorldContact(box,false,out _)||!WorldContact(box,true,out _))
     Fault($"ai {id} {b.kind} at={b.p}");
    trafficWalls++;
   }
  }
  Debug.Log($"RR_SOLID_SHAPES obstacles={barriers.Count} checks={shapes} remoteTrees={expectedTrees} traffic={trafficWalls} loose={loose.Count} shapesFailed={failed}");
  foreach(var pair in groups)Debug.Log("RR_COLLISION_GROUP "+pair.Key+" "+pair.Value);
  var obstructions=new HashSet<int>();
  int lanes=0,centre=0,count=0,obstructed=0,outside=0;
  foreach(var e in edges){
   V side=V.Cross(V.up,e.dir);
   int samples=Max(1,CeilToInt(e.len/.93f));
   for(int step=0;step<samples;step++){
    V p=V.Lerp(e.a,e.b,(step+.5f)/samples);
    int layer=RRGrade.Floor(p.x,p.z,e.dir.x,e.dir.z);
    for(int row=-1;row<=1;row++){
     var at=p+side*(row*e.width*.474f);
     count++;
     if(!blocks.TryGetValue(Cell(Tile(at.x),Tile(at.z)),out var ids))continue;
     foreach(int id in ids){
      var b=barriers[id];
      if(RRGrade.Different(layer,b.level))continue;
      var push=b.Separation(at,1.08f);
      if(push.sqrMagnitude<.000001f)continue;
      if(row==0)centre++;else lanes++;
      if(!obstructions.Add(id))continue;
      obstructed++;
      if(routes[e.id].sharedApproach)outside++;
      if(obstructed<=42)Debug.Log($"RR_ENCROACHMENT road={e.id} span={e.width} lane={row} at={at} id={id} kind={b.kind} pos={b.p} depth={push.magnitude:F3} level={b.level}");
     }
    }
   }
  }
  Debug.Log($"RR_ROAD_SWEEP samples={count} centre={centre} lanes={lanes} obstructions={obstructed} shared={outside} roads={routes.Count}");
  foreach(var f in faults)Debug.Log("RR_SOLID_FAULT "+f);
  FrameAt(saved+V.up*8-V.forward*6,saved);
  ReviewCapture("Span");
  Ensure(failed==0&&obstructed==0&&expectedTrees>300000&&groups.Count>20&&shapes>1200000,"physical survey "+failed+" invalid, "+obstructed+" lane overlaps");
  if(SystemInfo.supportsInstancing){
   int id=-1;
   foreach(var entry in loose){
    if(entry.Value.batch!=null&&barriers[entry.Key].kind=="lamp"){id=entry.Key;break;}
   }
   Ensure(id>=0&&postGroups.Count>=4,"missing roadside equipment");
   var post=loose[id];
   V p=post.basePos;
   PutCar(Ground(p-V.forward*14,.05f),V.forward);
   FrameAt(p+V.up*3.1f-V.forward*14,p+V.up*3);
   ReviewCapture("Standing");int before=visiblePosts;
   Ensure(before>0&&movedPosts==0,"intact equipment");
   Ensure(KnockDown(id,-V.right,V.right*32,car),"post impulse");
   for(int i=0;i<96;i++)Fall(1/60f);
   ReviewCapture("Fallen");
   Ensure(movedPosts==1&&visiblePosts==before-1&&post.debris!=null,"moving mesh count");
   RestoreProps();ReviewCapture("Restored");
   Ensure(visiblePosts==before&&movedPosts==0,"restored mesh count");
   Debug.Log("RR_BATCH_PASS starts="+before+" families="+postGroups.Count);
  }
  Debug.Log("RR_SOLIDS_PASS");
 }
}
#endif
