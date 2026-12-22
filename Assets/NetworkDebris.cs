using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Rivals {
 sealed class PartTrack {
  public RRDebris newest;
  readonly RRDebris[] samples=new RRDebris[10];
  int first,count;
  public bool active;
  public void Push(RRDebris next){
   if(newest!=null&&next.stamp-newest.stamp>.6)count=0;
   first=(first+1)%samples.Length;
   samples[first]=newest=next;count=Min(count+1,samples.Length);
  }
  public void Sample(double time,out V position,out float yaw,out float spin){
   var b=newest;
   if(time>=b.stamp){
    float dt=b.sleeping?0:Clamp((float)(time-b.stamp),0,.04f);
    position=XZ(b.x+dt*b.vx,b.z+dt*b.vz);yaw=b.yaw+dt*b.omega;spin=b.twist+dt*b.omega;
    return;
   }
   for(int j=1;j<count;j++){
    var a=samples[(first-j+samples.Length)%samples.Length];
    if(time>=a.stamp){
     float t=(float)((time-a.stamp)/System.Math.Max(.001,b.stamp-a.stamp));
     position=XZ(Lerp(a.x,b.x,t),Lerp(a.z,b.z,t));
     yaw=LerpAngle(a.yaw,b.yaw,t);spin=LerpAngle(a.twist,b.twist,t);return;
    }
    b=a;
   }
   position=XZ(b.x,b.z);yaw=b.yaw;spin=b.twist;
  }
 }
 readonly Dictionary<int,PartTrack> netProps=new Dictionary<int,PartTrack>();
 readonly List<PartTrack> activeProps=new List<PartTrack>();
 void ClearNetProps(){netProps.Clear();activeProps.Clear();}
 void ReceiveProp(RRDebris item){
  if(item==null||!loose.ContainsKey(item.id)||barriers[item.id].kind!=item.kind||item.duration<.1f||item.duration>2||
    !float.IsFinite(item.x+item.z+item.yaw+item.vx+item.vz+item.omega+item.twist+item.arc+item.duration)||
    !double.IsFinite(item.born+item.stamp)||Abs(item.x)>15000||Abs(item.z)>12000||item.stamp<item.born)return;
  if(!netProps.TryGetValue(item.id,out var track))netProps[item.id]=track=new PartTrack();
  if(track.newest!=null&&track.newest.revision>=item.revision)return;
  track.Push(item);
  if(driving&&!track.active){track.active=true;activeProps.Add(track);}
 }
 void RestoreNetProps(){
  activeProps.Clear();
  foreach(var track in netProps.Values){track.active=true;activeProps.Add(track);}
  DrawProps();
 }
 void DrawProps(){
  var cursor=playback.cursor;
  for(int i=activeProps.Count-1;i>=0;i--){
   var track=activeProps[i];var item=track.newest;
   if(cursor<item.born)continue;
   var prop=loose[item.id];
   if(broken.Add(item.id)&&cursor-item.born<.42){
    var impulse=XZ(item.vx,item.vz);
    Scatter(prop.basePos+V.up*.65f,-impulse.normalized,impulse*.22f,.69f,item.kind.EndsWith("lamp"),true);
   }
   track.Sample(cursor,out var pt,out float yaw,out float spin);
   float u=Clamp01((float)((cursor-item.born)/item.duration));
   V dir=Q.Euler(0,yaw,0)*V.forward;
   V axis=V.Cross(V.up,dir);
   float slope=V.SignedAngle(V.up,V.ProjectOnPlane(dir,Up(pt)),axis);
   float angle=Min(1,u*u*1.7f)*slope-Abs(Sin(Max(0,u-.7669f)*27))*(1-u)*42;
   prop.t.SetPositionAndRotation(Ground(pt,.11f+item.arc*4*u*(1-u)),
     Q.AngleAxis(angle,axis)*Q.Euler(0,spin,0)*prop.rest);
   if(item.sleeping&&cursor>=item.stamp){track.active=false;activeProps.RemoveAt(i);}
  }
 }
}
