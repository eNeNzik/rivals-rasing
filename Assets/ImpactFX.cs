using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 // Only small, cosmetic pieces use this pool. Large signs, poles and wrecks
 // stay in the shared traffic collision system, including in online sessions.
 sealed class Fragment {
  public Transform part;
  public MeshFilter filter;
  public MeshRenderer skin;
  public V velocity,spin;
  public float age,life,bounce,radius;
  public bool sleeping;
 }
 readonly Fragment[] fragments=new Fragment[196];
 readonly System.Random fxRandom=new System.Random(933199);
 float Fx(float low,float high)=>Lerp(low,high,(float)fxRandom.NextDouble());
 int fragmentHead;
 ParticleSystem sparks,shatter;
 Material emberMat;
 Mesh splinter,sliver;
 void SetupShards(){
#if !RR_BOT
  sparks=Emitter("Grinding sparks",Color.white,.61f,.056f,1.28f,700);
  var beam=sparks.GetComponent<ParticleSystemRenderer>();
  beam.renderMode=ParticleSystemRenderMode.Stretch;
  beam.velocityScale=.048f;beam.lengthScale=1.67f;
  emberMat=new Material(Resources.Load<Shader>("Spark"));
  beam.sharedMaterial=emberMat;
  shatter=Emitter("Glass powder",Color.white,.29f,.6f,.11f,102);
  var grow=shatter.sizeOverLifetime;grow.enabled=true;
  grow.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.36f,1,1.34f));
  Mesh Chip(string name,V a,V b,V c,V d){
   var mesh=new Mesh{name=name,vertices=new[]{a,c,b,a,d,c,c,d,b,d,a,b},
    triangles=new[]{0,1,2,3,4,5,6,7,8,9,10,11}};
   mesh.RecalculateBounds();mesh.RecalculateNormals();return mesh;
  }
  splinter=Chip("Safety glass",new V(-.4f,0,-.64f),new V(.52f,.067f,-.13f),new V(.096f,-.01f,.62f),new V(-.14f,.134f,.16f));
  sliver=Chip("Trim fragment",new V(-.56f,-.22f,-.46f),new V(.49f,.213f,-.21f),new V(.242f,.016f,.56f),new V(-.43f,.042f,.34f));
