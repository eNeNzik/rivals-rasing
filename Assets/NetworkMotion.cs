using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Rivals {
 PlaybackClock playback=new PlaybackClock();
 readonly Dictionary<int,TrailBuffer> historyByCar=new Dictionary<int,TrailBuffer>();
 void BufferTraffic(RRPacket frame){
  if(!playback.Frame(frame.stamp,Time.realtimeSinceStartupAsDouble))return;
  netCars=frame.cars??Array.Empty<RRCar>();
  visibleIds.Clear();
  foreach(var car in netCars){
   if(car.id==userId&&!netWaiting||car.parked||!float.IsFinite(car.x+car.z+car.yaw+car.speed))continue;
   visibleIds.Add(car.id);
   if(!historyByCar.TryGetValue(car.id,out var buffer))historyByCar[car.id]=buffer=new TrailBuffer();
   buffer.Add(car,frame.stamp,playback.cursor);
  }
  expiredIds.Clear();
  foreach(var id in historyByCar.Keys)if(!visibleIds.Contains(id))expiredIds.Add(id);
  foreach(var id in expiredIds)historyByCar.Remove(id);
 }
 V MapPosition(RRCar c)=>historyByCar.TryGetValue(c.id,out var h)?h.Sample(playback.cursor).point:XZ(c.x,c.z);
}
