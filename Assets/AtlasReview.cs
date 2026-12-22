#if RR_VERIFY
using System.Collections;
using UnityEngine;
using V=UnityEngine.Vector3;
using U=UnityEngine.Vector2;
using static UnityEngine.Mathf;
public partial class Rivals {
 void CheckMovingChart(){
  V origin=loc;int checks=0,moving=0,edges=0;
  completed=EventMask;mapAll=true;marked=-1;ShowPage(0,0);OpenMap();
  void TapAt(U pt){
   SamplePointer(pt,false,false,false);
   SamplePointer(pt,true,true,false);
   SamplePointer(pt,true,false,false);
   SamplePointer(pt,false,false,true);
   checks++;
  }
  for(int side=0;side<2;side++){
   var button=new U(side==0?1518:1015,626);
   for(int n=1;n<PageCount;n++){
    TapAt(button);
    Ensure(atlasPage==(side==0?n:PageCount-1-n),"same-pixel repeated page click "+n);
    for(int t=0;t<9;t++){
     SamplePointer(button,false,false,false);
     Ensure(pointer==button,"page arrow hover flicker");
    }
   }
  }
  U row=AtlasRow(1).center;
  SamplePointer(row,false,false,false);MoveCursor(1);
  SamplePointer(row,false,false,false);Ensure(atlasKeys&&pointer==row,"keyboard kept mouse coordinates");
  TapAt(row);Ensure(marked==1&&!mapOpen,"click after keyboard without moving");
  marked=-1;OpenMap();
  SamplePointer(row,true,true,false);ScrollAtlas(1);
  SamplePointer(row,false,false,true);Ensure(mapOpen&&marked<0,"page changed during press");
  ShowPage(0,0);
  for(int mode=0;mode<2;mode++)for(int id=0;id<Sites;id++){
   loc=Destination(id)+new V(-38,0,24);
   marked=-1;mapAll=mode==1;OpenMap();ShowPage(SiteKind(id),0);PlacePins();
   U at=pinAt[id];
   Ensure(pinVisible[id],"not on chart "+id);
   SamplePointer(at,false,false,false);ScrollAtlas(1);SamplePointer(at,true,true,false);
   U car=WorldMap(loc);
   for(int t=0;t<13;t++){
    loc+=new V(2.3f,0,-.9f);TrackAtlas();PlacePins();
    SamplePointer(at,true,false,false);
    Ensure(pinAt[id]==at&&FindPin(pointer)==id,"motion stole marker "+id);
    Ensure((Reader(atlasFrame,false).Project(loc)-WorldMap(loc)).sqrMagnitude<.001f,"car offset");
    moving++;
   }
   Ensure((car-WorldMap(loc)).sqrMagnitude>.25f,"live car stalled");
   SamplePointer(at,false,false,true);
   Ensure(!mapOpen&&marked==id,"wrong destination "+id);
   if(!wide&&pinCaption[id].width>0){
    marked=-1;OpenMap();PlacePins();
    if(pinCaption[id].width>0){
     TapAt(pinCaption[id].center);
     Ensure(!mapOpen&&marked==id,"click label "+id);edges++;
    }
   }
   checks++;
  }
  loc=origin;marked=-1;mapAll=true;OpenMap();ShowPage(0,0);
  SamplePointer(BadgeAt(0),true,true,false);
  SamplePointer(BadgeAt(1),false,false,true);Ensure(mapOpen&&marked<0,"drag between pins");
  TapAt(new U(1457,57));Ensure(!mapOpen,"close atlas");
  pointer=U.zero;completed=0;
  Debug.Log("MOVING_ATLAS_PASS clicks="+checks+" held_frames="+moving+" captions="+edges+" sites="+Sites);
 }
 void CheckMessages(){
  mapOpen=false;online=true;completed=EventMask;marked=-1;ShowPage(0,0);
  float now=Time.realtimeSinceStartup;
  ReceiveNet(new RRPacket{op="text",text="EVENT COOLDOWN",sec=17});
  Ensure(tipCounter==tip&&messages.Count==0,"server notice not chat");
  tipStart=Time.unscaledTime-.25f;
  ReceiveNet(new RRPacket{op="invite",name="Livia",n=1,sec=15});inviteFrom=now-.56f;inviteEnd=now+9;
  ReceiveNet(new RRPacket{op="text",n=7,text="Livia #7    Зустрінемося на старті!"});
  textUntil=now+4;
  skillTime=.62f;skill=1;skillAt=Time.unscaledTime-.29f;
  ReviewCapture("invitation",false,true);
  SamplePointer(new U(1494,220),true,true,false);
  SamplePointer(new U(1494,220),false,false,true);
  Ensure(invitation==null,"dismiss invitation");
  pointer=U.zero;messages.Clear();textUntil=0;skillTime=tipTime=0;
  active=0;EventPoint(32,2.2f,out var pose,true);
  PutCar(EventPoint(32,2.2f,out pose,true),pose*V.forward);
  ShowNetGrid(new RRPacket{race=1,k=355});
  ReceiveNet(new RRPacket{op="race",n=1,k=2,gate=1,rank=1,amount=9,sec=-12});
  queueAt=now-.3f;queueSpan=15;ChaseCamera(.04f);
  ReviewCapture("queue",false,true);
  ReceiveNet(new RRPacket{op="cancel",n=1,sec=15});
  Ensure(!racing&&!netWaiting&&nearMeet==0,"front row retry");
  tipStart=Time.unscaledTime-.35f;
  ReviewCapture("retry",false,true);
  loc+=V.right*9;FindSites();Ensure(gridRetry<0,"out of grid");
  online=false;marked=-1;tipTime=0;ResetAt(0);
  Debug.Log("NOTICE_PASS invitation, timer, close and retry");
 }
 IEnumerator ReviewAtlas(){
  BeginFrameSet("Atlas",1600,900,4);
  SelectCar(0);Drive();EmptyStreet();
  yield return SetScene(road[0],Forward(0),0);
  completed=0;mapAll=true;marked=-1;OpenMap();
  void Capture(string key){
   ReviewCapture(key,false,true);
  }
  void PressAt(U at){
   SamplePointer(at,true,true,false);SamplePointer(at,false,false,true);pointer=U.zero;
  }
  Capture("country");
  Ensure(mapOpen&&shelf.Count==meets.Length,"atlas list count");
  int hits=0;
  for(int progress=0;progress<=2;progress++){
   completed=progress==0?0:progress==1?513:EventMask;
   for(int i=0;i<Sites;i++)for(int mode=0;mode<2;mode++){
    loc=Destination(i);CenterAtlas();wide=mode>0;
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
  CheckMovingChart();CheckMessages();
  ResetAt(0);
  completed=0;mapAll=true;OpenMap();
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
