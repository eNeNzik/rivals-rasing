// One runway, three crossovers, a concrete ramp and the public access lane.
// All markings live on the terrain triangles that support the wheels.
float rrRectangle(float2 d,float2 halfSize){
 float2 range=abs(d)-halfSize;
 return max(range.x,range.y);
}
float rrDigits(float2 uv,float pattern){
 float2 segments=abs(uv);
 float cap=band(segments.x,.79);
 float center=band(segments.x-.737,.148);
 float top=cap*band(uv.y-.85,.114);
 float waist=cap*band(uv.y,.116);
 float bottom=cap*band(uv.y+.85,.114);
 float left=center*step(uv.x,0),right=center*step(0,uv.x);
 float upper=band(uv.y-.425,.441);
 float lower=band(uv.y+.425,.441);
 if(pattern<.5)return saturate(top+bottom+center*band(uv.y,.88));
 if(pattern<3)return saturate(top+bottom+waist+left*lower+right*upper);
 if(pattern<8)return saturate(top+right*band(uv.y,.885));
 return saturate(top+waist+bottom+left*upper+right*band(uv.y,.89));
}
void rrApron(float2 p,float2 grain,float rain,inout float3 albedo,inout float reflectivity,inout float rough,inout float water){
 float2 d=p-float2(4775,970);
 float2 a=abs(d);
 float fromGate=abs(a.x-420);
 float crossway=min(a.x,fromGate);
 float concrete=rrRectangle(p-float2(4758,1094),float2(360,55));
 float leads=rrRectangle(p-float2(4490,1269),float2(6.35,125));
 float walk=rrRectangle(p-float2(4730,1156),float2(324,26));
 float apron=min(concrete,walk);
 float turnoff=rrRectangle(float2(crossway,d.y-35),float2(7.2,41));
 float taxi=rrRectangle(d-float2(0,70),float2(427.2,7.2));
 float strip=rrRectangle(d,float2(475,16.25));
 float edge=min(min(min(strip,turnoff),taxi),min(leads,apron));
 float aa=clamp(fwidth(edge)*.6,.018,.394);
 float cover=1-smoothstep(-aa,aa,edge+(grain.g-.5)*.38);
 [branch] if(cover>.001){
  float3 soil=tex2D(_RoadTex,p*.182).rgb;
  float3 pavement=soil*float3(.801,.884,.976)*(.847+.19*grain.y+.079*grain.x);
  float2 seam=abs(frac(p/5+.5)-.5);
  float crack=band(min(seam.x,seam.y),.0051);
  float3 ramp=lerp(soil,tex2D(_Walk,p*.203).rgb,.68);
  ramp*=.927+.067*rrHash(floor(p/5))-.243*crack;
  pavement=lerp(pavement,ramp,1-smoothstep(-aa,aa,apron));
  float2 grid=abs(frac((p-float2(4495,1088))/40+.5)-.5);
  float taxiInk=max(band(crossway,.113)*band(d.y-35,35),band(d.y-70,.117)*band(d.x,420));
  taxiInk=max(taxiInk,band(grid.x,.003)*band(p.y-1091,24)*step(.1,grid.y));
  taxiInk=max(taxiInk,band(grid.y,.003)*band(p.y-1088,9)*band(grid.x,.255));
  taxiInk=max(taxiInk,band(abs(p.x-4490)-5.77,.102)*band(p.y-1284,115));
  float white=0;
  if(strip<.17){
   float key=475-a.x;
   float threshold=band(a.y-8,6)*band(frac(a.y/2)-.5,.356)*band(key-18,13);
   threshold=max(threshold,band(key-4,.47));
   float number=step(d.x,0);
   float2 coord=float2(d.y*sign(d.x)*.41,(key-50)/6.78);
   float a0=rrDigits(coord+float2(1.3,0),number>.5?0:2);
   float b0=rrDigits(coord-float2(1.3,0),number>.5?9:7);
   float dash=band(frac(d.x/32+.5)-.5,.276)*band(d.y,.29)*step(65,key);
   float marks=band(a.y-7.16,1.981)*band(key-124,14);
   float paired=band(abs(a.y-7.418)-.933,.521)*band(abs(key-108)-33,8);
   white=saturate(threshold+marks+paired+dash+a0+b0+band(a.y-15.53,.237));
   // Pairs of uneven rubber streaks in both landing zones.
   float scrape=exp2(-rrSq((a.y-2.85)*.516))*smoothstep(56,141,key)*(1-smoothstep(160,292,key));
   float streak=rrNoise(d*float2(.047,4.9)+.06*grain).g;
   pavement*=1-scrape*(.326+.42*streak);
   taxiInk*=1-smoothstep(0,8,-strip);
  }
  float pigment=saturate(.771+.22*grain.x+.32*(soil.g-.32));
  pavement=lerp(pavement,float3(.99,.695,.17),pigment*taxiInk);
  pavement=lerp(pavement,float3(.945,.952,.936),white*pigment);
  float wet=rain*(.42+.55*smoothstep(.413,.672,dot(grain,float2(.589,.411))));
  albedo=lerp(albedo,pavement*(1-rain*.223-wet*.134),cover);
  water=lerp(water,wet,cover);
  reflectivity=lerp(reflectivity,.116+wet*.81,cover);
  rough=lerp(rough,lerp(.67,.078,wet),cover);
 }
}