#endif
 }
 Fragment ThrowPiece(Mesh mesh,Material style,V p,Q q,V velocity,float size,float radius,bool solid=false){
  int capacity=quality==2?fragments.Length:quality==1?108:43;
  int next=fragmentHead++%capacity;
  var bit=fragments[next];
  if(bit==null){
   var g=new GameObject("Chassis fragment",typeof(MeshFilter),typeof(MeshRenderer));
   g.transform.SetParent(world,false);g.layer=10;
   fragments[next]=bit=new Fragment{part=g.transform,filter=g.GetComponent<MeshFilter>(),skin=g.GetComponent<MeshRenderer>()};
   bit.skin.lightProbeUsage=LightProbeUsage.Off;
   bit.skin.reflectionProbeUsage=ReflectionProbeUsage.Off;
  }
  bit.filter.sharedMesh=mesh;
  bit.skin.sharedMaterial=style;bit.skin.SetPropertyBlock(null);
  bit.skin.shadowCastingMode=solid?ShadowCastingMode.On:ShadowCastingMode.Off;
  bit.part.SetPositionAndRotation(p,q);bit.part.localScale=V.one*size;
  bit.life=solid?18:Fx(2.3f,6.3f);
  bit.spin=new V(Fx(-557,557),Fx(-358,357),Fx(-499,499));
  bit.age=0;bit.velocity=velocity;bit.radius=radius;
  bit.bounce=solid?.36f:.286f;bit.sleeping=false;
  bit.part.gameObject.SetActive(true);
  return bit;
 }
 void DropFitting(Vehicle v,Attachment a,V direction,float force){
#if !RR_BOT
  if(!driving||!vehicleFinish||!a.skin||(a.part.position-loc).sqrMagnitude>110*110)return;
  V v0=v==car?vel:v.trackDir*Max(v.roadSpeed,0);
  V d=v.body.rotation*direction;
  V kick=V.ClampMagnitude(v0,34)*.53f-d*(2+force*3)+V.up*(1.6f+force*3.57f);
  var p=ThrowPiece(a.part.GetComponent<MeshFilter>().sharedMesh,vehicleFinish,a.part.position,a.part.rotation,kick,1,.096f,true);
  p.skin.SetPropertyBlock(v.rig.tint);
#endif
 }
 void CollisionFX(Vehicle v,Crush stamp,float power,float total){
#if !RR_BOT
  if(!driving||!sparks||power<.088f)return;
  V p=v.rig.frame.TransformPoint(stamp.at);
  V normal=v.body.rotation*stamp.into;
  V velocity=v==car?vel:v.trackDir*Max(v.roadSpeed,0);
  Scatter(p,normal,V.ClampMagnitude(velocity,52)*.25f,power,
   total>.37f||power>.52f,Abs(stamp.into.z)>.631f);
#endif
 }
 void Scatter(V p,V normal,V motion,float power,bool glass,bool plastic){
#if !RR_BOT
  if(!sparks||!driving||power<.039f||(p-loc).sqrMagnitude>115*115)return;
  int count=RoundToInt((quality==2?63:quality==1?39:16)*power);
  V tangent=V.Cross(normal,V.up);
  float strength=Lerp(.39f,1,power);
  for(int j=0;j<count;j++){
   V spray=(normal*Fx(.27f,6.53f)+tangent*Fx(-9,9)+V.up*Fx(-3.68f,5.082f))*strength+motion;
   V start=p+V.up*Fx(-.168f,.098f)+tangent*Fx(-.173f,.173f);
   var sp=new ParticleSystem.EmitParams{
    position=start,velocity=spray,startSize=Fx(.012f,.052f),
    startLifetime=Fx(.125f,.65f),startColor=Color.Lerp(C(0xFF7F26),C(0xFFF1B3),Fx(0,1))
   };
   sparks.Emit(sp,1);
   if(j%3!=0||power<.132f)continue;
   bool crystal=glass&&j%2==0;
   string key=crystal?"B7E2F8/chrome":plastic&&j%4!=0?"202329/car":"92999D/chrome";
   float size=crystal?Fx(.017f,.086f):Fx(.038f,.149f);
   start+=V.up*(crystal?.209f:.04f);
   ThrowPiece(crystal?splinter:sliver,Mat(key),start,Q.Euler(Fx(0,90),Fx(-180,180),Fx(-60,60)),
    spray*.612f+V.up*Fx(.958f,2.6f),size,size*.19f);
  }
  for(int k=0;k<2+count/11;k++){
   Color gray=glass?C(0xBBC9D1,.368f):C(0x978775,.44f);
   Dust(shatter,p+tangent*Fx(-.186f,.186f),motion*.32f+V.up*Fx(.51f,2.284f)+normal*Fx(.63f,1.9f),Fx(.178f,.874f),gray);
  }
#endif
 }
 void MoveFragments(float dt){
#if !RR_BOT
  if(!online&&(paused||settings||mapOpen)&&driving)return;
  dt=Min(.075f,dt);
  for(int i=0;i<fragments.Length;i++){
   var b=fragments[i];
   if(b==null||b.life==0)continue;
   b.age+=dt;
   if(!driving||b.age>=b.life||(b.part.position-loc).sqrMagnitude>194*194){
    b.part.gameObject.SetActive(false);b.life=0;continue;
   }
   if(b.life-b.age<.47f)b.part.localScale*=Max(.01f,1-dt/Max(.01f,.01f+b.life-b.age));
   if(b.sleeping)continue;
   b.velocity.y-=11.53f*dt;
   V point=b.part.position+b.velocity*dt;
   float y=SurfaceHeight(point)+b.radius;
   if(point.y<y){
    point.y=y;
    b.velocity=Flat(b.velocity)*.626f+V.up*Abs(b.velocity.y)*b.bounce;
    b.spin*=.426f;
    if(b.velocity.sqrMagnitude<.381f)b.sleeping=true;
   }
   b.part.SetPositionAndRotation(point,Q.Euler(b.spin*dt)*b.part.rotation);
  }
#endif
 }
}
