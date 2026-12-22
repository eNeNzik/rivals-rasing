using UnityEngine;
using static UnityEngine.Mathf;
using Q=UnityEngine.Quaternion;
using V=UnityEngine.Vector3;

public partial class Rivals {
 // The collision position is always authoritative. Only the rendered
 // chassis and the cameras consume the short-lived residual correction.
 V drawResidual;
 float yawResidual;
 void Reconcile(V target,float yaw,bool stop){
  V visible=loc+drawResidual;
  float previous=angle+yawResidual;
  loc=target;angle=yaw;index=Near(loc);
  if(stop){vel=V.zero;actual=spin=spinOut=breakaway=slide=slip=0;boost=false;}
  SettleRide(Q.Euler(0,angle,0)*V.forward,0,true);
  V gap=visible-loc;
  drawResidual=gap.sqrMagnitude<64?V.ClampMagnitude(gap,2.8f):V.zero;
  yawResidual=gap.sqrMagnitude<64?Clamp(DeltaAngle(angle,previous),-20,20):0;
 }
 // The impulse acts on the velocity the server observed before this
 // impact. Our local prediction may already have braked or reversed.
 // Taking the result also makes repeated corrections of one contact safe.
 static bool ContactVelocity(RRPacket p,V predicted,float limit,out V result){
  result=predicted;
  if(p.after==null){
   // Accept a peer that predates resolved velocities.
   result=V.ClampMagnitude(predicted+XZ(p.x,p.z).normalized*Clamp(p.impulse,0,150),limit);
   return true;
  }
  if(!float.IsFinite(p.after.x+p.after.z)||Abs(p.after.x)>111||Abs(p.after.z)>111)return false;
  V motion=XZ(p.after.x,p.after.z);
  if(motion.sqrMagnitude>111*111)return false;
  result=V.ClampMagnitude(motion,limit);
  return true;
 }
 void EasePose(float dt){
  float w=Exp(-dt*19);
  drawResidual*=w;yawResidual*=w;
  if(drawResidual.sqrMagnitude<1e-6f)drawResidual=V.zero;
  if(Abs(yawResidual)<.02f)yawResidual=0;
 }
 void RestoreDents(Vehicle b,string code,bool local=false){
  if((code??"")==b.netWear&&!local||code!=null&&code.Length>44||b.charred)return;
  byte[] marks;
  try{marks=string.IsNullOrEmpty(code)?System.Array.Empty<byte>():System.Convert.FromBase64String(code);}
  catch(System.FormatException){return;}
  if(marks.Length>32||marks.Length%4!=0)return;
  // Rebuild historical marks silently. Only an impact observed since this
  // vehicle was first rendered may throw a new burst of fragments.
  bool fresh=!local&&b.netWear!=null&&b.body&&b.body.gameObject.activeSelf&&marks.Length>0;
  b.netWear=code??"";
  Mesh shell=local?panel:b.bent;
  if(shell){
   shell.vertices=local?undamaged:b.original;
   shell.RecalculateBounds();shell.RecalculateNormals();
   Polish(b);
   ResetPlates(b);
  }
  if(local)frontWear=rearWear=leftWear=rightWear=0;
  for(int i=0;i<marks.Length;i+=4){
   V n=Q.Euler(0,marks[i]*(360f/255)-180,0)*V.forward;
   float axle=(marks[i+1]-128)/60f,force=marks[i+2]/255f,amount=marks[i+3]/255f;
   if(local){
    Incident(axle,n,V.forward,force);
    Dent(b,ref panel,ref undamaged,n,V.forward,axle,force,amount,false);
   }else Dent(b,ref b.bent,ref b.original,n,V.forward,axle,force,amount,fresh&&i+4==marks.Length);
  }
 }
 void DrawBurn(Vehicle b,double end,double cursor,float dt){
  if(b.charred||end<=0||double.IsNaN(end)||double.IsInfinity(end))return;
  float left=Clamp((float)(end-cursor),0,20);
  // Expiry also applies to a wreck first observed long after its fire.
  b.burn=left+Max(.00001f,dt);Burn(b,Max(.00001f,dt));
 }
 void DropRemote(int id,Vehicle b){
  remote.Remove(id);rivals.Remove(b);commuters.Remove(b);
  if(b.bent)Destroy(b.bent);
  b.body.gameObject.SetActive(false);Destroy(b.body.gameObject);
 }
}
