#if RR_VERIFY
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using System.Collections;
public partial class Rivals{
 IEnumerator ReviewHamlets(){
  BeginFrameSet("Hamlets",1600,900,2);
  SelectCar(1);Drive();EmptyStreet();
  Ensure(villages.Count==16&&homes>147,"small towns");
  int count=0;
  for(int i=0;i<villages.Count;i++){
   var village=villages[i];
   var r=routes[village.street];
   V p=StreetAt(r,Extent(r)*.417f,1,out V dir,out _);
   int n=0;
   foreach(var a in estates)if(Flat(a.p-village.at).sqrMagnitude<284*284)n++;
   if(n>=6)count++;
   int weather=i%4==2?1:0;
   yield return SetScene(p,dir,weather,9);
   ReviewCapture("lane"+i);
   V target=villageFocus[i];
   FrameAt(AtPaving(target-village.right*155+village.forward*75,98),target,62);
   ReviewCapture("plan"+i);
   V corridor=StreetAt(r,Extent(r)*.445f,1,out _,out _);
   FrameAt(AtPaving(corridor,3.28f),target+V.up*3.7f,65);
   ReviewCapture("focus"+i);
   V sign=villageBoard[i];
   yield return SetScene(village.at,village.forward,0);
   V near=StreetAt(r,0,1,out V f,out _);
   FrameAt(AtPaving(sign-f*13-V.Cross(V.up,f)*3.839f,1.71f),sign,39);
   ReviewCapture("board"+i);
  }
  Ensure(count==16,"missing village");
  Debug.Log("HAMLET_PASS "+count);
 }
}
#endif
