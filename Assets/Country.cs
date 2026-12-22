using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using R=UnityEngine.Random;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public partial class Rivals{
 Transform[] boats=new Transform[3];
 readonly Dictionary<Vector2Int,GameObject> patches=new Dictionary<Vector2Int,GameObject>();
 readonly List<Vector2Int> retire=new List<Vector2Int>();
 readonly HashSet<Vector2Int> planted=new HashSet<Vector2Int>();
 bool reuse;
 void Coast(){
  for(int i=0;i<boats.Length;i++){
   var t=new GameObject("Sail").transform;t.SetParent(world,false);boats[i]=t;
   Piece(t,"ECE7D6",V.zero,new V(2.65f,2.3f,6.8f),broad);
   Piece(t,"153C59",V.up*.32f,new V(2.75f,1.82f,6.9f),broad);
   Piece(t,"EDE6D5",V.up*1.33f,new V(3,1,5));
   Piece(t,"194969/glass",V.up*1.8f,new V(2.85f,.6f,4.71f));
   Piece(t,"F7F8EE",V.up*2.18f,new V(3,.19f,5));
   Piece(t,"EDE6D5",V.up*6,new V(.09f,13,.09f));
   var sail=new Mesh{vertices=new[]{new V(0,3,.1f),new V(0,12,.1f),new V(0,3,4.45f)},triangles=new[]{0,1,2,2,1,0}};sail.RecalculateNormals();
   Piece(t,i%2==0?"F8EDD4":"E95331",V.zero,V.one,sail);
   Piece(t,"FFFCF1",new V(0,-.32f,0),new V(1,.9f,-1),sail);
  }
  Resort();
  Flush();
 }
 void Countryside(){
  Fish();
  for(int i=0;i<boats.Length;i++){
   float t=Time.time;
   float z=Round((loc.z-i*534)/1602)*1602+i*534+Sin(t*.015f)*161;
   boats[i].SetPositionAndRotation(new V(-1357-i*66,-.68f+.17f*Sin(t*1.6f+i),z),Q.Euler(2*Sin(t+i),(Cos(t*.015f)>0?0:180)+8,3*Cos(t*.88f+i)));
  }
  int x=FloorToInt(loc.x/144),z0=FloorToInt(loc.z/144),radius=quality+2;
  retire.Clear();
  foreach(var kv in patches)if(Abs(kv.Key.x-x)>radius||Abs(kv.Key.y-z0)>radius)retire.Add(kv.Key);
  foreach(var id in retire){
   var g=patches[id];foreach(var mf in g.GetComponentsInChildren<MeshFilter>())Destroy(mf.sharedMesh);
   Destroy(g);patches.Remove(id);
  }
  int remaining=3;
  for(int ring=0;ring<=radius;ring++)for(int a=-ring;a<=ring;a++)for(int b=-ring;b<=ring;b++){
   if(Max(Abs(a),Abs(b))!=ring)continue;
   var id=new Vector2Int(x+a,z0+b);
   if(patches.ContainsKey(id))continue;
   Patch(id);if(--remaining<=0)return;
  }
 }
 void Patch(Vector2Int id,List<float> indexForest=null){
  var state=R.state;R.InitState(unchecked(id.x*734371+id.y*121063));
  bool export=indexForest!=null;
  if(!export){
   var g=new GameObject("Wildland");patches.Add(id,g);root=g.transform;root.SetParent(world,false);
   reuse=!planted.Add(id);
  }
  // Replay exactly the same random stream for the first 31 candidates,
  // where every solid tree in a streamed patch is decided.
  for(int i=0;i<(export?31:270);i++){
   V p=XZ((id.x+R.value)*144,(id.y+R.value)*144);
   if(p.x< -1135||WaterMargin(p,2.2f)||UrbanRoad(p.x,p.z)>=.99f||Reserved(p)||Flat(p-overlook).sqrMagnitude<27*27)continue;
   float gap=Clearance(p);
   if(gap<4||gap<10&&!PlantFits(p,1.38f,1.38f))continue;
   int biome=Biome(p);float yaw=R.value*360;
   V q=Ground(p,-.155f);
   if(i<31&&biome!=3&&gap>9&&PerlinNoise(p.x*.006f+51,p.z*.006f+32)>.32f){
    float h=R.Range(6f,16f),w=h*.034f;
    if(export){indexForest.Add(q.x);indexForest.Add(q.z);indexForest.Add(w*.5f);continue;}
    Block(q,"tree",w*.5f);
    Part(biome==1?"F7F3D8/birch":"674932",q+V.up*h*.34f,new V(w,h*.81f,w),yaw,pipe);
    if(biome==0)for(int j=0;j<3;j++)Part(j==0?"174636/leaf":"285C3A/leaf",q+V.up*(.21f+j*.18f)*h,new V(.19f-j*.033f,.47f,.19f-j*.033f)*h,yaw+32*j,fir);
    else for(int j=-1;j<=1;j++)Part(biome==1?"97AF46/leaf":"3F733A/leaf",q+new V(j*.081f,.77f-Abs(j)*.13f,.048f*j)*h,new V(.145f,.32f,.154f)*h,yaw+j*50,broad);
   }else if(i%7==0){
    float size=R.Range(.045f,.29f);
    if(!export)Part("A69980/Stone",q,new V(size,size*.81f,size*.74f),yaw,stone);
   }else if(i%4==1&&biome!=3){
    if(!export)Part("527236/leaf",q+V.up*.28f,new V(1.1f,.93f,.74f),yaw,broad);
   }else{
    if(export){
     for(int j=0;j<5;j++){var unused=R.Range(.17f,.56f);}
     continue;
    }
    for(int j=0;j<5;j++)Part(biome==3?"BBAB54/blade":"8C9F43/blade",q+XZ(Sin(j+yaw)*.21f,Cos(j+yaw)*.22f),new V(.055f,R.Range(.17f,.56f),.044f),yaw,cone);
   }
  }
  if(!export){Flush();root=world;reuse=false;}
  R.state=state;
 }
}
