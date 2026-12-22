using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
public partial class Rivals {
 // Outlets use the same cross section and station as each Blender muffler.
 static V Outlet(Rig g,int index){
  Vector4 pipe=index<2?g.fit.pipeA:g.fit.pipeB;
  V socket=new V(index%2==0?pipe.x:-pipe.x,pipe.y,pipe.z);
  return socket+g.shift[index];
 }
 static int PortCount(Rig g)=>g.fit.pipeB.w>0?4:2;
 static void ShiftExhaust(Rig g,Crush stamp){
  for(int i=0;i<PortCount(g);i++){
   V seat=Outlet(g,i)-g.shift[i];
   V offset=V.ClampMagnitude(g.shift[i]+stamp.Push(seat),.53f);
   offset.y=Max(offset.y,-seat.y*.62f);
   g.shift[i]=offset;
  }
 }
#if !RR_BOT
 const int JetBudget=48,LightBudget=4;
 readonly Transform[] torch=new Transform[JetBudget];
 readonly Vector4[] sources=new Vector4[LightBudget];
 readonly float[] importance=new float[LightBudget];
 Mesh torchMesh;
 Material torchMaterial;
 int activeJets,usedLights;
 void EmitJet(V pt,Q rot,float length,float radius){
  if(activeJets==JetBudget)return;
  if(!torchMesh){
   // Three crossing vanes and a short ring inside the nozzle.
   const int slices=9;
   V[] points=new V[(slices+1)*6+13];
   Vector2[] uvs=new Vector2[points.Length];
   int[] indices=new int[slices*18+36];
   int vi=0,ti=0;
   for(int j=0;j<3;j++){
    V axis=Q.AngleAxis(60*j,V.forward)*V.up;
    for(int k=0;k<=slices;k++){
     float z=k/(float)slices;
     int b=vi;
     V trail=V.back*z;
     for(int a=0;a<=1;a++){
      points[vi]=trail+axis*((a*2-1)*1.71f);
      uvs[vi++]=new Vector2(a,z);
     }
     if(k==slices)continue;
     indices[ti++]=b;indices[ti++]=b+2;indices[ti++]=b+1;
     indices[ti++]=b+1;indices[ti++]=b+2;indices[ti++]=b+3;
    }
   }
   int c=vi;uvs[vi++]=new Vector2(.5f,0);
   for(int j=0;j<12;j++){
    points[vi]=Q.AngleAxis(30*j,V.forward)*V.up*.91f;
    uvs[vi++]=new Vector2(.26f,.01f);
    indices[ti++]=c;indices[ti++]=c+1+j;indices[ti++]=c+1+(j+1)%12;
   }
   torchMesh=new Mesh{name="NOx plume",vertices=points,uv=uvs,triangles=indices};
   torchMesh.RecalculateBounds();torchMesh.UploadMeshData(true);
   torchMaterial=new Material(Resources.Load<Shader>("Afterfire")){enableInstancing=true};
  }
  var t=torch[activeJets];
  if(!t){
   GameObject sp=new GameObject("Turbulent jet",typeof(MeshFilter),typeof(MeshRenderer));
   sp.layer=10;
   sp.GetComponent<MeshFilter>().sharedMesh=torchMesh;
   var s=sp.GetComponent<MeshRenderer>();s.sharedMaterial=torchMaterial;
   s.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   s.receiveShadows=false;
   t=torch[activeJets]=sp.transform;t.SetParent(world,false);
  }
  activeJets++;
  if(!t.gameObject.activeSelf)t.gameObject.SetActive(true);
  t.localScale=new V(radius,radius,length);
  t.SetPositionAndRotation(pt,rot);
 }
 void Source(V p,float power,float score){
  int max=quality+2;
  int k=0;
  while(k<usedLights&&importance[k]>=score)k++;
  if(k==max)return;
  if(usedLights<max)usedLights++;
  for(int n=usedLights-1;n>k;n--){importance[n]=importance[n-1];sources[n]=sources[n-1];}
  sources[k]=new Vector4(p.x,p.y,p.z,power);
  importance[k]=score;
 }
 void FlameLights(){
  int last=activeJets;
  usedLights=activeJets=0;
  if(driving&&world.gameObject.activeInHierarchy){
   V viewer=cam.transform.position;
   float dt=ChaseStep(Time.deltaTime,Time.unscaledDeltaTime);
   void Emit(Vehicle v,bool local=false){
    if(v==null||!v.body||!v.body.gameObject.activeInHierarchy||v.rig==null)return;
    var g=v.rig;
    bool lit=local?boost&&!wrecked:!v.civil&&v.hp>0&&(online?g.networkBoost:v.burst>0);
    if(!lit&&v.burn<=0&&g.thrust<=0)return;
    float distance=(v.position-viewer).sqrMagnitude;
    if(!local&&distance>130*130){g.thrust=0;return;}
    g.thrust=local?jetLevel:MoveTowards(g.thrust,lit?1:0,dt*(lit?7.2f:5.7f));
    float flicker=Sin(Time.time*67+v.driverId)*.065f+Sin(Time.time*98.1f+v.position.x*.568f)*.073f;
    if(v.burn>0){
     var fire=g.frame.TransformPoint(new V(0,1.085f,.934f));
     float energy=(1.1f+flicker)*Clamp01(v.burn*.273f);
     Source(fire,-energy,energy*2/(distance+1));return;
    }
    if(g.thrust<.015f)return;
    int pipes=PortCount(g);
    Q facing=g.frame.rotation;
    Q yaw=Q.Euler(3.67f,Clamp(v.wheelSteer,-32,32)*.13f,0);
    for(int a=0;a<pipes;a++){
     float rad=a<2?g.fit.pipeA.w:g.fit.pipeB.w;
     V pt=g.frame.TransformPoint(Outlet(g,a)+V.back*.0075f);
     float k=g.thrust;
     float scale=.65f+.35f*InverseLerp(6,48,Abs(g.lastSpeed));
     float len=(.81f+flicker+.11f*Sin(Time.time*53.46f+a*4.56f))*scale*k;
     len*=Lerp(.63f,1,InverseLerp(.027f,.057f,rad));
     EmitJet(pt,facing*yaw,len,rad*Sqrt(k));
     if(a<2&&distance<61*61){
      V hot=pt+facing*new V(0,.06f,-len*.547f);
      Source(hot,k*(.98f+flicker),local?2:1/(distance+1));
     }
    }
   }
   Emit(car,true);
   foreach(var b in rivals)Emit(b);
   foreach(var b in commuters)if(b.burn>0)Emit(b);
   foreach(var b in salvage)if(b.burn>0)Emit(b);
  }
  for(int i=activeJets;i<last;i++)torch[i].gameObject.SetActive(false);
  Shader.SetGlobalInt("_RRHotCount",usedLights);
  Shader.SetGlobalVectorArray("_RRHot",sources);
  if(grading){grading.heat=sources;grading.spots=usedLights;}
 }
#endif
}
