#if RR_VERIFY
using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using U=UnityEngine.Vector2;
public partial class Rivals {
 IEnumerator ReviewDepots(){
  BeginFrameSet("Depots",1600,900,4);
  SelectCar(0);completed=0;pickingGarage=true;SelectDeparture();
  void Capture(string key){ReviewCapture(key,false,true);}
  Capture("city");
  for(int mode=0;mode<3;mode++){
   completed=mode==0?0:mode==1?1:7;showDistricts=true;
   for(int i=0;i<doors.Length;i++){
    var label=GarageLabel(i);
    for(int k=0;k<i;k++)if(label.Overlaps(GarageLabel(k)))Debug.Log("DEPARTURE_LABEL "+i+" overlaps "+k);
    int zone=Zone(doors[i]);
    Ensure(DepotUnlocked(i)==(mode>=zone),"district progression");
    if(mode<zone)LeaveFrom(i);
    Ensure(pickingGarage&&!driving,"locked garage departure");
    Ensure(Flat(exits[i]-garages[i]).magnitude<27,"shield distance");
   }
   pointer=GarageRow(mode==2?5:7).center;
   Capture("choose"+mode);
  }
  void PressAt(U pt){pressStart=pointer=pt;clicking=true;DrawUI();clicking=false;pointer=U.zero;}
  for(int i=0;i<GarageCount;i++){
   pickingGarage=true;showDistricts=true;PressAt(GaragePin(i));
   Ensure(driving&&home==i&&!pickingGarage,"departure marker "+i);ToGarage();
   pickingGarage=true;showDistricts=true;PressAt(GarageRow(i).center);
   Ensure(driving&&home==i&&!pickingGarage,"departure row "+i);ToGarage();
  }
  home=0;Drive();EmptyStreet();CheckRide();
  Debug.Log("DEPOT_SITES_PASS "+GarageCount);
  for(int i=0;i<GarageCount;i++){
   V p=garages[i],f=Flat(doors[i]-p).normalized,a=V.Cross(f,V.up);
   yield return SetScene(exits[i]+a*22,f,(i%5),3);
   car.body.gameObject.SetActive(false);
   FrameAt(p+f*26+a*8+V.up*4.329f,p+V.up*3.75f,37);
   ReviewCapture("depot"+i);
   car.body.gameObject.SetActive(true);
   Debug.Log($"DEPOT {i} {depots[i]} xyz={p} ref={doors[i]} lane={exits[i]}");
  }
  for(int k=0;k<3;k++){
   home=k==0?0:k==1?6:8;weather=k==0?0:k==1?1:4;
   LightSetup();FromHome();ExitGarage();
   for(int j=0;j<=202;j++){
    if(j>0)AnimateExit(1/60f);
    if(exitTimer>0)ExitCamera(1/60f);else ChaseCamera(1/60f);
    if(j%20==0){yield return null;Capture("leave"+k+"-"+(j/20));}
   }
  }
  home=1;
  var arriving=new RRCar[]{new RRCar{id=78,kind=0,door=GarageCount,x=garages[GarageCount-1].x,z=garages[GarageCount-1].z}};
  var nobody=System.Array.Empty<RRCar>();
  foreach(int hz in new[]{24,60,144,360,600}){
   int id=GarageCount-1;
   void Motion(bool visit){
    online=visit;netCars=visit?arriving:nobody;
    float before=doorHeight[id];
    for(int j=0;j<hz;j++){
     OtherShutters(1f/hz);
     Ensure((visit?1:-1)*(doorHeight[id]-before)>=0,"remote direction");
     before=doorHeight[id];
    }
   }
   Motion(true);
   Ensure(doorHeight[id]==1&&doorHeight[home]==0,"remote lift");
   // Own car and a second player using the same bay simultaneously.
   LiftDoor(id,.86f);Motion(false);Ensure(doorHeight[id]==.86f,"own priority");
   Motion(true);LiftDoor(id,0);Ensure(doorHeight[id]==1,"peer priority");
   Motion(false);Ensure(doorHeight[id]==0,"remote close");
  }
  Debug.Log("DEPOT_DOORS_PASS");
 }
}
#endif
