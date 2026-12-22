#if RR_VERIFY
using System.Collections;
using UnityEngine;
using V=UnityEngine.Vector3;
using U=UnityEngine.Vector2;
using static UnityEngine.Mathf;
public partial class Rivals {
 IEnumerator ReviewAtlas(){
  BeginFrameSet("Atlas",1600,900,4);
  SelectCar(0);Drive();EmptyStreet();
  yield return SetScene(road[0],Forward(0),0);
  completed=0;mapAll=true;marked=-1;OpenMap();
  void Capture(string key){
   ReviewCapture(key,false,true);
  }
  void PressAt(U at){
   pressStart=pointer=at;clicking=true;DrawUI();clicking=false;pointer=U.zero;
  }
  Capture("country");
  Ensure(mapOpen&&shelf.Count==meets.Length,"atlas list count");
  int hits=0;
  for(int progress=0;progress<=2;progress++){
   completed=progress==0?0:progress==1?513:EventMask;
   for(int i=0;i<Sites;i++)for(int mode=0;mode<2;mode++){
    loc=Destination(i);wide=mode>0;
    PlacePins();
    for(int j=0;j<Sites;j++){
     if(!atlasFrame.Contains(WorldMap(Destination(j))))continue;
     Ensure(pinVisible[j]&&FindPin(pinAt[j])==j,"hidden or misdirected pin "+j+" from "+i);
     Ensure((pinAt[j]-WorldMap(loc)).magnitude>pinRadius[j]+16,"pin on player");
     hits++;
    }
   }
  }
  Debug.Log("PINS_PASS hits="+hits);
  ResetAt(0);
  completed=0;wide=true;
  for(int i=0;i<Sites;i++)if(!Reachable(i)){
   PressAt(BadgeAt(i));Ensure(marked<0&&mapOpen,"closed region marker");break;
  }
  PressAt(BadgeAt(4));Ensure(marked==4&&HasGuide&&!mapOpen,"available region locked event");
  OpenMap();PressAt(new U(1084,46));Ensure(mapOpen&&marked<0,"clear route");
  PressAt(new U(593,44));Ensure(!wide,"local chart");Capture("port");
  completed=0xff;PressAt(new U(1112,182));Ensure(atlasFilter==1&&shelf.Count>0,"filter playable");
  Capture("playable");
  PressAt(new U(1222,182));Ensure(atlasFilter==2&&shelf.Count==8,"filter won");
  PressAt(new U(1007,182));
  MoveCursor(-1);Ensure(mapFocus==meets.Length-1&&atlasPage==PageCount-1,"atlas wrap");
  ScrollAtlas(1);Ensure(atlasPage==PageCount-1,"page last");MoveCursor(-1);
  PressAt(new U(811,57));Capture("tours");
  PressAt(new U(1295,136));Capture("depots");
  PressAt(new U(1443,136));Capture("services");
  PressAt(AtlasRow(0).center);Ensure(!mapOpen&&marked==FuelStart&&HasGuide,"service route");
  OpenMap();Capture("route");mapOpen=false;
  completed=EventMask;
  mapAll=false;marked=-1;ShowPage(0,0);
  yield return SetScene(suburbs[4],V.left,1);
  OpenMap();ScrollAtlas(3);Capture("hills");mapOpen=false;
  yield return SetScene(meets[37].path[0],V.forward,3);
  ChooseSite(36);ChaseCamera(.02f);Capture("farRadar");
  OpenMap();Capture("far");mapOpen=false;
  Begin(41);countdown=0;arrivalTime=0;
  ChaseCamera(.02f);Capture("radar");
  mapAll=true;OpenMap();Capture("ongoing");
  PressAt(BadgeAt(4));Ensure(mapOpen&&marked<0,"active race navigation lock");
  racing=false;mapFocus=-1;marked=-1;english=true;completed=0;ShowPage(0,0);
  BeginFrameSet("Atlas",960,720,2);Capture("english43");
  BeginFrameSet("Atlas",1680,720,2);Capture("english219");
  Debug.Log("ATLAS_PASS events="+meets.Length+" pages="+PageCount+" sites="+Sites);
 }
}
#endif
