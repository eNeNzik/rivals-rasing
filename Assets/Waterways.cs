using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using UV=UnityEngine.Vector4;
using static UnityEngine.Mathf;
public partial class Rivals {
 // Clip a second carriageway along the exact edge distance of the original
 // triangles. The continuously stitched skin below can then drop to the bed.
 void SplitAbutments(int tx,int tz,List<V> pos,List<int> tris,List<UV> roadUV,List<UV> laneUV){
  bool wet=false;
  for(int j=0;j<4;j++)for(int i=0;i<4;i++)if(landform.beds[(tz*4+j)*Highlands.U+tx*4+i]!=null)wet=true;
  if(!wet)return;
  var drop=new float[pos.Count];bool covered=false;
  for(int i=0;i<pos.Count;i++){
   drop[i]=landform.Cut(pos[i].x,pos[i].z,out _);
   covered|=drop[i]>0;
  }
  if(!covered)return;
  var top=new List<V>();
  var index=new List<int>();
  var ru=new List<UV>();
  var lu=new List<UV>();
  void Emit(int i,int j,float s){
   top.Add(V.LerpUnclamped(pos[i],pos[j],s));
   ru.Add(UV.LerpUnclamped(roadUV[i],roadUV[j],s));lu.Add(UV.LerpUnclamped(laneUV[i],laneUV[j],s));
  }
  for(int t=0;t<tris.Count;t+=3){
   int a=tris[t],b=tris[t+1],c=tris[t+2];
   if(drop[a]==0&&drop[b]==0&&drop[c]==0)continue;
   int start=top.Count;
   for(int k=0;k<3;k++){
    int i=tris[t+k],j=tris[t+(k+1)%3];
    float first=roadUV[i].x-BridgeEdge,next=roadUV[j].x-BridgeEdge;
    if(first<=0)Emit(i,i,0);
    if(first*next<0)Emit(i,j,first/(first-next));
   }
   for(int i=start+2;i<top.Count;i++){index.Add(start);index.Add(i-1);index.Add(i);}
  }
  if(index.Count>0){
   var mesh=new Mesh{name="Estuary deck",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
   mesh.SetVertices(top);mesh.SetUVs(0,ru);mesh.SetUVs(1,lu);mesh.SetTriangles(index,0);
   mesh.RecalculateNormals();mesh.UploadMeshData(true);
   Surface("PavedGround",mesh);
  }
  for(int i=0;i<drop.Length;i++)if(drop[i]>0){
   pos[i]-=V.up*drop[i];
   if(drop[i]>.21f)roadUV[i]=new UV(9,0,8,9);
  }
 }
 void Girder(string mat,V a,V b,float w,float h,float stretch=.028f){
  var key=(mat,FloorToInt(a.x/360),FloorToInt(a.z/360));
  if(!batches.TryGetValue(key,out var group))batches[key]=group=new List<CombineInstance>();
  V axis=b-a;
  if(axis.sqrMagnitude<.00001f)return;
  var dir=Q.LookRotation(axis,Abs(axis.normalized.y)>.99f?V.right:V.up);
  group.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS((a+b)*.5f,dir,new V(w,h,axis.magnitude+stretch))});
 }
 void Viaduct(Route r,int start,int end,int mid){
  bool steel=(r.id%3)==1;
  string beam=steel?"536366":r.id%3==2?"78665A":"77817F";
  string skirt=steel?"763C32":"ABABA4/Concrete";
  float wide=r.width+1.26f;
  for(int i=start;i<end;i++){
   V a=r.path[i],b=r.path[i+1],l=r.Side(i),m=r.Side(i+1);
   V f=Flat(b-a).normalized;float yaw=Q.LookRotation(f).eulerAngles.y;
   V h=V.up;
   Girder("646866/Concrete",a-h*.44f,b-h*.44f,wide*2-1.36f,.57f,.51f);
   for(int sign=-1;sign<=1;sign+=2){
    V u=a+sign*wide*l,v=b+sign*wide*m;
    u.y=RoadLevel(u.x,u.z);v.y=RoadLevel(v.x,v.z);
    Girder(skirt,u-h*.46f,v-h*.46f,.48f,1.13f,.051f);
    Girder("999F99/Concrete",u-sign*.45f*l+h*.125f,v-sign*.45f*m+h*.125f,.67f,.26f);
    Girder(beam,u-sign*2*l-h*1.05f,v-sign*2*m-h*1.05f,.76f,1.47f,.095f);
    V x=u-sign*.43f*l,z=v-sign*.43f*m;
    Block((x+z)*.5f,"rail",.217f,Flat(z-x).magnitude*.5f+.036f,yaw);
    for(int k=0;k<=1;k++){
     V q=(k==0?x:(x+z)*.5f);
     Part("555F5F",q+h*.659f,new V(.133f,.92f,.131f),yaw);
     Part("ADB4B6",q+h*.283f,new V(.235f,.054f,.201f),yaw);
    }
    if(i%3==1)Part("EAC080/light",x+.91f*h-sign*l*.107f,new V(.07f,.12f,.095f),yaw);
    for(int k=0;k<3;k++){
     float y=.491f+k*.323f;
     Girder(k==2?"B8BFBD":"707978",x+h*y,z+h*y,.157f,k==2?.107f:.13f);
    }
    if(i==start||i==end-1){
     V cap=i==start?x:z;
     Part("838981/Concrete",cap+.49f*h,new V(.66f,1.4f,.83f),yaw);
     for(int j=0;j<3;j++)Part(j%2==0?"F5BF53":"363836",cap+h*(.38f+.22f*j),new V(.69f,.21f,.86f),yaw);
    }
    if(steel){
     float t=(float)(i-start)/(end-start),e=(float)(i+1-start)/(end-start);
     float k=1.41f+6.85f*Sin(t*PI),o=1.41f+6.85f*Sin(e*PI);
     Girder(skirt,u+h*k,v+h*o,.39f,.49f,.066f);
     Girder(beam,u,u+h*k,.23f,.23f);Girder(beam,u+h*(i%2==0?k:0),v+h*(i%2==0?0:o),.19f,.205f);
    }
   }
   if(steel&&i%2==0&&i>start&&i<end){
    float y=1.41f+6.85f*Sin((float)(i-start)/(end-start)*PI);
    if(y>5.7f)Girder(skirt,a-wide*l+h*y,a+wide*l+h*y,.33f,.28f);
   }
   if(Abs(i-mid)%7==3){
    float depth=landform.Cut(a.x,a.z,out _);
    if(depth<1.44f)continue;
    Girder("979389/Concrete",a-l*(wide-1)-h*1.62f,a+l*(wide-1)-h*1.62f,1.6f,1.14f);
    for(int sign=-1;sign<=1;sign+=2){
     V basePos=a+l*(sign*wide*.54f);
     Part("717872/Concrete",basePos-h*((depth+6)*.5f),new V(2.12f,depth+3,2.67f),yaw);
     Part("86857B/Concrete",basePos-h*2.49f,new V(2.59f,1.31f,3.12f),yaw);
    }
   }
  }
 }
 void MarkRiverbank(Mesh mesh,List<V> xyz,int tx,int tz){
  bool wet=false;
  for(int j=0;j<4;j++)for(int i=0;i<4;i++)if(landform.beds[(tz*4+j)*Highlands.U+tx*4+i]!=null)wet=true;
  bool mine=Abs(OriginX+tx*400+200-7550)<615&&Abs(OriginZ+tz*400+200+3060)<555;
  if(!wet&&!mine)return;
  var depths=new Color32[xyz.Count];
  for(int i=0;i<xyz.Count;i++){
   V pt=xyz[i];
   float y=landform.Level(pt.x,pt.z);
   // White is the default vertex colour of an entirely dry tile.
   byte pit=mine?(byte)Min(255,RoundToInt(HaulGap(pt)*8)):(byte)255;
   byte quarry=mine?(byte)RoundToInt(255*SmoothStep(0,1,(MineRadius(pt)-227)*.015f)):(byte)255;
   depths[i]=new Color32((byte)Clamp(RoundToInt(88+(pt.y-y)*18),0,255),pit,quarry,255);
  }
  mesh.SetColors(depths);
 }
 void Watercourses(){
  RiverBluffs();
  foreach(var s in landform.spans)Viaduct(routes[s.route],s.start,s.end,s.mid);
#if !RR_BOT
  var surf=new Material(Resources.Load<Shader>("FreshWater"));
  var positions=new List<V>();
  var flows=new List<UV>();
  var index=new List<int>();
  for(int tz=0;tz<DownTiles;tz++)for(int tx=0;tx<AcrossTiles;tx++){
   positions.Clear();flows.Clear();index.Clear();
   for(int j=0;j<4;j++)for(int i=0;i<4;i++){
    int a=tx*4+i,b=tz*4+j;
    var basin=landform.beds[b*Highlands.U+a];
    if(basin==null)continue;
    int first=positions.Count;
    var y=basin.surface;
    for(int v=0;v<=20;v++)for(int u=0;u<=20;u++){
     float x=OriginX+a*100+u*5,z=OriginZ+b*100+v*5;
     int k=u+v*21;
     float level=y[k]*.01f-32;
     positions.Add(new V(x,level,z));
     float rapid=basin.rapid[k]*(1f/255),heading=(basin.flow[k]-1)*(PI/127)-PI;
     float current=basin.flow[k]==0?0:.58f+rapid*2.86f;
     float floor=RoadLevel(x,z)-basin.cut[k]*.01f;
     flows.Add(new UV(current*Cos(heading),current*Sin(heading),level-floor,rapid));
     if(u==20||v==20||y[k]==0||y[k+1]==0||y[k+21]==0||y[k+22]==0)continue;
     int n=first+k;
     index.Add(n);index.Add(n+21);index.Add(n+1);
     index.Add(n+1);index.Add(n+21);index.Add(n+22);
    }
   }
   if(index.Count==0)continue;
   var water=new Mesh{name="Tributary "+tx+" "+tz};
   water.SetVertices(positions);water.SetUVs(0,flows);water.SetTriangles(index,0);
   water.RecalculateNormals();water.UploadMeshData(true);
   var o=new GameObject("Fresh water",typeof(MeshFilter),typeof(MeshRenderer));
   o.transform.SetParent(root,false);o.GetComponent<MeshFilter>().sharedMesh=water;
   var mr=o.GetComponent<MeshRenderer>();mr.sharedMaterial=surf;
   mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  }
#endif
 }
}
