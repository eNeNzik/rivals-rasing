Shader "Valdoria/Woodland"{
 Properties{
  _MainTex("Spray atlas",2D)="white"{}
  _Trunk("Bark",2D)="white"{}
  _Species("Species",Float)=0
  _Band("Detail",Float)=0
 }
 SubShader{
  Tags{"Queue"="AlphaTest" "RenderType"="TransparentCutout"}
  Cull Off
  CGINCLUDE
  #include "UnityCG.cginc"
  #include "../ValdoriaLight.cginc"
  sampler2D _MainTex,_Trunk;
  float4 _RRTreeRange;
  float _Species,_Band;
  struct branch {float4 vertex:POSITION;float3 normal:NORMAL;float3 uv:TEXCOORD0;float4 col:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
  float3 sway(branch v,float3 root){
   float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
   float h=max(0,p.y-root.y);
   float w=dot(root.xz,float2(.0933,.1241));
   float a=_Time.y*1.83+w;
   float wind=sin(a)*.64+.45*sin(a*.59+4.7);
   float ripple=sin(4.52*_Time.y+w*5+dot(v.vertex.xyz,float3(24,20,32)));
   float live=(_Species>=14?1.64:1)*(.78+1.14*_Rain);
   float strength=saturate(v.vertex.y+.068);
   float motion=frac(v.uv.z)*strength;
   p.xz+=float2(.78,.412)*wind*(h*.0135+strength*.038)*live;
   p.yz+=float2(-.34,.91)*(motion*live*(ripple*.031+wind*.072));
   return p;
  }
  float2 confidence(float3 root){
   float d=distance(_WorldSpaceCameraPos,root);
   float near=_Species>=14?_RRTreeRange.w*.31:_Species>=12?_RRTreeRange.x*.58:_RRTreeRange.x;
   float far=_Species>=12?min(_RRTreeRange.y,_RRTreeRange.w):_RRTreeRange.y;
   float end=_Species>=14?_RRTreeRange.w:_Species>=12?_RRTreeRange.w*2.23:_RRTreeRange.z;
   float fade=1-smoothstep(end*.795,end,d);
   float f=smoothstep(.861,1.139,d/near),g=smoothstep(.892,1.108,d/far);
   if(_Band==0)return float2(0,min(fade,1-f));
   if(_Band==1)return float2(1-f,min(fade,_Species>=14?1:1-g));
   return float2(1-g,fade);
  }
  float dither(float2 pos){
   return frac(52.982*frac(dot(floor(pos),float2(.06711056,.00583715))));
  }
  void leafClip(float2 visibility,float2 pixel,float alpha,float lod){
   float s=dither(pixel);
   clip(min(s-visibility.x,visibility.y-s));
   clip(alpha-(lod>1.5?.346:.4));
  }
  ENDCG
  Pass{
   Tags{"LightMode"="ForwardBase"}
   CGPROGRAM
   #pragma target 3.5
   #pragma multi_compile_instancing
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #pragma vertex vs
   #pragma fragment ps
   #include "AutoLight.cginc"
   struct bridge{
    float4 pos:SV_POSITION;
    float3 world:TEXCOORD0;
    float3 uv:TEXCOORD1;
    float3 normal:TEXCOORD2;
    float4 dye:COLOR;
    float2 fade:TEXCOORD3;
    SHADOW_COORDS(4)
   };
   bridge vs(branch v){
    UNITY_SETUP_INSTANCE_ID(v);
    bridge o;
    float3 root=unity_ObjectToWorld._m03_m13_m23;
    float3 p=sway(v,root);
    o.pos=UnityWorldToClipPos(p);o.world=p;
    o.uv=v.uv;o.normal=UnityObjectToWorldNormal(v.normal);
    float mutation=rrHash(floor(root.xz*8));
    float3 tint=lerp(float3(.814,.89,.84),float3(1.167,1.064,.908),mutation);
    if(_Species==2)tint=lerp(tint,1,.71);
    if(_Species==4)tint*=float3(.89,.929,1);
    if(_Species==11)tint*=float3(.96,.88,.81);
    if(_Species>=14)tint=lerp(float3(.847,.858,.725),float3(1.08,1,.98),mutation);
    float h=saturate(v.vertex.y);
    float occlusion=lerp(_Species>=14?.711:.622,1.14,sqrt(h));
    o.dye=float4(v.col.rgb*tint*occlusion,v.col.a);
    o.fade=confidence(root);
    TRANSFER_SHADOW(o);
    return o;
   }
   float4 ps(bridge i):SV_Target{
    bool bark=i.uv.z<.5;
    float4 sprig=tex2D(_MainTex,i.uv.xy);
    leafClip(i.fade,i.pos.xy,bark?1:sprig.a,_Band);
    float3 albedo;
    if(bark){
     float3 pattern=tex2D(_Trunk,i.uv.xy).rgb;
     albedo=i.dye.rgb*(.473+pattern*2.05);
     if(_Species==4){
      float4 marks=rrNoise(i.world.yx*float2(13,2)+i.world.zz*float2(2,1));
      albedo=lerp(albedo,i.dye.rgb*1.28,.62)*(1-.72*smoothstep(.705,.79,marks.r));
     }
    }else{
     albedo=i.dye.rgb*sprig.rgb*(_Band>1.5?1:1.33);
    }
    float3 n=normalize(i.normal);
    float3 v=_WorldSpaceCameraPos-i.world;
    float dist=max(.001,length(v));v/=dist;
    float3 l=normalize(_SunDir.xyz);
    float s=SHADOW_ATTENUATION(i);
    float3 flux=rrIrradiance(n,l,s);
    if(!bark){
     float transmitted=rr5(saturate(dot(-v,l)));
     float rim=(.082+.292*transmitted)*saturate(1-dot(n,l)*.48);
     flux+=rrSquare(_RRSolar.rgb)*rim*s*float3(1.12,1,.65);
    }
    if(dist<102){
     float3 beam=rrHeadlights(i.world,n);
     flux+=rrSquare(beam)*1.59+rrNearLight(i.world,n)+rrPavementLight(i.world,n);
    }
    if(_Species>=14)flux+=.183*rrSquare(_RRSkyLight.rgb);
    float3 color=albedo*rrGamma(flux)*(1-.174*_Rain);
    if(_Species>=14&&_Species<17){
     float field=smoothstep(19,_RRTreeRange.w,dist);
     color=lerp(color,rrGamma(rrIrradiance(float3(0,1,0),l,s))*float3(.403,.49,.251),.46*field);
    }
    return float4(rrFog(rrTone(color),v,dist),1);
   }
   ENDCG
  }
  Pass{
   Name "ShadowCaster"
   Tags{"LightMode"="ShadowCaster"}
   ZWrite On ZTest LEqual Cull Off
   CGPROGRAM
   #pragma target 3.5
   #pragma multi_compile_instancing
   #pragma multi_compile_shadowcaster
   #pragma vertex vs
   #pragma fragment ps
   struct bridge{V2F_SHADOW_CASTER;float3 uv:TEXCOORD2;float2 fade:TEXCOORD3;};
   bridge vs(branch v){
    UNITY_SETUP_INSTANCE_ID(v);
    bridge o;
    float3 root=unity_ObjectToWorld._m03_m13_m23;
    float3 p=sway(v,root);
    v.vertex=mul(unity_WorldToObject,float4(p,1));
    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    o.uv=v.uv;o.fade=confidence(root);
    return o;
   }
   float4 ps(bridge i):SV_Target{
    float a=tex2D(_MainTex,i.uv.xy).a;
    leafClip(i.fade,i.pos.xy,i.uv.z<.5?1:a,_Band);
    SHADOW_CASTER_FRAGMENT(i)
   }
   ENDCG
  }
 }
}
