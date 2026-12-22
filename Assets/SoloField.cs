#if RR_BOT
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 // Score the physical positions after contact resolution, independently
 // from the navigation cursor and the AI's own finish flag.
 void SoloField(int first,int last,int level,int hz,bool after,int trace){
  int starts=0,runs=0,finishes=0,crashes=0,stalls=0,skips=0,unwon=0;
  difficulty=level;float dt=1f/hz;
  float slowest=0;
  int passedRings=0;
  freeLimit=4;
  for(int id=first;id<=last;id++){
   if(meets[id].seconds>0)continue;
   bots=false;Drive();bots=true;Begin(id);countdown=0;
   Ensure(racing&&rivals.Count==4,"field "+id);
   var m=Current;
   var pack=rivals.ToArray();
   float[] nearest={9999,9999,9999,9999};
   V[] prior=new V[4];
   int[] next={1,1,1,1},lost=new int[4];
   int made=0;bool[] scored=new bool[4];
   float maxGap=0;
   runs++;starts+=4;
   // Keep one observer outside the entire route, not a roadblock at
   // the lap seam. The movers go through the normal live AI and SAT.
   PutCar(Ground(doors[0]),V.forward);
   float maxTime=Max(185,m.Length/13);
   for(int step=1;step<=CeilToInt(maxTime*hz);step++){
    float time=step*dt;
    if(after&&racing&&time>m.Length/58)EndEvent(true);
    if(finished&&(resultTime-=dt)<=0)finished=false;
    for(int j=0;j<4;j++)prior[j]=pack[j].position;
    Fall(dt);
    elapsed=time;
    UpdateRivals(dt,V.forward,V.right,0);
    SeparateTraffic(dt);ScoreField(0);
    int alive=0;
    for(int j=0;j<4;j++){
     if(scored[j])continue;
     var b=pack[j];V p=b.position;
     if(b.done)scored[j]=true;
     Ensure(float.IsFinite(p.x+p.y+p.z+b.travel+b.hp+b.offset+b.roadSpeed),"nonfinite driver");
     if(next[j]>m.gates){if(!b.done&&b.hp>0)alive++;continue;}
     int gate=m.Gate(next[j]);
     V d=Flat(p-prior[j]),q=Flat(m.path[gate]-prior[j]);
     float r=(q-d*Clamp01(V.Dot(q,d)/Max(.000001f,d.sqrMagnitude))).magnitude;
     nearest[j]=Min(nearest[j],r);
     if(r<m.width[gate]+1.351f&&Abs(p.y-m.path[gate].y)<5){
      passedRings++;
      nearest[j]=9999;next[j]++;
     }else if(b.travel>m.distance[gate]+25&&lost[j]==0)lost[j]=next[j];
     if(!b.done&&b.hp>0){
      alive++;
      float gap=Flat(EventPoint(b.travel,b.offset,out _,true)-p).magnitude;
      maxGap=Max(maxGap,gap);
      if(trace==j&&step%Max(1,hz/3)==0)Debug.Log(System.FormattableString.Invariant($"SOLO_WATCH id={id} t={time:F2} s={b.travel:F1} gate={next[j]} v={b.roadSpeed:F1} pace={b.speedLimit:F1} offset={b.offset:F2} goal={b.laneGoal:F2} gap={gap:F2} dirt={b.onDirt} pass={b.passing} x={p.x:F2} z={p.z:F2} hp={b.hp:F2}"));
     }
    }
    if(alive==0)break;
   }
   for(int j=0;j<4;j++){
    var b=pack[j];
    if(scored[j]&&next[j]>m.gates){made++;finishes++;continue;}
    if(b.hp<=0){crashes++;continue;}
    if(scored[j])skips++;else stalls++;
    Debug.Log(System.FormattableString.Invariant($"SOLO_MISS id={id} slot={j} done={b.done} next={next[j]} count={m.gates} near={nearest[j]:F1} missing={lost[j]} s={b.travel:F1} total={m.Length:F0} xy={b.position.x:F1},{b.position.z:F1} v={b.roadSpeed:F2} goal={b.laneGoal:F2} side={b.offset:F2} dirt={b.onDirt} hp={b.hp:F2}"));
   }
   slowest=Max(slowest,maxGap);if(made==0)unwon++;
   Debug.Log(System.FormattableString.Invariant($"SOLO_GROUP id={id} made={made} maxGap={maxGap:F2} s={elapsed:F2} name={m.name}"));
   ToGarage();
  }
  Debug.Log(System.FormattableString.Invariant($"SOLO_FIELD model={selected} level={level} hz={hz} post={after} runs={runs} starts={starts} finish={finishes} wreck={crashes} stalled={stalls} missed={skips} empty={unwon} gates={passedRings} gap={slowest:F2}"));
  Ensure(stalls==0&&skips==0&&unwon==0&&runs>0&&logErrors==0,"single player race field");
  Debug.Log("FIELD_PASS");
  Application.Quit(0);
 }
}
#endif
