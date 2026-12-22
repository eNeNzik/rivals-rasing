Shader "Valdoria/Breakers" {
 Properties{_MainTex("Capillary ripple",2D)="gray"{}}
 SubShader{
  Tags {"Queue"="Transparent-20" "RenderType"="Transparent"}
  Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
  Pass{
   Tags {"LightMode"="ForwardBase"}
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #pragma multi_compile_fwdbase nolightmap nodynlightmap novertexlight
   #include "UnityCG.cginc"
   #include "AutoLight.cginc"
   #include "../ValdoriaLight.cginc"
   sampler2D _MainTex,_RRTide;
   float4x4 _RRSeaVP;
   float _RRSeaShine,_RRFoamTime;
   int _RRSailing;
   float4 _RRBow[12],_RRWash[12];
   struct Out{
    float4 pos:SV_POSITION;
    float3 w:TEXCOORD0;
    float distance:TEXCOORD1;
    float2 slope:TEXCOORD2;
    SHADOW_COORDS(3)
   };
   float rrWave(inout float2 slope,float2 pos,float2 k,float phase,float amplitude){
    float a=dot(pos,k)-phase;
    float s=sin(a),c=cos(a);
    slope+=amplitude*c*k*(1+.38*s);
    return amplitude*(s+.19*s*s-.092);
   }
   Out vert(appdata_base v){
    Out o;
    float3 p=v.vertex.xyz;
    float t=_RRFoamTime;
    float d=v.texcoord.x;
    float2 slope=0;
    float height=0;
    float tide=smoothstep(7,90,d);
    float storm=_Rain*.38+_RRClimate.w*.11;
    height+=rrWave(slope,p.xz,float2(.462,.046),1.58*t,.095+.081*storm);
    height+=rrWave(slope,p.xz,float2(.166,-.109),1.067*t,(.113+.13*storm)*saturate(d*.086));
    height+=rrWave(slope,p.xz,float2(.074,.032),.79*t,tide*(.268+.17*storm));
    height+=rrWave(slope,p.xz,float2(.121,-.053),1.077*t,tide*.162);
    height+=rrWave(slope,p.xz,float2(.762,.276),2.146*t,.027);
    p.y+=height*lerp(1,.23,smoothstep(128,478,d));
    o.pos=UnityObjectToClipPos(float4(p,1));o.w=p;o.distance=d;o.slope=slope;
    TRANSFER_SHADOW(o);return o;
   }
   float wash(float2 p,float waves){
    float foam=0;
    [loop] for(int j=0;j<_RRSailing;j++){
     float4 bow=_RRBow[j],trail=_RRWash[j];
     float2 v=p-bow.xy;
     float back=-dot(v,trail.xy)+bow.z;
     float side=abs(dot(v,float2(trail.y,-trail.x)));
     float fall=1-smoothstep(bow.z,trail.z,back);
     float width=back*.214+bow.w;
     float cone=smoothstep(-.4,bow.z*.89,back);
     float flare=side-width-waves*(1+back*.019);
     float stripe=exp2(-abs(flare)/(1.42+abs(back)*.016));
     float churn=(1-smoothstep(max(.03,width*.36),max(.05,width*1.09),max(.1,side)))*.47;
     float crest=cos(abs(side-width)*2.7+back*.153+waves*4.27-_RRFoamTime*3);
     foam=max(foam,(stripe+churn*(.9+crest*.36))*fall*cone*trail.w);
    }
    return saturate(foam);
   }
   float4 frag(Out i):SV_Target{
    float2 p=i.w.xz;
    float t=_RRFoamTime,d=i.distance;
    float3 ray=_WorldSpaceCameraPos-i.w;
    float dist=length(ray);
    float3 v=ray/max(dist,.012);
    float nearWeight=1-smoothstep(11,223,dist);
    float exposure=SHADOW_ATTENUATION(i);
    float4 ripple=rrNoise(p*.631+float2(-.666,.362)*t);
    float4 eddy=rrNoise(p*.218+float2(-.194,-.106)*t);
    float2 uv=p*float2(.078,.034);
    float2 w=tex2D(_MainTex,uv-float2(t*.044,t*.012)+ripple.rg*.028).rg;
    float2 b=tex2D(_MainTex,uv.yx*1.81+float2(.016,-.023)*t).gr;
    float2 grain=w+b-1;
    float2 slope=i.slope+(grain*.146+(ripple.ba-.5)*.037+(.5-eddy.gr)*.033)*(.58+.55*nearWeight+.32*_Rain);
    if(_RRQuality>.5){
     float2 st=(p*float2(.348,.173)+float2(t*.031,-t*.043));
     slope+=(tex2D(_MainTex,st+grain*.017).gr-.5)*(.132+.097*_Rain)*nearWeight;
    }
    float2 motion=p*float2(.92,.364)-t*float2(1.062,.626);
    slope+=(rrNoise(motion*float2(1.81,2.83)+eddy.xy).rg-.5)*(.106+.038*_Rain)*nearWeight;
    float3 n=normalize(float3(-slope.x,1,-slope.y));
    float3 r=reflect(-v,n);
    float facing=saturate(dot(n,v));
    float edge=rr5(1-facing);
    float3 reflectLight=rrSky(max(.021,r.y));
    if(_RRSeaShine>.002&&_RRQuality>1.5){
     float4 at=mul(_RRSeaVP,float4(i.w,1));
     float2 uv=at.xy/max(.05,at.w)*.5+.5;
     uv+=slope*float2(.054,.132)*(.57+nearWeight*.38);
     float blend=saturate((.498-max(abs(uv.x-.5),abs(uv.y-.5)))*13);
     float3 captured=tex2Dlod(_RRTide,float4(uv,0,1.22+.65*_Rain-nearWeight*.688)).rgb;
     reflectLight=lerp(reflectLight,captured,_RRSeaShine*blend*(1-smoothstep(330,952,dist)));
    }
    float shallow=1-smoothstep(.35,26,d+eddy.g*2.168);
    float3 color=lerp(float3(.021,.207,.295),float3(.103,.635,.594),shallow);
    float clarity=1-smoothstep(9,113,d);
    color=lerp(float3(.016,.138,.207),color,.34+clarity*.66);
    color*=.86+.15*ripple.b+.17*eddy.a;
    float3 light=rrGamma(rrIrradiance(n,_SunDir.xyz,exposure));
    color*=light;
    float shore=d+.79*sin(t*1.4+p.y*.134)+grain.y*1.42+.33*sin(1.72*p.y);
    float4 swell=rrNoise(p*float2(.038,.067)+float2(.041,-.016)*t);
    float wave=shore*(.755+.114*swell.y)+t*1.58+(swell.z-.5)*3.21+.713*sin(t*.535+p.y*.245);
    float crest=saturate(.5+.5*cos(wave));
    float streak=rr5(crest);
    float backwash=1-smoothstep(.026,1.56,abs(shore-1.06));
    float swirls=rrNoise(p*float2(3.56,2.87)+eddy.rg-float2(t*.61,0)).a;
    float bubbles=smoothstep(.33,.716,(ripple.y*.49+eddy.x*.238+swirls*.327));
    float breakZone=smoothstep(.278,.712,.477*swell.g+.391*eddy.r+.197*swirls);
    float foam=saturate(backwash*1.68+streak*exp2(-abs(d)*.091)*1.42*(.16+breakZone));
    foam+=max(0,foam*.231)*smoothstep(.53,.712,swirls)*saturate(1-grain.r);
    foam*=.51+.47*bubbles;
    if(_RRQuality>.5&&dist<490&&d>15)foam=max(foam,wash(p,grain.r+.67*ripple.g-.24)*(.53+.52*bubbles));
    float fresnel=saturate(.078+edge*.752+.148*rrSq(1-facing));
    color=lerp(color,reflectLight,fresnel);
    float glint=pow(saturate(dot(_SunDir.xyz,r)),512-_Rain*231)*exposure;
    color+=_RRSolar.rgb*glint*1.941;
    float3 sparkle=rrHeadlights(i.w,n)*.34+rrPavementLight(i.w,n)*.674;
    color+=sparkle;
    color=lerp(color,float3(.961,.991,.988)*light,saturate(foam));
    float opacity=smoothstep(-1.477,3.044,shore)*.43+smoothstep(1.88,24,d)*.639+foam*.877+glint+edge*.189;
    float horizon=max(smoothstep(.674,.938,dist/_ProjectionParams.z),smoothstep(332,1219,dist)*(1-smoothstep(.0001,.014,abs(v.y))));
    float3 sea=lerp(rrFog(rrTone(color),v,dist),_RRHorizon.rgb,horizon);
    return float4(sea,saturate(opacity));
   }
   ENDCG
  }
 }
}
