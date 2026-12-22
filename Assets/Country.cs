using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using R=UnityEngine.Random;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public partial class Rivals{
 Transform[] boats=new Transform[3];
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
  NearTrunks();
#if !RR_BOT
  scenicClock+=Time.deltaTime;
  Understory();
#endif
 }
}
