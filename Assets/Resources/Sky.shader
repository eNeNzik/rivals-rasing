Shader "Valdoria/Sky" {
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
  Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   #include "../ValdoriaLight.cginc"
   struct v2f {float4 pos:SV_POSITION;float3 ray:TEXCOORD0;};
   v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.ray=v.vertex.xyz;return o;}
   float2 turn(float2 p){return float2(.8*p.x-.6*p.y,.6*p.x+.8*p.y);}
   float clouds(float2 p){
    float4 source=rrNoise(p);
    float v=.51*source.g;
    p=turn(p)*2.04+source.bb*.23;
    v+=rrNoise(p).r*.25;
    p=turn(p)*2.23;
    v+=rrNoise(p).b*.136;
    p=turn(p)*2.15;
    v+=rrNoise(p).g*.068;
    if(_RRQuality>.5)v+=rrNoise(turn(p)*2.09).a*.036;
    return v;
   }
   float4 frag(v2f i):SV_Target{
    float3 d=normalize(i.ray);
    float h=saturate(d.y);
    float day=1-_RRClimate.x,low=_RRClimate.y,wet=_RRClimate.z,overcast=max(wet,_RRClimate.w*.83);
    float a=saturate(dot(d,_SunDir.xyz));
    float edge=1-a;
    float sun=smoothstep(.99992,.999984,a);
    float3 tint=rrSky(h);
    float skyRay=pow(a,6);
    tint+=_RRSolar.rgb*(.12*skyRay+.14*pow(a,32)+.26*pow(a,280));
    tint+=float3(.22,.057,.013)*low*exp2(-15*h)*pow(a,3);
    float2 plane=d.xz/(max(.016,h)+.115)+_WorldSpaceCameraPos.xz*.00057;
    float2 wind=_Time.y*float2(.0074,.0024);
    float2 p=plane*1.52+wind+float2(16.47,23.6);
    float density=clouds(p);
    float selfShade=clouds(p+_SunDir.xz*.208-.086);
    float coverage=smoothstep(.492-.246*overcast,.637-.268*overcast,density);
    coverage*=smoothstep(.007,.145,h);
    float vapour=rrNoise(plane*float2(4.2,15.6)-wind*.59).g;
    tint=lerp(tint,_RRHorizon.rgb,.15*smoothstep(.37,.91,vapour)*smoothstep(.03,.28,h)*day);
    float3 cool=lerp(_RRHorizon.rgb*.76,_RRZenith.rgb*1.30,.27);
    float3 lit=lerp(float3(1,.981,.95),float3(1,.658,.43),low);
    lit=lerp(lit,float3(.184,.214,.29),_RRClimate.x);
    float3 grey=lerp(float3(.766,.806,.845),float3(.757,.651,.589),low);
    lit=lerp(lit,lerp(grey,float3(.131,.159,.225),_RRClimate.x),overcast);
    float height=saturate(.56+(density-selfShade)*3.14+(h-.3)*.39+(.58-density)*1.67);
    float3 cloudColor=lerp(cool,lit,height);
    cloudColor+=.21*_RRSolar.rgb*pow(a,7)*(1-smoothstep(.54,.72,density));
    float3 glare=day*float3(1,.92,.74)*(sun*1.45+min(.9,.0012/(edge+.0005)));
    if(_RRClimate.x>.005){
     float2 stars=d.xz/(h+.142)*260.0;
     float spark=rrHash(floor(stars));
     float scale=rrHash(floor(stars)+4.37);
     float dotSize=(1-smoothstep(.015,.215+.1*scale,length(frac(stars)-.5)))*smoothstep(.996,.9996,spark);
     tint+=(1-overcast)*_RRClimate.x*dotSize*smoothstep(.07,.53,h)*float3(.71,.78,1);
     glare+=float3(.78,.86,1)*_RRClimate.x*(sun+.2*pow(a,650));
    }
    float3 result=lerp(tint+glare*(1-overcast),cloudColor,coverage);
    return float4(lerp(_RRHorizon.rgb,result,smoothstep(-.03,.057,d.y)*(1-_RRClimate.w*.73)),1);
   }
   ENDCG
  }
 }
}
