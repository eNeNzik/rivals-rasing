using UnityEngine;
using static UnityEngine.Mathf;
using Q=UnityEngine.Quaternion;
using V=UnityEngine.Vector3;
using U=UnityEngine.Vector2;
public partial class Rivals {
 const float EchoDuration=.69f;
 int crossedGate;
 float markStamp;
 bool lastBand;
 float MarkerPhase=>Clamp01(1-pulse/EchoDuration);
 void BuildMarkers(){
  checkpointArch=new GameObject("Next split");
  poles=new GameObject("Split");finishBand=new GameObject("Finish stripe");
  poles.transform.SetParent(checkpointArch.transform,false);finishBand.transform.SetParent(checkpointArch.transform,false);
  startingGrid=new GameObject("Start stripe");startingGrid.SetActive(false);
  echo=new GameObject("Timing wave");echo.SetActive(false);
  mast=new GameObject("Timing wand").transform;mast.SetParent(poles.transform,false);
#if !RR_BOT
  circle=new PaintStrip(poles,0);finishTile=new PaintStrip(finishBand,1);
  startTile=new PaintStrip(startingGrid,1);responseTile=new PaintStrip(echo,2);
  var shell=new Fabric();
  shell.Tube(alloy,0x101922,V.up*.04f,V.up*.275f,.125f,.091f,16);
  shell.Tube(neon,0xFFFFFF,V.up*.276f,V.up*.335f,.096f,.086f,16);
  shell.Tube(alloy,0x172735,V.up*.334f,V.up*2.19f,.066f,.052f,16);
  shell.Tube(neon,0x5DFFE1,V.up*.41f,V.up*1.79f,.071f,.061f,16);
  shell.Tube(neon,0xE5FFF7,V.up*1.828f,V.up*2.073f,.076f,.076f,16);
  shell.Tube(alloy,0x233344,V.up*2.073f,V.up*2.142f,.079f,.059f,16);
  shell.Tube(neon,0x27FFD1,V.up*2.148f,V.up*2.21f,.091f,.085f,16);
  mast.gameObject.AddComponent<MeshFilter>().sharedMesh=shell.Finish("Transponder");
  var wand=mast.gameObject.AddComponent<MeshRenderer>();
  wand.sharedMaterial=facadePaint;
  wand.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
#endif
 }
 void PostMarker(){
  bool last=checkpoint==Current.gates;
  gateAmount=0;mast.localScale=V.zero;
  poles.SetActive(!last);finishBand.SetActive(last);
#if !RR_BOT
  var pad=last?finishTile:circle;
  pad.Fit(this,last?Current.width[Current.Gate(checkpoint)]-.21f:5.88f,last?2.03f:5.88f);
#endif
 }
 void PulseGate(){
  pulse=EchoDuration;crossedGate=checkpoint;splitTime=elapsed;
  lastBand=checkpoint>=Current.gates;
  echo.SetActive(true);echo.transform.SetPositionAndRotation(Goal,checkpointArch.transform.rotation);
#if !RR_BOT
  responseTile.Copy(lastBand?finishTile:circle);responseTile.Set(0,lastBand?1:0);
#endif
  if(!lastBand)Cue(5,.28f);
 }
 void AdvanceMarker(float dt){
  markStamp=Repeat(markStamp+dt,32);
  if(pulse>0){
   pulse=Max(0,pulse-dt);
#if !RR_BOT
   responseTile.Set(MarkerPhase,lastBand?1:0);
#endif
   if(pulse<=0)echo.SetActive(false);
  }
 }
#if !RR_BOT
 PaintStrip circle,startTile,finishTile,responseTile;
 // Reuse four small dynamic meshes. Fit the marker at the moment the
 // target changes. The verges, road crown and ramps are not coplanar.
 sealed class PaintStrip {
  const int Across=24,Rows=12;
  readonly Mesh mesh;
  readonly Material material;
  readonly Transform target;
  readonly V[] points=new V[(Across+1)*(Rows+1)];
  float width,depth;
  static readonly int paramsId=Shader.PropertyToID("_Ribbon");
  public PaintStrip(GameObject go,int mode){
   target=go.transform;
   material=new Material(Resources.Load<Shader>("CoursePaint"));
   material.SetFloat("_Kind",mode);
   mesh=new Mesh{name=go.name};mesh.MarkDynamic();
   var uv=new U[points.Length];int[] tris=new int[Across*Rows*6];
   int k=0;
   for(int j=0;j<=Rows;j++)for(int i=0;i<=Across;i++){
    int n=i+j*(Across+1);
    uv[n]=new U(i*2f/Across-1,j*2f/Rows-1);
    if(i==Across||j==Rows)continue;
    tris[k++]=n;tris[k++]=n+Across+1;tris[k++]=n+1;
    tris[k++]=n+1;tris[k++]=n+Across+1;tris[k++]=n+Across+2;
   }
   mesh.vertices=points;mesh.uv=uv;mesh.triangles=tris;
   go.AddComponent<MeshFilter>().sharedMesh=mesh;
   var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
  }
  public void Fit(Rivals game,float halfWidth,float halfDepth){
   width=halfWidth;depth=halfDepth;V p=target.position;
   Q q=target.rotation,inv=Q.Inverse(q);
   for(int j=0;j<=Rows;j++)for(int i=0;i<=Across;i++){
    V world=p+q*new V((i*2f/Across-1)*width,0,(j*2f/Rows-1)*depth);
    world.y=game.SurfaceHeight(world)+.037f;
    points[i+(Across+1)*j]=inv*(world-p);
   }
   mesh.vertices=points;mesh.RecalculateBounds();
   Set(0,0);
  }
  public void Copy(PaintStrip from){
   width=from.width;depth=from.depth;
   System.Array.Copy(from.points,points,points.Length);
   mesh.vertices=points;mesh.RecalculateBounds();
  }
  public void Set(float phase,float hot)=>material.SetVector(paramsId,new Vector4(width,depth,phase,hot));
 }
#endif
}
