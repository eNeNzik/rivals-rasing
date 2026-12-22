using UnityEngine;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using R=UnityEngine.Random;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public partial class Rivals{
 void Coast(){
#if !RR_BOT
  FleetAtSea();
#endif
  Docks();Seafront();Resort();
  Flush();
 }
 void Countryside(){
  Fish();
  NearTrunks();
#if !RR_BOT
  scenicClock+=Time.deltaTime;
  Understory();
#endif
 }
}
