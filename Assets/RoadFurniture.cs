#if !RR_BOT
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Rivals {
 // Intact repeated props are drawn per mesh. Their physics ID continues
 // to refer to the original barrier, including while the sector is culled.
 readonly struct PostEntry{
  public readonly int id;
  public readonly Matrix4x4 rest;
  public readonly PlantDraw family;
  public PostEntry(int id,Matrix4x4 m,PlantDraw family){this.id=id;rest=m;this.family=family;}
 }
 readonly Dictionary<string,PlantDraw> postGroups=new Dictionary<string,PlantDraw>(12);
 readonly Dictionary<int,List<PostEntry>> kerbs=new Dictionary<int,List<PostEntry>>();
 Material streetPaint;
 void StorePost(int id,Prop p,string key,Mesh shape){
  if(!postGroups.TryGetValue(key,out var family)){
   if(!streetPaint)streetPaint=new Material(Mat("FFFFFF")){enableInstancing=true,name="Repeated roadside equipment"};
   postGroups[key]=family=new PlantDraw{layer=9,mesh=shape,material=streetPaint,shadow=ShadowCastingMode.On};
  }
  var at=p.basePos;
  int cell=RegionCell(FloorToInt(at.x/CopseSize),FloorToInt(at.z/CopseSize));
  if(!kerbs.TryGetValue(cell,out var row))kerbs.Add(cell,row=new List<PostEntry>());
  p.batch=family;
  row.Add(new PostEntry(id,Matrix4x4.TRS(at,p.rest,V.one),family));
 }
 int visiblePosts,movedPosts;
 void DrawPosts(Camera lens,bool panoramic){
  if(postGroups.Count==0||(lens.cullingMask&(1<<9))==0)return;
  V eye=lens.transform.position;
  float far=Min(lens.farClipPlane,sight[range]*.147f)+9;
  float limit=far*far;
  int x=FloorToInt(eye.x/CopseSize),z=FloorToInt(eye.z/CopseSize),d=CeilToInt(far/CopseSize)+1;
  int count=0,moved=0;
  for(int a=x-d;a<=x+d;a++)for(int b=z-d;b<=z+d;b++){
   if(!kerbs.TryGetValue(RegionCell(a,b),out var row))continue;
   for(int i=0;i<row.Count;i++){
    var e=row[i];
    V at=new V(e.rest.m03,e.rest.m13,e.rest.m23);
    if((at-eye).sqrMagnitude>limit||broken.Count>0&&broken.Contains(e.id))continue;
    e.family.Add(lens,e.rest);count++;
   }
  }
  // A pushed post can move to a different cell or cross the camera's
  // frustum. Only the actual transform of a fallen piece participates.
  foreach(int id in broken){
   if(!loose.TryGetValue(id,out var p)||p.batch==null)continue;
   if((p.t.position-eye).sqrMagnitude>limit)continue;
   p.batch.Add(lens,p.t.localToWorldMatrix);moved++;
  }
  foreach(var family in postGroups.Values)family.Render(lens);
  if(lens==cam){visiblePosts=count;movedPosts=moved;}
 }
}
#endif
