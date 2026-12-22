using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Rivals {
 // IDs are also save bits. Append future courses after the last one.
 const int LegacyEvents=6;
 const int EventCount=42;
 const long EventMask=(1L<<EventCount)-1;
 static long Bit(int id)=>1L<<id;
 static long ReadProgress(int low,int high)=>((uint)low|((long)high<<32))&EventMask;
 enum Discipline{Sprint,Lap,Trial,Tour}
 readonly struct Leg {
  public readonly int way;
  public readonly float start,end;
  public int sign=>start<end?1:-1;
  public float length=>Abs(end-start);
  public Leg(int id,float from,float to){way=id;start=from;end=to;}
 }
 class Meet {
  public readonly string name;
  public readonly int route,laps,purse;
  public readonly long need;
  public readonly float seconds;
  public readonly Discipline type;
  public readonly Leg[] legs;
  public V[] path;
  public float[] distance,width,pace;
  public int[] nodes;
  public int gates,gatesPerLap;
  public float Length=>distance[distance.Length-1];
  public int Gate(int k)=>nodes!=null?nodes[k]:RoundToInt((path.Length-1)*k/(float)gates);
  public int Lap(int next)=>Clamp((next-1)/Max(gatesPerLap,1)+1,1,laps);
  public Meet(string n,int r,int requirements,int prize,float deadline=0){
   name=n;route=r;need=requirements;seconds=deadline;purse=prize;laps=1;
   type=r==0?Discipline.Lap:deadline>0?Discipline.Trial:Discipline.Sprint;
  }
  public Meet(string n,long req,int prize,Discipline mode,int target,params Leg[] course){
   name=n;need=req;purse=prize;type=mode;legs=course;route=course[0].way;
   seconds=type==Discipline.Trial?target:0;laps=type==Discipline.Lap?target:1;
  }
  public int NodeAt(float metres){
   int a=System.Array.BinarySearch(distance,metres);
   return Clamp(a<0?~a:a,1,path.Length-1);
  }
  public float WidthAt(float metres)=>width[NodeAt(metres)];
  public float CornerSpeed(float metres){
   if(pace==null)return 120;
   int j=NodeAt(metres);
   return Lerp(pace[j-1],pace[j],InverseLerp(distance[j-1],distance[j],metres));
  }
 }
 readonly Meet[] meets={
  new Meet("Porto Lume",0,0,2400),
  new Meet("Costa Verde",7,1,2950),
  new Meet("Valle",5,1,3500,82),
  new Meet("Marina",3,2,4050),
  new Meet("Alta Via",9,4,4600,174),
  new Meet("Tramonto",8,8|16,5150),
 // A leg uses absolute metres from the first vertex of its numbered road.
 // Opposite travel uses decreasing metres. Endpoints are inside the road,
 // leaving extra pavement well past each stripe for the cooldown.
  // 06
  new Meet("Golfo Azzurro",Bit(0),2900,Discipline.Sprint,0,
   new Leg(255,220.00f,2771.72f)),
  // 07
  new Meet("Via del Sale",Bit(1),4000,Discipline.Trial,249,
   new Leg(126,292.00f,6899.75f)),
  // 08
  new Meet("San Carlo",Bit(7),6900,Discipline.Lap,2,
   new Leg(158,1610.00f,575.11f), new Leg(160,0.00f,1322.41f), new Leg(159,1229.31f,2484.97f), new Leg(126,6030.39f,5089.01f), new Leg(158,2317.75f,1610.00f)),
  // 09
  new Meet("Valnera",Bit(6),3600,Discipline.Trial,154,
   new Leg(127,190.00f,4110.13f)),
  // 10
  new Meet("Canale",Bit(9),3800,Discipline.Sprint,0,
   new Leg(130,110.00f,1585.39f), new Leg(131,1188.37f,2033.79f), new Leg(46,1797.12f,1290.00f)),
  // 11
  new Meet("Valbianca",Bit(10),5900,Discipline.Lap,1,
   new Leg(133,2640.00f,3087.67f), new Leg(134,0.00f,1677.18f), new Leg(135,2433.57f,0.00f), new Leg(40,7790.16f,6637.16f), new Leg(132,3543.01f,1078.18f), new Leg(133,2236.94f,2640.00f)),
  // 12
  new Meet("Sentiero Alto",Bit(8),3700,Discipline.Trial,132,
   new Leg(139,108.00f,2098.59f)),
  // 13
  new Meet("Capo di Luna",Bit(10),4600,Discipline.Sprint,0,
   new Leg(260,165.00f,5872.46f)),
  // 14
  new Meet("Gran Nord",Bit(11)|Bit(13)|Bit(2)|Bit(1),11200,Discipline.Tour,0,
   new Leg(133,250.00f,4680.72f), new Leg(44,5560.86f,8275.56f), new Leg(40,11233.77f,16228.56f), new Leg(140,4639.63f,0.00f), new Leg(48,1656.17f,1150.00f)),
  // 15
  new Meet("Passo Sella",Bit(8),4850,Discipline.Sprint,0,
   new Leg(162,242.00f,1394.83f), new Leg(200,1439.63f,0.00f), new Leg(48,4073.26f,5420.00f)),
  // 16
  new Meet("Tramontana",Bit(3)|Bit(4),3700,Discipline.Sprint,0,
   new Leg(147,185.00f,3536.91f)),
  // 17
  new Meet("Anello Iris",Bit(16),5200,Discipline.Lap,3,
   new Leg(149,169.00f,382.62f), new Leg(150,0.00f,386.40f), new Leg(151,0.00f,386.40f), new Leg(152,0.00f,382.62f), new Leg(149,0.00f,169.00f)),
  // 18
  new Meet("Abbazia",Bit(16),5350,Discipline.Lap,1,
   new Leg(154,1730.00f,900.23f), new Leg(155,1091.68f,0.00f), new Leg(148,2807.00f,2172.14f), new Leg(150,0.00f,386.40f), new Leg(147,2040.92f,2821.02f), new Leg(154,0.00f,1730.00f)),
  // 19
  new Meet("Monte Argento",Bit(17),6200,Discipline.Trial,202,
   new Leg(141,4858.49f,228.00f)),
  // 20
  new Meet("Passo Cielo",Bit(19),5600,Discipline.Sprint,0,
   new Leg(142,2049.13f,0.00f), new Leg(140,1266.16f,3850.00f)),
  // 21
  new Meet("Castello",Bit(18),6300,Discipline.Lap,1,
   new Leg(145,624.00f,1240.56f), new Leg(146,1986.04f,0.00f), new Leg(144,1180.75f,2370.33f), new Leg(40,20274.89f,19042.61f), new Leg(145,2132.88f,624.00f)),
  // 22
  new Meet("Aurelia",Bit(20)|Bit(21),11600,Discipline.Tour,0,
   new Leg(40,14460.00f,21673.59f), new Leg(46,11167.00f,8177.26f), new Leg(153,0.00f,2618.12f), new Leg(147,729.48f,0.00f), new Leg(48,6421.91f,4464.00f)),
  // 23
  new Meet("Riva del Sole",Bit(0),2950,Discipline.Sprint,0,
   new Leg(262,188.00f,2405.75f), new Leg(264,0.00f,2069.09f)),
  // 24
  new Meet("Pino",Bit(2),3200,Discipline.Trial,127,
   new Leg(166,159.00f,3203.45f)),
  // 25
  new Meet("Marina Est",Bit(23)|Bit(24),6250,Discipline.Lap,2,
   new Leg(165,270.00f,798.69f), new Leg(166,1565.86f,2583.09f), new Leg(168,1055.92f,0.00f), new Leg(42,5310.39f,6264.28f), new Leg(165,0.00f,270.00f)),
  // 26
  new Meet("Foresta Notte",Bit(24),4300,Discipline.Sprint,0,
   new Leg(167,137.00f,2046.07f), new Leg(165,1892.63f,1661.61f), new Leg(169,0.00f,1631.23f)),
  // 27
  new Meet("Viadotto Blu",Bit(5),3250,Discipline.Trial,140,
   new Leg(171,162.00f,3680.40f)),
  // 28
  new Meet("Marmora",Bit(27),3900,Discipline.Sprint,0,
   new Leg(176,127.00f,2341.16f), new Leg(45,3864.72f,4920.00f)),
  // 29
  new Meet("Dune di Tiglio",Bit(25),5100,Discipline.Sprint,0,
   new Leg(265,247.00f,6086.21f)),
  // 30
  new Meet("Oliveto",Bit(29),5700,Discipline.Lap,1,
   new Leg(190,1510.00f,1829.07f), new Leg(191,1338.13f,2147.33f), new Leg(193,1704.05f,0.00f), new Leg(42,2293.97f,3164.97f), new Leg(190,0.00f,1510.00f)),
  // 31
  new Meet("Mulino",Bit(28),4050,Discipline.Trial,120,
   new Leg(192,120.00f,2385.07f)),
  // 32
  new Meet("Galleria",Bit(31),4800,Discipline.Trial,139,
   new Leg(185,3780.81f,195.00f)),
  // 33
  new Meet("Sereno",Bit(30)|Bit(32),7600,Discipline.Lap,1,
   new Leg(184,2870.00f,2374.97f), new Leg(188,0.00f,343.76f), new Leg(185,2092.22f,4010.81f), new Leg(41,18109.59f,16015.30f), new Leg(48,18446.90f,15303.95f), new Leg(184,3802.02f,2870.00f)),
  // 34
  new Meet("Pietra Rossa",Bit(27),4850,Discipline.Sprint,0,
   new Leg(48,9335.00f,10056.57f), new Leg(179,0.00f,1901.94f), new Leg(177,2615.01f,4065.00f)),
  // 35
  new Meet("Caldera",Bit(34),5100,Discipline.Sprint,0,
   new Leg(178,242.00f,5762.60f)),
  // 36
  new Meet("Oasi",Bit(35),6200,Discipline.Lap,1,
   new Leg(181,1305.00f,1998.91f), new Leg(183,0.00f,2131.91f), new Leg(41,7903.74f,9155.62f), new Leg(182,1651.75f,0.00f), new Leg(178,4031.03f,2159.75f), new Leg(181,792.37f,1305.00f)),
  // 37
  new Meet("Pontile",Bit(35),4900,Discipline.Trial,122,
   new Leg(194,197.00f,3647.92f)),
  // 38
  new Meet("Spina Dorsale",Bit(12)|Bit(15)|Bit(2),12600,Discipline.Tour,0,
   new Leg(48,274.00f,18197.92f)),
  // 39
  new Meet("Levante",Bit(36)|Bit(37),15800,Discipline.Tour,0,
   new Leg(41,490.00f,21666.04f)),
  // 40
  new Meet("Due Mari",Bit(26)|Bit(33),12300,Discipline.Tour,0,
   new Leg(47,10176.31f,0.00f), new Leg(42,4307.34f,1219.00f)),
  // 41
  new Meet("Valdoria",Bit(14)|Bit(22)|Bit(38)|Bit(39)|Bit(40),22200,Discipline.Tour,0,
   new Leg(40,1625.00f,4383.40f), new Leg(46,0.00f,6383.83f), new Leg(48,2714.42f,13083.03f), new Leg(47,6780.49f,10218.31f)),
 };
 void ConfigureCourses(){
  foreach(var m in meets){
   if(m.legs==null){
    m.path=routes[m.route].path;
    if(m.route==3){m.path=(V[])m.path.Clone();System.Array.Reverse(m.path);}
    m.width=new float[m.path.Length];System.Array.Fill(m.width,routes[m.route].width);
   }else TraceCourse(m);
   m.distance=new float[m.path.Length];
   for(int i=1;i<m.path.Length;i++)m.distance[i]=m.distance[i-1]+V.Distance(m.path[i],m.path[i-1]);
   if(m.legs!=null)CourseGates(m);
   else m.gates=m.gatesPerLap=m.route==0?25:Max(7,CeilToInt(m.Length/175));
  }
 }
 // A continuous, tangent-matched racing line. Ease through real road
 // intersections and stay on the correct deck of an interchange.
 void TraceCourse(Meet m){
  var pts=new List<V>();
  var widths=new List<float>();
  var course=m.legs;
  var approach=new float[course.Length+1];
  for(int i=1;i<course.Length;i++){
   Leg a=course[i-1],b=course[i];
   Route near=routes[a.way],far=routes[b.way];
   V u=StreetAt(near,a.end,a.sign,out var f,out _);
   V v=StreetAt(far,b.start,b.sign,out var g,out _);
   if(Flat(u-v).sqrMagnitude>.05f||RRGrade.Split(a.way,b.way))throw new System.Exception("Disconnected route "+m.name);
   float turn=V.Angle(f,g);
   approach[i]=Clamp(Min(near.width,far.width)*2.69f,11.38f,18.7f)*Lerp(1,.88f,InverseLerp(100,125,turn));
  }
  void Add(V p,V f,float width){
   if(pts.Count>0&&Flat(pts[pts.Count-1]-p).sqrMagnitude<.0144f)return;
   pts.Add(DrivenPoint(p,f));widths.Add(width);
  }
  for(int i=0;i<course.Length;i++){
   Leg l=course[i];var lane=routes[l.way];
   float from=l.start+l.sign*approach[i],to=l.end-l.sign*approach[i+1];
   float run=(to-from)*l.sign;
   if(run<20||Min(from,to)<-.05f||Max(from,to)>Extent(lane)+.1f)throw new System.Exception("Invalid course leg "+m.name);
   int steps=CeilToInt(run/3.18f);
   for(int j=0;j<=steps;j++){
    V a=StreetAt(lane,Lerp(from,to,(float)j/steps),l.sign,out var f,out _);
    Add(a,f,lane.width);
   }
   if(i+1==course.Length)continue;
   Leg next=course[i+1];var after=routes[next.way];
   float depth=approach[i+1];
   V a0=StreetAt(lane,to,l.sign,out var u,out _);
   V a3=StreetAt(after,next.start+next.sign*depth,next.sign,out var v,out _);
   V a1=a0+u*(depth*.615f),a2=a3-v*(depth*.615f);
   for(int j=1;j<16;j++){
    float t=j/16f,s=1-t;
    V p=s*s*s*a0+3*t*s*s*a1+3*t*t*s*a2+t*t*t*a3;
    V f=(a1-a0)*(s*s)+(a2-a1)*(2*s*t)+(a3-a2)*(t*t);
    Add(p,f,Lerp(lane.width,after.width,t));
   }
  }
  int stride=pts.Count-1;
  if(m.type==Discipline.Lap){
   if(V.Distance(pts[0],pts[stride])>.01f)throw new System.Exception("Circuit open "+m.name);
   for(int n=1;n<m.laps;n++)for(int i=1;i<=stride;i++){pts.Add(pts[i]);widths.Add(widths[i]);}
  }
  m.path=pts.ToArray();m.width=widths.ToArray();
 }
 void CourseGates(Meet m){
  int last=m.path.Length-1,stride=last/m.laps;
  var speed=m.pace=new float[last+1];
  // The maximum approach speed is governed by the tighter inside line.
  // Brake early, independently of the car's current speed or difficulty.
  for(int i=0;i<=last;i++){
   V p=m.path[i];int lo=i,hi=i;
   while(lo>0&&m.distance[i]-m.distance[lo]<5.8f)lo--;
   while(hi<last&&m.distance[hi]-m.distance[i]<5.8f)hi++;
   float curvature=V.Angle(Flat(p-m.path[lo]),Flat(m.path[hi]-p))*Deg2Rad*2/Max(.1f,m.distance[hi]-m.distance[lo]);
   float radius=Max(4,1/Max(.0005f,curvature)-2.5f);
   speed[i]=Min(118,Min(radius*1.155f,Sqrt((LooseRoad(p)?7.4f:13.2f)*radius)));
  }
  for(int i=last-1;i>=0;i--){
   float s=speed[i+1];
   speed[i]=Min(speed[i],Sqrt(s*s+25*(m.distance[i+1]-m.distance[i])));
  }
  for(int i=1;i<=last;i++){
   float s=speed[i-1];
   speed[i]=Min(speed[i],Sqrt(s*s+19*(m.distance[i]-m.distance[i-1])));
  }
  // Extra rings after significant turns make the route legible. Never
  // issue a turn from inside the grid, or two rings inside one car length.
  List<int> gates=new List<int>{0};
  float lap=m.distance[stride],interval=m.type==Discipline.Tour?194:157;
  float Turn(int j)=>V.Angle(Flat(m.path[j]-m.path[Max(0,j-1)]),Flat(m.path[Min(j+1,stride)]-m.path[j]));
  for(int i=1;i<stride;i++){
   float s=m.distance[i],gap=s-m.distance[gates[gates.Count-1]];
   if(s<110||gap<58||s>lap-60)continue;
   bool turn=Turn(i)>3.5f&&Turn(i-1)<=3.5f;
   if(turn&&s<lap-104){
    int aim=m.NodeAt(s+37);
    gates.Add(aim);i=aim;
   }else if(gap>=interval)gates.Add(i);
  }
  gates.Add(stride);m.gatesPerLap=gates.Count-1;
  for(int n=1;n<m.laps;n++)for(int j=1;j<=m.gatesPerLap;j++)gates.Add(gates[j]+stride*n);
  m.nodes=gates.ToArray();m.gates=m.nodes.Length-1;
 }
}
