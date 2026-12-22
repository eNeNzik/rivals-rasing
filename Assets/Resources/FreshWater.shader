Shader "Valdoria/Headwaters" {
 SubShader {
  Tags { "RenderType"="Transparent" "Queue"="Transparent-20" }
  Blend SrcAlpha OneMinusSrcAlpha
  ZWrite Off Cull Off
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #pragma multi_compile_fwdbase nolightmap nodynlightmap novertexlight
   #include "UnityCG.cginc"
   #include "AutoLight.cginc"
   #include "../ValdoriaLight.cginc"
   struct v2f {
    float4 pos:SV_POSITION;
    float3 w:TEXCOORD0;
    float3 n:TEXCOORD1;
    float4 flow:TEXCOORD2;
    SHADOW_COORDS(3)
   };
   v2f vert(appdata_full v){
    v2f o;
    float3 p=v.vertex.xyz;
    float t=fmod(_Time.y,8192);
    float h=.037*sin(p.x*.73+p.z*.426-t*1.84)+.021*cos(p.z*.357+t*1.25);
    p.y+=h*saturate(v.texcoord.z*1.2)*(.9+v.texcoord.w*4+_Rain);
    o.pos=UnityObjectToClipPos(float4(p,1));
    o.w=p;o.flow=v.texcoord;o.n=v.normal;
    TRANSFER_SHADOW(o);return o;
   }
   // Two overlapping periods hide the reset when current bends around a bank.
   float4 drift(float2 p,float2 vel,float t,float phase){
    float s=frac(t+phase);
    float2 u=(p-vel*s*3.81);
    float4 a=rrNoise(u*float2(.67,1.3));
    float4 b=rrNoise((u.yx+float2(-t*1.83,t*.67))*float2(1.16,3.23)+a.gb);
    return (a*.63+b*.37)*(1-abs(2*s-1));
   }
   float4 frag(v2f i):SV_Target{
    float3 eye=_WorldSpaceCameraPos-i.w;
    float dist=length(eye);
    float3 v=eye/max(dist,.001);
    float2 uv=i.w.xz;
    float t=_Time.y,drop=i.flow.w;
    float2 vel=i.flow.xy;
    float deep=i.flow.z;
    float stream=saturate(length(vel)*1.76);
    float2 wind=float2(.182,.15)*(.5+_Rain);
    float4 eddy=drift(uv,vel+wind,t*.261,0)+drift(uv,vel+wind,t*.261,.5);
    float2 swell=sin(uv*float2(.54,.716)+float2(.85,-.63)*t+eddy.rb)*.027;
    float2 change=(eddy.xy-.5)*(.394+.21*_Rain+drop*.59)+swell;
    if(_RRQuality>.6){
     float2 rip=(uv*float2(6.4,9.16)+float2(.076,-.61)*t);
     change+=(rrNoise(rip).ra-.5)*(.118+.235*_Rain)*(1-smoothstep(23,175,dist));
    }
    change*=lerp(1,.27,smoothstep(150,510,dist));
    float3 n=normalize(i.n+float3(change.x,0,change.y));
    float3 r=reflect(-v,n);
    float edge=rr5(1-saturate(dot(v,n)));
    float shadow=SHADOW_ATTENUATION(i);
    float3 clarity=lerp(float3(.157,.472,.447),float3(.071,.268,.32),smoothstep(.58,4.8,deep));
    float glacier=smoothstep(174,320,i.w.y);
    clarity*=lerp(float3(.91,.9,.79),float3(.84,1.13,1.21),glacier);
    float3 hemi=rrGamma(rrIrradiance(n,_SunDir.xyz,shadow));
    float3 sky=rrReflection(r,.12+.16*_Rain);
    float foam=(.98-smoothstep(-.14,.74,deep+.32*eddy.y))*stream*.39+drop*.83;
    foam*=smoothstep(.18,.69,eddy.a*.66+eddy.g*.34);
    foam+=smoothstep(.68,.83,eddy.b)*(.055+.23*stream+.67*drop);
    float3 water=lerp(clarity*hemi,sky,saturate(.156+edge*.773+change.x*.169));
    float glint=pow(saturate(dot(r,_SunDir.xyz)),420-173*_Rain)*shadow;
    water+=glint*_RRSolar.rgb*1.7;
    water=lerp(water,hemi*float3(.92,.985,.986),saturate(foam));
    water+=rrHeadlights(i.w,n)*.157;
    float alpha=(.18+.74*smoothstep(.06,2.42,deep)+.44*edge+.71*foam+.6*glint)*smoothstep(-.11,.2,deep);
    alpha*=smoothstep(-1240,-1200,i.w.x);
    return float4(rrFog(rrTone(water),v,dist),saturate(alpha));
   }
   ENDCG
  }
 }
}
