#if !RR_BOT
using UnityEngine;
using V=UnityEngine.Vector3;
using W=UnityEngine.Vector4;
using Q=UnityEngine.Quaternion;
using static UnityEngine.Mathf;
using System.Collections.Generic;
public partial class Rivals{
 const int skiff=0,sloop=1,cutter=2,passenger=3,cargo=4;
 readonly float[] waterline={6.411f,10.46f,16.742f,32.86f,87.232f};
 readonly float[] beamAtSea={2.346f,3.11f,4.869f,9.216f,16.841f};
 readonly int[] marinePaint={0xE8DBCA,0xB85534,0x356F8B,0x1C7691,0x344C61};
 readonly W[] vesselBow=new W[12],vesselWake=new W[12];
 struct Keel {
  public int model;
  public V point,forward;
  public Q attitude;
  public float length,beam,speed;
  public bool moored;
 }
 readonly List<Keel> moorings=new List<Keel>();
 PlantDraw[] vessels;
 int floating;
 void FleetAtSea(){
  vessels=new PlantDraw[10];
  for(int i=0;i<5;i++)for(int stage=0;stage<2;stage++){
   Fabric f=new Fabric();
   Waterline(f,waterline[i],beamAtSea[i],marinePaint[i],i,stage>0);
   Deckhouse(f,i,stage>0);
   vessels[i+5*stage]=Cast(f,"Coast • "+i+" tier "+stage,stage==0);
  }
 }
 // Longitudinal sections use distinct flare, deadrise and bow profiles.
 // With the waterline at zero, the keel stays below a typical trough.
 static void Waterline(Fabric hull,float length,float beam,int c,int kind,bool far){
  bool sailing=kind==sloop;
  bool ship=kind==cargo,liner=kind==passenger;
  bool flat=ship||liner;
  int stations=far?12:32;
  float rail=ship?4.3f:liner?2.217f:kind==cutter?1.654f:sailing?.943f:.722f;
  float bowHeight=ship?1.76f:liner?.842f:sailing?.364f:.638f;
  V Ring(int index,int station,int s){
   float t=index/(float)stations;
   float profile=flat?1-Pow(t,ship?9:6):1-Pow(t,3.89f);
   if(sailing)profile=Sin(PI*(.163f+t*.837f))*(.894f+.23f*t);
   else if(kind==cutter)profile*=1-.33f*Pow(1-t,4.5f);
   float side=Max(.032f,profile);
   float width=side*(station==0?.218f:station==1?(ship?.76f:.62f):station==2?.939f:station==3?.978f:1);
   float y=station==0?-rail-1.14f:station==1?-rail*.52f:station==2?.134f:station==3?.317f:rail+bowHeight*Pow(t,6);
   float rake=(station==0||station==1?-.039f:station==2?-.019f:station==3?-.013f:0)*Pow(t,7);
   return new V(s*width*beam*.5f,y,length*(t-.5f+rake));
  }
  for(int i=0;i<stations;i++){
   for(int s=-1;s<=1;s+=2){
    for(int k=0;k<4;k++){
     int tone=k<2?0x912F23:k==2?0xF5EBD3:c;
     int a=s>0?i:i+1,b=s>0?i+1:i;
     hull.Quad(alloy,tone,Ring(a,k,s),Ring(a,k+1,s),Ring(b,k,s),Ring(b,k+1,s),1,1);
    }
    if(!far&&kind!=skiff){
     V u=Ring(i,4,s),v=Ring(i+1,4,s);
     float h=ship||liner?.94f:.627f;
     if((i&1)==0)hull.Beam(alloy,0xB3BCC0,u,u+V.up*h,ship?.094f:.038f,ship?.073f:.038f);
     hull.Beam(alloy,0xDDDAD3,u+V.up*h,v+V.up*h,.042f,.049f);
     hull.Beam(0,0x383F42,u,v,.079f,.081f);
    }
   }
   hull.Quad(flat?alloy:0,flat?0x738284:0xA88867,
     Ring(i,4,-1),Ring(i+1,4,-1),Ring(i,4,1),Ring(i+1,4,1),1,1);
  }
  for(int k=0;k<4;k++){
   hull.Quad(alloy,c,Ring(0,k,-1),Ring(0,k+1,-1),Ring(0,k,1),Ring(0,k+1,1),1,1);
   hull.Quad(alloy,c,Ring(stations,k,1),Ring(stations,k+1,1),Ring(stations,k,-1),Ring(stations,k+1,-1),1,1);
  }
 }
 static void Canvas(Fabric cloth,V tack,V clew,V peak,int color,bool far){
  int n=far?3:9,m=far?4:13;
  V At(float x,float y){
   V foot=V.Lerp(tack,clew,x);
   V wind=V.right*(.556f*Sin(PI*x)*(.75f+.26f*y));
   return V.Lerp(foot,peak,y)+wind*(1-y)+V.left*(y*.048f*x);
  }
  for(int i=0;i<n;i++)for(int j=0;j<m;j++){
   float x=(float)i/n,y=(float)j/m;
   V u=At(x,y),v=At(x+1f/n,y),w=At(x,y+1f/m),q=At(x+1f/n,y+1f/m);
   int c=!far&&j==m-4?0xBF4427:!far&&j<1?0x25425A:color;
   cloth.Quad(0,c,u,w,v,q,1,1);
   cloth.Quad(0,c,v,q,u,w,1,1);
   if(!far&&i==n-1)cloth.Beam(0,0xB6A798,v,q,.027f,.036f);
  }
 }
 void Deckhouse(Fabric f,int kind,bool distant){
  const int white=0xECEADC,nightBlue=0x233D56,ink=0x204052;
  void Post(V a,V b,float diameter,int c=0xAEB9BF)=>f.Tube(alloy,c,a,b,diameter*.5f,diameter*.462f,8);
  void Rod(V a,V b,int c=0x383C3E)=>f.Beam(0,c,a,b,.037f,.037f);
  if(kind==skiff){
   f.Slab(0,0xB8B9B1,0,.738f,-1.337f,2.102f,.172f,3.2f);
   f.Slab(0,0xAF7352,0,.837f,-1.339f,1.912f,.043f,3.113f);
   f.Slab(alloy,0xEDDFCE,0,.893f,1.619f,1.61f,.332f,1.38f);
   f.Slab(alloy,white,0,.872f,.431f,1.946f,.431f,1.198f);
   V nose=new V(0,1.22f,2.793f);
   f.Quad(alloy,0x804F38,new V(-.822f,1.073f,1.277f),nose,new V(.822f,1.073f,1.277f),nose,1,1,0,true);
   for(int s=-1;s<=1;s+=2){
    V low=new V(.964f*s,1.051f,.958f),high=new V(.773f*s,1.821f,.177f);
    V end=new V(.921f*s,1.062f,-.99f);
    V toe=new V(0,1.092f,1.168f),aim=new V(0,1.839f,.342f);
    V a=s>0?high:aim,b=s>0?aim:high,c=s>0?low:toe,g=s>0?toe:low;
    f.Quad(43,0x2E596F,c,a,g,b,1,1);
    f.Quad(43,0x2E596F,a,b,c,g,1,1);
    f.Quad(43,0x385366,low,high,end,end,1,1,0,true);
    f.Quad(43,0x385366,high,low,end,end,1,1,0,true);
    Rod(low,high);Rod(high,end);Rod(high,aim);Rod(toe,aim);
    f.Slab(0,0xDFB289,s*.527f,1.017f,-.684f,.673f,.243f,.684f);
    f.Box(0,white,new V(s*.536f,1.356f,-1.046f),new V(.685f,.867f,.161f),Q.Euler(-13,0,0));
    f.Slab(alloy,0x7B8C94,s*.53f,1.079f,-.99f,.723f,.056f,.131f);
    f.Slab(0,0x176DA4,s,1,.415f,.161f,.181f,1.461f);
    f.Slab(neon,s>0?0x309856:0xE94236,s*.884f,1.145f,1.175f,.125f,.081f,.094f);
    f.Slab(0,white,s*1.044f,.924f,-1.436f,.147f,.334f,2.475f);
    for(int k=0;k<3;k++){
     V p=new V(s*1.129f,.879f,-.06f-k*1.113f);
     f.Tube(0,white,p-V.up*.41f,p+V.up*.112f,.106f,.116f,10);
     f.Tube(0,0x275079,p-V.up*.39f,p-V.up*.306f,.113f,.116f,10);
    }
    Rod(new V(s*1.054f,1.124f,.85f),new V(s*.639f,1.48f,2.474f),0x97A6AA);
    Rod(new V(s*.639f,1.48f,2.474f),new V(0,1.51f,3.159f),0x97A6AA);
    Rod(new V(s*.645f,1.153f,2.47f),new V(s*.639f,1.48f,2.474f),0x97A6AA);
   }
   f.Slab(alloy,0x304653,0,1.176f,-.135f,1.629f,.255f,.559f);
   f.Slab(0,0xC59C7A,0,.999f,-2.417f,1.929f,.317f,.701f);
   f.Slab(0,0xF0EBE7,0,1.171f,-2.814f,2.067f,.422f,.201f);
   f.Slab(0,0x89362D,0,1.261f,-2.828f,2.08f,.083f,.217f);
   f.Tube(alloy,0x323A40,new V(0,-.34f,-3.34f),new V(0,1.25f,-3.47f),.174f,.415f,12);
   f.Tube(alloy,0xC03A23,new V(0,1.229f,-3.464f),new V(0,1.382f,-3.479f),.421f,.327f,12);
   f.Tube(0,0x272630,new V(0,1.366f,-3.479f),new V(0,1.407f,-3.48f),.331f,.221f,12);
   return;
  }
  if(kind==sloop){
   V mast=new V(0,13.457f,1.124f),tack=new V(0,2.574f,1.114f);
   Post(tack-V.up*1.68f,mast,.123f);
   V clew=new V(-1.709f,2.61f,-4.168f);
   Post(tack,clew,.108f);
   Canvas(f,tack,clew,mast,white,distant);
   Canvas(f,new V(.724f,2.393f,.461f),new V(0,1.456f,4.924f),mast-V.up*.422f,0xFCE5BA,distant);
   f.Slab(alloy,white,0,1.041f,-.82f,1.928f,.821f,4.187f);
   f.Slab(shopGlass,ink,0,1.537f,-.528f,1.777f,.433f,2.995f);
   f.Slab(alloy,white,0,1.794f,-.56f,1.96f,.132f,3.011f);
   for(int n=-1;n<=1;n+=2){
    Rod(mast,new V(n*1.433f,1,.49f));
    Rod(mast,new V(n*.642f,1,-4.94f));
   }
   Rod(mast,new V(0,1.24f,5.23f));
   f.Slab(neon,0xF0E5CB,0,13.46f,1.124f,.178f,.152f,.15f);
   return;
  }
  if(kind==cutter){
   f.Slab(0,white,0,2.428f,2.323f,3.86f,1.871f,5.23f);
   f.Slab(43,ink,0,3.758f,2.61f,3.859f,.979f,4.523f);
   f.Slab(0,white,0,4.283f,2.618f,4.21f,.188f,4.837f);
   for(int i=-2;i<=2;i++)f.Slab(0,white,i*.926f,3.78f,4.858f,.132f,1.06f,.121f);
   for(int s=-1;s<=1;s+=2){
    Post(new V(2*s,1.16f,-6),new V(1.47f*s,6.728f,-5),.248f);
    Rod(new V(1.47f*s,6.728f,-5),new V(.02f,9,.727f));
    Post(new V(1.47f*s,6.728f,-5),new V(s*4.3f,4.71f,-6),.103f);
    if(!distant)for(int j=0;j<5;j++){
     V p=new V(s*(2.39f-.019f*j),1.19f,-4.715f+j*1.761f);
     f.Tube(0,0x242A2D,p,p+V.right*(s*.211f),.361f,.34f,12);
    }
   }
   Post(new V(-1.47f,6.728f,-5),new V(1.47f,6.728f,-5),.196f);
   Post(new V(0,3,.623f),new V(0,9.157f,.76f),.161f);
   f.Slab(0,white,0,8,.746f,1.842f,.189f,.219f);
   f.Slab(0,0x282D30,1.405f,4.598f,-.333f,.574f,2.562f,.476f);
   for(int n=0;n<4;n++)f.Slab(0,n%2==0?0xB78224:0x5B7B78,n%2-.5f,2.034f,-2.5f-n*.76f,1.054f,.903f,1.018f);
   return;
  }
  if(kind==passenger){
   f.Slab(0,white,0,3.136f,-1.42f,7.351f,2.382f,25.831f);
   f.Slab(43,nightBlue,0,3.536f,-1.51f,7.417f,1.112f,25.482f);
   f.Slab(alloy,white,0,4.447f,-1.42f,8.073f,.417f,26.951f);
   f.Slab(alloy,white,0,5.166f,3.817f,6.793f,1.844f,10.723f);
   f.Slab(43,ink,0,6.638f,4,6.685f,1.472f,10.141f);
   f.Slab(alloy,white,0,7.53f,3.614f,7.798f,.366f,11.76f);
   f.Slab(0,0x1F5471,0,8.312f,-.441f,1.571f,1.52f,2.49f);
   f.Slab(0,0x303235,0,9.129f,-.441f,1.632f,.246f,2.57f);
   Post(new V(0,7.54f,6.32f),new V(0,12.12f,6.38f),.231f);
   f.Slab(neon,0xFF7840,0,12.167f,6.386f,.298f,.315f,.254f);
   for(int i=-6;i<=6;i++)f.Slab(alloy,white,0,3.362f,-1.51f+2*i,7.524f,1.644f,.14f);
   for(int i=-3;i<=3;i++)f.Slab(0,white,i*1.037f,6.689f,9.089f,.121f,1.532f,.143f);
   if(!distant)for(int s=-1;s<=1;s+=2){
    for(int k=-2;k<=2;k++){
     V p=new V(s*3.579f,5.45f,-7+1.566f*k);
     f.Tube(0,0xE4642E,p-V.forward*.531f,p+V.forward*.531f,.373f,.373f,12);
    }
    Lettering(f,new V(s*4.701f,1.35f,-3.42f),V.right*s,"VALDORIA",.8f,0,white);
   }
   return;
  }
  f.Slab(0,0x19293A,0,.169f,-9,16.744f,1.46f,46);
  f.Slab(0,white,0,8.53f,-31.722f,13.868f,8.9f,11.426f);
  f.Slab(0,nightBlue,0,13.126f,-31.92f,13.902f,1.21f,11.348f);
  f.Slab(0,white,0,14.017f,-31.92f,14.248f,.673f,11.711f);
  f.Slab(0,0xA73524,2.74f,16.28f,-33,3.466f,4.2f,4.67f);
  f.Slab(0,0x2A2929,2.74f,18.65f,-33,3.588f,1.28f,4.714f);
  Post(new V(-3,14.2f,-32),new V(-3.26f,22.5f,-31),.349f);
  f.Slab(0,white,-3,19.65f,-32,5.281f,.32f,.47f);
  f.Slab(neon,0xED3919,-3.26f,22.52f,-31,.459f,.42f,.512f);
  int[] paint={0x21406A,0x97372C,0x7C2A26,0x45624E,0xC49848,0x356577,0xC7CDCC};
  for(int i=0;i<8;i++)for(int j=-2;j<=2;j++){
   int levels=1+(i*7+j*5+50)%3;
   for(int k=0;k<levels;k++)
    f.Slab(industrialSheet,paint[(38+j+k*9+i*17)%7],j*2.659f,5.65f+k*2.611f,-21+i*6.42f,2.486f,2.571f,6.094f);
  }
  for(int n=-1;n<=1;n+=2){
   var foot=new V(n*4.71f,4.445f,32.983f);
   Post(foot,foot+V.up*7,.42f);
   Post(foot+V.up*6,foot+V.up*6-V.forward*3.469f,.213f);
   Rod(foot+V.up*7,foot+V.up*6-V.forward*3.469f);
   for(int i=0;i<3;i++)f.Slab(0,0x354854,0,i*2.46f+6.818f,-31.76f,13.981f,.78f,10.611f);
  }
 }
 Keel Shipping(int k,double time){
  int model=(k%8) switch {0=>sloop,1=>cutter,2=>skiff,3=>sloop,4=>passenger,5=>cutter,6=>cargo,_=>skiff};
  // Service routes wrap three kilometres beyond both ends of the world.
  // Every camera samples the same timestamp, independent of who is nearby.
  double q=sloop==model?4.13:cutter==model?6.23:model==skiff?10.68:model==cargo?9.53:14.41;
  int sign=(k*7%5)<2?-1:1;
  double travel=(time*q*sign+k*26000.0/48+26000)%26000;
  if(travel<0)travel+=26000;
  float z=(float)travel-13000;
  float lane=model switch{sloop=>-1394,cutter=>-1532,skiff=>-1327,passenger=>-1743,_=>-1930};
  float phase=z*.00361f+model*.41f;
  float x=lane+sign*19.5f+24.712f*Sin(phase);
  float yaw=Atan(.0892f*Cos(phase))*Rad2Deg+(sign<0?180:0);
  var bob=BobAt(time,x,z,model);
  return new Keel{model=model,point=new V(x,tideHeight+bob.y,z),
   forward=Q.Euler(0,yaw,0)*V.forward,attitude=Q.Euler(bob.x,yaw,bob.z-(model==sloop?5.21f:0)),
   length=waterline[model],beam=beamAtSea[model],speed=(float)q};
 }
 V BobAt(double time,float x,float z,int m){
  float t=(float)(time%32768);
  float roll=m==cargo?.14f:m==passenger?.31f:m==skiff?1:.67f;
  float wind=RRWeather.Wet(weather)?1.325f:1;
  float waveA=x*.074f+z*.032f-.79f*t;
  float waveB=x*.121f-z*.053f-1.077f*t;
  float pitch=Sin(waveB)*1.317f+Sin(waveA)*1.745f;
  return new V(pitch,.265f*Sin(waveA)+.144f*Sin(waveB),2.23f*Cos(waveA)+.931f*Cos(waveB))*(wind*roll);
 }
 void Moor(int id,V at,float azimuth){
  moorings.Add(new Keel{model=id,point=at,attitude=Q.Euler(0,azimuth,0),forward=Q.Euler(0,azimuth,0)*V.forward,
    length=waterline[id],beam=beamAtSea[id],moored=true});
 }
 void DrawSailing(Camera glass){
  if(vessels==null)return;
  V eye=glass.transform.position;
  bool main=glass==cam;
  float max=Min(sight[range],glass.farClipPlane)+56;
  int wakes=0;
  if(main)floating=0;
  double stamp=SceneryTime;
  void Place(Keel v){
   float d=(v.point-eye).sqrMagnitude;
   if(d>max*max)return;
   if(main)floating++;
   if(main&&d<575*575&&wakes<vesselBow.Length&&v.speed>.34f){
    vesselBow[wakes]=new W(v.point.x,v.point.z,v.length*.49f,v.beam*.26f);
    vesselWake[wakes++]=new W(v.forward.x,v.forward.z,v.length*1.864f+v.speed*3.14f,Min(1,v.speed*.095f));
   }
   V center=v.point;
   Q angle=v.attitude;
   if(v.moored){
    var bob=BobAt(stamp,center.x,center.z,v.model);
    center.y+=bob.y*.266f;
    angle*=Q.Euler(bob.x*.336f,0,bob.z*.44f);
   }
   float reach=(quality==0?131:quality==1?279:443)+v.length;
   int lod=d>reach*reach?5:0;
   vessels[v.model+lod].Add(glass,Matrix4x4.TRS(center,angle,V.one));
  }
  if(eye.x<max-1320)for(int i=0;i<48;i++)Place(Shipping(i,stamp));
  foreach(var still in moorings)Place(still);
  foreach(var style in vessels)style.Render(glass);
  if(main){
   Shader.SetGlobalInt("_RRSailing",wakes);
   if(wakes>0){Shader.SetGlobalVectorArray("_RRBow",vesselBow);Shader.SetGlobalVectorArray("_RRWash",vesselWake);}
  }
 }
}
#endif
