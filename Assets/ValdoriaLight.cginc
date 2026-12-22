#ifndef RR_SHARED_LIGHT
#define RR_SHARED_LIGHT
// Linear light calculations inside the legacy gamma player. Keep the UI,
// material swatches and colour pickers in their original sRGB space.
float4 _RRClimate, _RRHorizon, _RRZenith, _RRSkyLight, _RRSolar;
float4 _RRHead, _RRCar, _SunDir;
float _Rain,_Studio,_RRQuality,_PaintProbe;
samplerCUBE _EnvRoad;
sampler2D _RRNoise;
float rrHash(float2 p){
 float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
 q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);
}
float4 rrNoise(float2 p){
 float2 f=frac(p);
 float2 uv=(floor(p)+f*f*(3.0-2.0*f)+.5)/256.0;
 return tex2D(_RRNoise,uv);
}
float rrSq(float a){return a*a;}
float rr5(float a){float aa=a*a;return aa*aa*a;}
float3 rrSquare(float3 a){return a*a;}
float3 rrGamma(float3 a){return sqrt(max(a,0));}
float3 rrSky(float h){
 return lerp(_RRHorizon.rgb,_RRZenith.rgb,1-exp2(-max(0,h)*6.8));
}
float3 rrFog(float3 scene,float3 view,float dist){
 float far=max(0,dist-9.0)*_RRHorizon.a;
 float aerial=1-exp2(-far*(.31+far*1.48));
 float toward=rr5(saturate(-dot(view,_SunDir.xyz)));
 float3 horizon=rrSky(max(-view.y,0)*.42);
 horizon+=_RRSolar.rgb*toward*.113;
 float3 nearAir=lerp(_RRSkyLight.rgb,horizon,.68);
 return lerp(scene,lerp(nearAir,horizon,saturate(far)),saturate(aerial)*(1-_Studio));
}
float3 rrReflection(float3 dir,float roughness){
 float3 sky=lerp(float3(.18,.20,.21)*_RRSkyLight.rgb,rrSky(max(.19,dir.y)),smoothstep(-.06,.08,dir.y));
 float3 result=sky;
 if(_PaintProbe>.5)result=texCUBElod(_EnvRoad,float4(dir,roughness*6)).rgb;
 return result;
}
float3 rrIrradiance(float3 n,float3 l,float s){
 float h=n.y*.5+.5;
 float3 sky=_RRSkyLight.rgb*lerp(.265,.75,h);
 float3 bounce=lerp(float3(.21,.185,.152),float3(.105,.095,.088),h)*(1-_RRClimate.x);
 float3 key=rrSquare(_RRSolar.rgb)*saturate(dot(n,l))*s*.85;
 return rrSquare(sky)+rrSquare(bounce)+key;
}
float4 _RRBore, _RRBounds;
float _RRGrade;
float rrSubgrade(float3 p){
 if(_RRBounds.y<=.01)return 0;
 float2 d=p.xz-_RRBore.xy;
 float s=dot(d,_RRBore.zw);
 float deep=_RRBounds.x+s;
 float wall=abs(dot(d,float2(_RRBore.w,-_RRBore.z)));
 float z=p.y-(_RRBounds.w+s*_RRGrade);
 float portal=smoothstep(-.8,9,min(deep,_RRBounds.y-deep));
 return portal*(1-smoothstep(_RRBounds.z+.13,_RRBounds.z+1.23,wall))*(1-smoothstep(8.7,9.92,z));
}
float3 rrLining(float3 p,float3 n,float3 light,float shade){
 if(shade<.0001)return light;
 float2 d=p.xz-_RRBore.xy;
 float s=dot(d,_RRBore.zw);
 float deep=_RRBounds.x+s;
 float wall=abs(dot(d,float2(_RRBore.w,-_RRBore.z)));
 float y=p.y-(_RRBounds.w+s*_RRGrade);
 float pools=.68+.26*cos(deep*.532);
 float led=exp2(-.074*rrSq(wall-_RRBounds.z*.60))*pools;
 float glow=.112+led*lerp(.17,.38,saturate(.61+.39*n.y))+.048*cos(y*1.83+1);
 return lerp(light,float3(1.03,.903,.781)*glow,shade);
}
// GGX normal distribution, Schlick Fresnel and the Smith masking term.
// Bounded for the display-referred render target used by the existing HUD.
float3 rrSpec(float3 n,float3 v,float3 l,float rough,float3 baseF){
 float3 h=normalize(l+v);
 float nl=saturate(dot(n,l)),nv=max(saturate(dot(n,v)),.06);
 float nh=saturate(dot(n,h)),vh=saturate(dot(v,h));
 float a2=max(rough*rough*rough*rough,.0008);
 float d=a2/(3.141593*rrSq(nh*nh*(a2-1)+1));
 float k=rrSq(rough+1)*.125;
 float g=.25/((nv*(1-k)+k)*(nl*(1-k)+k));
 return min(18.0,d*g)*(baseF+(1-baseF)*rr5(1-vh))*nl;
}
UNITY_DECLARE_TEX2D_NOSAMPLER(_RRStreets);
UNITY_DECLARE_TEX2D(_RRTrafficLight);
float4 _RRCover;
float4 _RRStreetOrigin;
float3 rrPavementLight(float3 p,float3 n){
 float fade=saturate(_RRClimate.x+.49*_RRClimate.y+.25*_Rain+.48*_RRClimate.w);
 if(fade<.01||_Studio>.5)return 0;
 float2 coord=(p.xz-_RRStreetOrigin.xy)*_RRStreetOrigin.z;
 float2 limit=abs(coord-.5);
 float edge=1-smoothstep(.344,.487,max(limit.x,limit.y));
 if(edge<.001)return 0;
 float4 watt=UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_RRStreets,_RRTrafficLight,coord,0);
 float3 lamp=watt.r*float3(1.45,.85,.345)+watt.g*float3(.66,.81,1.15);
 float h=watt.b*510-p.y;
 float reach=smoothstep(-2.5,1.67,h)*(1-smoothstep(12,25,h));
 return fade*lamp*edge*reach*saturate(.51+.49*n.y);
}
int _RRHotCount;
float4 _RRHot[4];
float3 rrNearLight(float3 p,float3 n){
 float3 outLight=0;
 UNITY_BRANCH if(_RRHotCount>0&&_Studio<.1){
  [loop]for(int k=0;k<_RRHotCount;k++){
   float4 spot=_RRHot[k];
   float3 gap=spot.xyz-p;
   float d=dot(gap,gap);
   bool fire=spot.w<0;
   if(d>(fire?34:7))continue;
   float power=abs(spot.w)*saturate(.56+.58*dot(gap,n)*rsqrt(.07+d));
   float fall=exp2(-d*(fire?.194:1.61));
   float3 hue=fire?float3(1.53,.514,.089):float3(.05,.39,1.73);
   outLight+=hue*(fall*power)*(.79+.31*_Rain+.23*_RRClimate.x);
  }
 }
 return outLight;
}
float4 _RRBeamTint, _RRBeamPair;
float3 rrOtherLights(float3 world,float3 normal){
 if(_RRCover.z<=0)return 0;
 float2 coord=(world.xz-_RRCover.xy)*_RRCover.z;
 float2 pad=abs(coord-.5);
 float edge=1-smoothstep(.386,.489,max(pad.x,pad.y));
 if(edge<=0)return 0;
 float4 spot=UNITY_SAMPLE_TEX2D_LOD(_RRTrafficLight,coord,0);
 float lampY=(spot.a-.5)*112+_RRCover.w;
 float dy=world.y-lampY;
 float cutoff=(1-smoothstep(1.26,3.07,abs(dy)))*(1-smoothstep(.441,1.06,dy));
 return spot.rgb*(edge*cutoff*(.48+.477*saturate(normal.y)));
}
float3 rrHeadlights(float3 world,float3 normal){
 if(_Studio>.1||(_RRCar.y+_Rain+_RRClimate.w+_RRCover.z)<.0001)return 0;
 float3 other=rrOtherLights(world,normal);
 float2 delta=world.xz-_RRHead.xy;
 float lengthwise=dot(delta,_RRHead.zw);
 float signedSide=dot(delta,float2(_RRHead.w,-_RRHead.z));
 float side=abs(signedSide);
 float range=max(.1,lengthwise);
 float dh=world.y-_RRCar.x-.68-_RRBeamTint.w*range;
 float fall=saturate(1-side/(range*.42+1.24))*smoothstep(1.68,3.7,lengthwise)*
  (1-smoothstep(22,67,range));
 float gate=smoothstep(-.71,.71,signedSide);
 float2 strength=_RRBeamPair.xy*(1-smoothstep(_RRBeamPair.zw-1.7,_RRBeamPair.zw,lengthwise));
 fall*=lerp(strength.y,strength.x,gate);
 fall*=1-smoothstep(.089,2.24+range*.068,abs(dh+.036*range));
 float facing=saturate(dot(-normal.xz,_RRHead.zw)+normal.y*.54);
 float beams=.31+.69*(1-smoothstep(.06,1.54+range*.151,abs(side-.76-range*.099)));
 beams*=1.24+.28*_RRClimate.x;
 return other+_RRBeamTint.rgb*fall*beams*(.44+facing*.85)*saturate(_RRCar.y+_Rain*.33+_RRClimate.w*.52);
}
float3 rrTone(float3 c){
 float3 shoulder=max(c-.76,0.0);
 return min(.76,c)+shoulder/(1.0+shoulder*3.57);
}
#endif
