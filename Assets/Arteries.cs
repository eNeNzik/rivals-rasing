using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Rivals {
 // Named routes are joined to the actual centreline samples. This avoids
 // kilometre-scale Catmull handles at the end of a short connector ramp.
 int originalWays;
 readonly Dictionary<string,int> namedWays=new Dictionary<string,int>();
 V SnapTo(int id,V hint){
  var path=routes[id].path;
  V best=Flat(path[0]);
  float gap=(best-hint).sqrMagnitude;
  for(int j=1;j<path.Length;j++){
   V p=Flat(path[j]);
   float d=(p-hint).sqrMagnitude;
   if(d<gap){best=p;gap=d;}
  }
  return best;
 }
 static V Tangent(V a,V b,V c,float length){
  float before=(b-a).magnitude,after=(c-b).magnitude;
  if(before<.0001f)return (c-b).normalized*length;
  if(after<.0001f)return (b-a).normalized*length;
  V bisect=((b-a)/before+(c-b)/after).normalized;
  return bisect*Min(length*1.13f,Min(before,after)*1.394f);
 }
 void A(string name,int from,int to,float width,params int[] pairs){
  int n=pairs.Length>>1;
  V[] stations=new V[n];
  for(int i=0;i<n;i++)stations[i]=XZ(pairs[i*2],pairs[i*2+1]);
  stations[0]=SnapTo(from,stations[0]);
  stations[n-1]=SnapTo(to,stations[n-1]);
  var line=new List<V>();
  for(int j=1;j<n;j++){
   V a=stations[j-1],b=stations[j];
   float length=(a-b).magnitude;
   var left=Tangent(stations[Max(j-2,0)],a,b,length);
   var right=Tangent(a,b,stations[Min(j+1,n-1)],length);
   int steps=Max(2,CeilToInt(length/3.41f));
   for(int k=0;k<steps;k++){
    float u=k/(float)steps;
    V p=V.Lerp(a,b,u*u*(3-2*u))+u*(1-u)*((1-u)*left-u*right);
    line.Add(Ground(p));
   }
  }
  line.Add(Ground(stations[n-1]));
  int id=routes.Count;
  AddWay(width,line);
  namedWays.Add(name,id);
  routes[id].title=name;
  routes[id].gravel=width<4.89f;
 }
 void ConnectProvinces(){
  originalWays=routes.Count;
  // Via del Sale connects the fishing ports and orchard country to the alpine passes.
  A("Via del Sale",40,48,7.72f,-561,3035, 160,2920, 812,2650, 1740,2680, 2270,2890, 3120,2960, 4225,2945, 5320,2630, 5890,2640, 6460,2720); // 126
  A("Valnera",7,46,5.87f,834,1120, 1280,1750, 1920,1930, 2080,2200, 1940,2730, 2020,3330, 2350,3840, 2340,4590); // 127
  A("Villanova",40,127,5.42f,403,2210, 790,2050, 978,1770, 1220,1630); // 128
  A("Foresta Bassa",128,126,4.7f,815,2030, 975,2220, 1430,2280, 1510,2385, 1380,2670); // 129
  A("Boathouse Road",40,127,5.36f,-750,4100, 120,4170, 609,3930, 1280,3850, 1650,3930, 2350,3850); // 130
  A("Canale",126,46,5.27f,472,2740, 693,3160, 688,3770, 878,4640); // 131
  A("Vigne Alte",46,40,5.68f,1240,4650, 1450,5735, 1320,6110, 680,6850, -229,7410); // 132
  A("Via delle Fornaci",40,44,6.53f,-820,5860, 120,5770, 610,5610, 1540,5750, 2170,6160, 2970,6265, 3750,6330); // 133
  A("Strada delle Rose",133,40,5.28f,2170,6160, 2280,6830, 2735,7400, 2680,8310, 2530,8950); // 134
  A("Costa Bianca",40,44,5.17f,512,8280, 1180,8010, 1660,7820, 2410,7820, 3200,7440, 3860,7480); // 135
  A("Tramonto",132,135,4.57f,730,6770, 994,6990, 1260,7020, 1470,7240, 1340,7900); // 136
  A("Prato",46,133,4.54f,2080,4650, 2105,5370, 2230,5715, 2490,6230); // 137
  // Crown ridge and the signed high road east to Aurelia.
  A("Colle Alto",44,48,5.74f,3780,7820, 4280,8020, 4770,7860, 4950,7540, 5440,7030, 5570,6890); // 138
  A("Campana",44,48,4.75f,3620,5930, 4180,5690, 4650,5980, 4950,6440, 5400,6470); // 139
  A("Fontana Pass",48,40,6.14f,5490,6540, 6020,6320, 6530,6480, 6960,6980, 7720,7180, 8160,7780, 8340,8950); // 140
  A("Monte Argento",46,140,5.1f,7480,4450, 7800,5020, 7790,5430, 7430,5790, 7460,5970, 7840,5840, 8030,5960, 7810,6190, 7310,6280, 7250,6420, 7450,6520, 7880,6440, 7990,6580, 7790,6940, 7740,7200); // 141
  A("Passo Cielo",140,40,5.24f,6600,6540, 6280,7050, 6450,7310, 6800,7360, 6730,7580, 6660,8280); // 142
  A("Miniera",46,140,4.67f,5970,5220, 5980,5420, 6180,5700, 6640,5680, 6900,5970, 6660,6260, 6490,6460); // 143
  A("Acquaviva",141,40,5.24f,7830,5360, 8590,5600, 9130,5480, 9560,5700, 10120,5760); // 144
  A("Cima Nord",140,40,5.59f,8150,7790, 8770,7570, 9160,7180, 9610,7080, 10050,6990); // 145
  A("Sentiero del Bosco",144,145,4.63f,8940,5510, 8640,6080, 8570,6400, 8890,6700, 9200,7180); // 146
  // Two expressways and four slip roads. The main carriageways cross at different heights.
  A("A7 Tramontana",48,41,8.02f,6410,2090, 7210,2260, 7890,2260, 8250,2260, 8610,2260, 9280,2260, 10210,2010); // 147
  A("Aurelia Parkway",43,46,6.18f,7920,400, 8140,970, 8250,1440, 8250,1930, 8250,2260, 8250,2590, 8250,2980, 8390,3620, 8790,4330); // 148
  A("Iris NW",147,148,5.2f,7980,2260, 8060,2375, 8130,2448, 8250,2522); // 149
  A("Iris NE",148,147,5.2f,8250,2522, 8376,2448, 8454,2376, 8520,2260); // 150
  A("Iris SE",147,148,5.2f,8520,2260, 8454,2144, 8376,2072, 8250,1998); // 151
  A("Iris SW",148,147,5.2f,8250,1998, 8130,2072, 8060,2145, 7980,2260); // 152
  A("Azure Bypass",46,147,5.91f,6850,4640, 6720,3970, 6790,3500, 7170,3010, 7210,2260); // 153
  A("Falco",147,46,5.42f,9300,2260, 9370,2960, 9260,3280, 9000,3530, 9220,4300); // 154
  A("Abbazia",148,41,4.61f,8290,3150, 8660,3030, 9020,3120, 9680,3160, 10080,3140); // 155
  A("Portico",43,147,5.04f,8910,-580, 9060,150, 9160,1140, 8920,1570, 9050,2260); // 156
  A("Olmo",48,148,4.71f,6290,540, 6950,754, 7230,1120, 7740,1220, 8220,1320); // 157
  // Vetra service corridor, airfield, alpine saddle and northwest lakes.
  A("Volante",43,126,5.65f,4290,730, 4020,1290, 4090,1950, 4420,2420, 4420,2900); // 158
  A("Strada delle Cave",43,126,5.74f,5340,320, 5420,780, 5330,1410, 5460,2100, 5320,2630); // 159
  A("Albatros",158,159,5.6f,4020,1290, 4450,1390, 4850,1400, 5340,1410); // 160
  A("Terminal",160,126,5.7f,4490,1390, 4480,1630, 4650,1780, 4900,2060, 4870,2830); // 161
  A("Belmonte",44,46,5.42f,3380,3650, 3970,3680, 4430,3960, 4820,4710, 4810,5500); // 162
  A("Grana",126,162,4.7f,3780,2980, 4000,3280, 4310,3310, 4590,3530, 4440,3940); // 163
  A("Pista della Rocca",44,158,4.68f,3360,1960, 3600,1860, 3790,2010, 4070,1870); // 164
  // Lower valley, coast road and the vineyard terraces.
  A("Costa Blu",42,45,6.03f,-880,-3400, -115,-3210, 470,-3280, 925,-3070, 1660,-3200); // 165
  A("Piantagione",32,47,5.57f,-310,-1710, -364,-2240, -140,-2840, -63,-3670, 210,-4250, 140,-4950); // 166
  A("Foresta Notte",8,165,4.73f,496,-1332, 685,-2000, 1130,-2400, 931,-3080); // 167
  A("Marina Est",42,166,5.45f,-818,-4350, -540,-4380, -212,-4250, 192,-4160); // 168
  A("Poggio",165,47,4.62f,710,-3150, 755,-3940, 1170,-4280, 1180,-4720); // 169
  A("Selva",45,47,5.53f,2010,-3800, 1910,-4110, 1810,-4870); // 170
  A("Viadotto Blu",45,48,7.54f,1610,-3100, 2530,-2760, 3180,-2380, 4020,-2390, 4710,-2610, 5260,-2510); // 171
  A("Gran Fondo",34,171,5.62f,2260,-1110, 2280,-1480, 2530,-1860, 2490,-2750); // 172
  A("Casale",43,171,5.43f,3400,460, 3190,-230, 3270,-991, 3120,-1670, 3260,-2390); // 173
  A("Valle Verde",43,47,6.05f,4870,610, 4490,120, 4260,-520, 4300,-1410, 3860,-2080, 3710,-2880, 4070,-3700, 4270,-4700); // 174
  A("Biancospino",173,174,4.63f,3270,-990, 3550,-880, 3780,-970, 4300,-1045); // 175
  A("Marmora",171,47,5.21f,2820,-2580, 3040,-3230, 2860,-3760, 2980,-4320, 2720,-5180); // 176
  // Quarries and a high desert route on the eastern plateau.
  A("Cantera",43,47,6.02f,6920,80, 6870,-800, 6550,-1200, 6730,-1730, 7160,-2310, 7190,-3070, 6970,-3840, 7060,-4900); // 177
  A("Canyon Drive",43,47,5.5f,8500,-210, 8500,-1050, 8150,-1630, 7900,-1810, 7930,-2450, 8400,-3070, 8290,-3720, 8090,-4650, 8350,-5490); // 178
  A("Pietra Rossa",48,177,5.12f,5590,-1400, 5830,-1700, 6150,-2150, 6620,-2345, 7040,-2220); // 179
  A("Segreto",48,177,4.66f,5430,-3710, 5840,-3880, 6560,-3630, 6940,-3810); // 180
  A("Mistral",177,41,6.63f,7120,-2110, 7650,-2090, 8260,-1980, 8810,-1690, 9480,-1830); // 181
  A("Argilla",178,41,4.73f,8290,-3740, 8610,-4040, 9230,-4020, 9700,-4130); // 182
  A("Nord Scavo",181,41,5.01f,8980,-1700, 9050,-2430, 9300,-2780, 10140,-3000); // 183
  // San Teo and the mountain lake ring. Southern crossing at 5240,-6380.
  A("A5 Sereno",41,48,7.92f,4250,-8070, 4420,-7420, 4690,-7010, 4775,-6620, 4970,-6380, 5090,-6380, 5240,-6380, 5390,-6380, 5520,-6380, 5950,-6410, 6690,-6280); // 184
  A("Galleria",47,41,6.24f,4750,-4550, 4900,-4900, 5140,-5360, 5240,-5870, 5240,-6120, 5240,-6380, 5240,-6640, 5240,-7130, 5560,-7750, 5660,-8480); // 185
  A("Lago NW",184,185,5.1f,5015,-6380, 5050,-6280, 5130,-6200, 5240,-6150); // 186
  A("Lago NE",185,184,5.1f,5240,-6150, 5350,-6200, 5430,-6280, 5470,-6380); // 187
  A("Lago SE",184,185,5.1f,5470,-6380, 5430,-6480, 5350,-6560, 5240,-6610); // 188
  A("Lago SW",185,184,5.1f,5240,-6610, 5130,-6560, 5050,-6480, 5015,-6380); // 189
  A("Campi",42,45,5.52f,-245,-6400, 315,-6310, 728,-6130, 1350,-6160, 2050,-5940, 2710,-5950, 3650,-6220); // 190
  A("Collina",47,123,5.23f,1780,-4780, 1520,-5520, 1410,-6400, 1630,-7240, 1629,-8440); // 191
  A("Mulino",190,41,4.66f,2500,-5960, 2450,-6640, 2950,-7300, 3230,-8190); // 192
  A("Oliveto",42,191,4.62f,40,-7210, 460,-7320, 830,-6960, 1550,-6940); // 193
  A("Falcon Highway",47,41,5.91f,8040,-5450, 8390,-6510, 8100,-7040, 8510,-7770, 8540,-9010); // 194
  A("Tralicci",48,41,5.46f,7200,-6800, 7780,-6920, 8440,-7270, 8960,-7150, 9720,-7280); // 195
  A("Pista Ferro",194,41,4.74f,8380,-6530, 8980,-6600, 9420,-6380); // 196
  A("Erba",48,41,4.72f,6520,-6060, 6130,-7030, 6310,-7870, 6680,-8860); // 197
  A("Dogana",45,184,5.36f,3760,-6450, 4280,-6500, 4800,-6610); // 198
  A("Lanterna",46,44,5.05f,1670,4590, 1880,4930, 2330,5250, 2930,5320); // 199
  A("Sella",48,162,5.26f,5890,4300, 5380,4220, 4920,4010, 4470,4020); // 200
  // Porto Lume, upper marina and the east bank. Existing race IDs stay intact.
  A("Via Fiera",3,2,5.36f,1190,-475, 1190,-252, 1190,0, 1190,231, 1190,465); // 201
  A("Levante",1,10,5.15f,1570,0, 1600,-320, 1620,-452, 1490,-620, 1390,-750); // 202
  A("Canaletto",5,29,5.04f,-180,290, -93,281, 44,293, 175,294); // 203
  A("Mercato",5,6,5.18f,-83,-253, 60,-258, 177,-234); // 204
  A("Isola",1,203,5.06f,12,0, 14,108, 1,219); // 205
  A("Novella",4,5,5.12f,-495,172, -345,153, -216,136); // 206
  A("Filo",4,5,5.21f,-576,-172, -375,-242, -116,-170); // 207
  A("Darsena",0,4,5.04f,-910,337, -800,270, -680,244, -507,284); // 208
  A("Porta Blu",0,4,5.11f,-978,-182, -872,-124, -674,-116, -504,-119); // 209
  A("Arancio",0,7,5.76f,125,870, 101,985, 115,1118, 145,1321); // 210
  A("Diga",14,15,5.25f,-540,1002, -193,1070, 93,1061, 355,1012); // 211
  A("Belvedere",7,9,5.08f,840,1100, 1140,1110, 1230,1240, 1510,1220); // 212
  A("Porta Sud",0,8,5.16f,-654,-590, -561,-881, -639,-1161, -700,-1362); // 213
  A("Corsa",213,36,5.1f,-601,-991, -359,-921, -45,-992); // 214
  A("Ginestra",32,8,4.74f,-1080,-1610, -930,-1630, -807,-1340); // 215
  A("Valle dei Mulini",31,39,5.31f,2770,1310, 2750,910, 2590,700, 2630,286); // 216
  A("Manica",9,216,4.67f,2380,750, 2460,740, 2610,680); // 217
  A("Cartiera",39,31,5.12f,2745,255, 2730,0, 2850,-262); // 218
  A("Ponte Nuovo",12,45,5.1f,1480,-870, 1550,-1180, 1610,-1560, 1340,-1910); // 219
  // Country villages have a loop and a lane back to the main road.
  Hamlet("Vallone",130,1324,3854,1,180);
  Hamlet("Pevere",133,645,5608,-1,144);
  Hamlet("Valbianca",134,2508,7102,1,155);
  Hamlet("Corvara",138,4840,7774,-1,175);
  Hamlet("Castello",144,9361,5588,-1,149);
  Hamlet("San Luca",154,8993,3584,-1,120);
  Hamlet("Pino",166,-208,-2647,1,155);
  Hamlet("Barolo",174,3922,-3396,1,183);
  Hamlet("Montello",176,2868,-3698,-1,133);
  Hamlet("Oasi",178,8295,-2872,1,127);
  Hamlet("Caldera",183,9193,-2688,-1,152);
  Hamlet("Girasole",190,731,-6129,1,149);
  Hamlet("Filari",192,2772,-7067,-1,157);
  Hamlet("Pontile",194,8541,-7917,1,140);
  Hamlet("Lunetta",197,6122,-7158,1,137);
  Hamlet("Ciottoli",200,5169,4121,-1,165);
 }
 readonly struct Village {
  public readonly string label;
  public readonly int trunk,street;
  public readonly V at,forward,right;
  public Village(string name,int road,int first,V point,V dir,V across){
   label=name;trunk=road;street=first;at=point;forward=dir;right=across;
  }
 }
 readonly List<Village> villages=new List<Village>();
 void Hamlet(string name,int main,int x,int z,int sign,int span){
  V p=SnapTo(main,XZ(x,z));
  var path=routes[main].path;
  int at=System.Array.FindIndex(path,o=>(Flat(o)-p).sqrMagnitude<.01f);
  int left=Max(0,at-48),right=Min(path.Length-1,at+48);
  V f=Flat(path[right]-path[left]).normalized,s=V.Cross(V.up,f)*sign;
  V start=SnapTo(main,p-f*span),end=SnapTo(main,p+f*span);
  float depth=122+13*(villages.Count%3);
  V center=p+s*depth;
  int[] Chain(params V[] points){
   int[] data=new int[2*points.Length];
   for(int i=0;i<points.Length;i++){data[2*i]=RoundToInt(points[i].x);data[2*i+1]=RoundToInt(points[i].z);}
   return data;
  }
  int j=routes.Count;
  villages.Add(new Village(name,main,j,Ground(center),f,s));
  A(name,main,main,5.11f,Chain(start,start+s*79,center-f*(span-51),center,center+f*(span-58),end+s*76,end));
  A(name+" centro",main,j,5.06f,Chain(p,center));
 }
}
