Shader "Valdoria/Paint" {
 Properties { _RoadTex("Asphalt",2D)="white"{} _StoneTex("Shoulder",2D)="white"{} _ConcreteTex("Walk",2D)="white"{} _Foliage("Foliage",Float)=0 _Finish("Coat",Float)=0 _Hit("Deformation",Vector)=(0,0,0,0)  _Damage("Wear",Float)=0  _MainTex("Texture",2D)="white"{} _Scale("Scale",Float)=0  _Color ("Base",Color)=(1,1,1,1) _Gloss("Gloss",Float)=0 _Glow("Glow",Float)=0 }
 SubShader { Tags {"RenderType"="Opaque"}
 Pass {
 Tags {"LightMode"="ForwardBase"}
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fwdbase nolightmap nodynlightmap novertexlight
 #pragma multi_compile_fog
 #pragma target 3.0
 #pragma multi_compile_local _ RR_PAVEMENT
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 samplerCUBE _EnvRoad;float _PaintProbe;
 float _Rain,_Studio,_Finish,_Foliage;
 float4 _Hit;
 float hash21(float2 p){float3 q=frac(p.xyx*float3(.1031,.1030,.0973));q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
 float4 _Color; sampler2D _MainTex;float _Scale;
 float _Gloss,_Glow,_Damage;
 struct v2f {float4 pos:SV_POSITION; float3 norm:TEXCOORD0; float3 world:TEXCOORD1; UNITY_FOG_COORDS(2) SHADOW_COORDS(3) float4 uv:TEXCOORD4;float3 local:TEXCOORD5;
 #if defined(RR_PAVEMENT)
 float4 lanes:TEXCOORD6;
 #endif
 fixed4 tint:COLOR;};
 v2f vert(appdata_full v){
 v2f o;o.tint=v.color;o.uv=v.texcoord;o.local=v.vertex.xyz;o.pos=UnityObjectToClipPos(v.vertex);o.norm=UnityObjectToWorldNormal(v.normal);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
 #if defined(RR_PAVEMENT)
 o.lanes=v.texcoord1;
 #endif
 UNITY_TRANSFER_FOG(o,o.pos); TRANSFER_SHADOW(o);return o;}
 #if defined(RR_PAVEMENT)
 sampler2D _RoadTex,_StoneTex,_ConcreteTex;
 float paintedBand(float x,float width){
  float pixel=clamp(fwidth(x)*.54,.009,.49);
  return (1-smoothstep(width-pixel,width+pixel,abs(x)))*saturate(width/pixel*2);
 }
 #endif
 fixed4 frag(v2f i):SV_Target{
 float3 n=normalize(i.norm),v=normalize(_WorldSpaceCameraPos-i.world),l=normalize(_WorldSpaceLightPos0.xyz);
 float3 r=reflect(-v,n);
 float s=SHADOW_ATTENUATION(i);
 float3 lightFactor=float3(.39,.45,.54)+max(0,n.y)*.16+_LightColor0.rgb*saturate(dot(n,l))*s*.68;float3 base=i.tint.rgb*_Color.rgb*lightFactor;
 float f=pow(1-saturate(dot(n,v)),3);
 float band=smoothstep(.38,.4,r.y)*(1-smoothstep(.48,.5,r.y));
 float3 tint=lerp(float3(.13,.16,.2),float3(.61,.81,1),smoothstep(-.18,.13,r.y));
 if(_Scale!=0){float2 uv=abs(n.y)>.56?i.world.xz:(abs(n.x)>abs(n.z)?i.world.zy:i.world.xy); if(_Scale<0)uv=i.uv.xy;else uv*=_Scale;if(_Scale==0.02)uv+=_Time.x*float2(.13,.4);base*=tex2D(_MainTex,uv).rgb*1.32;}
 if(_Gloss>0){
  float3 skyCol=lerp(float3(.72,.84,.93),float3(.1,.26,.5),saturate(r.y));
  float3 groundCol=lerp(float3(.04,.063,.076),float3(.23,.27,.2),r.y+.8);
  float3 env=lerp(groundCol,skyCol,smoothstep(.01,.085,r.y));
  float rail=1-smoothstep(.012,.034,abs(abs(r.x+.12*r.z)-.65));
  float overhead=1-smoothstep(.024,.064,abs(frac(r.z*3.2)-.5));
  float3 studio=lerp(float3(.013,.026,.052),float3(.2,.26,.32),smoothstep(.01,.06,r.y));
  studio+=float3(.66,.81,.98)*(overhead*.6+rail*.78)*smoothstep(.15,.38,r.y);
  env=lerp(env,studio,_Studio);
  float edge=pow(1-saturate(dot(n,v)),3);
  if(_Finish>0&&_PaintProbe>.5){
    float3 scene=texCUBE(_EnvRoad,r).rgb;
    env=lerp(env,scene,.82);
  }
  if(_Finish==2)base=lerp(base,env,.36+.47*edge);
  else base+=env*(.165+.52*edge)*_Gloss;
  base+=_Gloss*(pow(saturate(dot(l,r)),105)*s*.91+band*.13);
  if(_Finish==1){
   float metallic=hash21(floor(i.local.xz*1550+i.local.y*1333));
   float peak=pow(saturate(dot(l,r)),230)*s;
   float facing=saturate(dot(n,v));
   float3 lacquer=pow(max(.001,_Color.rgb),1.45)*(.31+.72*saturate(dot(n,l))*s+.15*max(0,n.y));
   lacquer*=.972+.056*metallic;
   lacquer+=pow(max(.001,env),1.35)*(.18+.53*edge+.11*(1-facing));
   lacquer+=peak*(.74+.26*metallic)+pow(saturate(dot(l,r)),18)*.15*_Color.rgb;
   base=lerp(base,lacquer,.88);
  }
 }
 if(_Scale<0){
  float puddle=saturate(.55+sin(i.world.x*.48)*.27+sin(i.world.z*.71)*.21+sin(i.world.x*2+i.world.z)*.08);
  base=lerp(base,base*.53+float3(.33,.42,.54)*(.14+f)*puddle,_Rain);
 }
 if(_Foliage==2){
  float bark=hash21(floor(float2(i.world.x*4+i.world.z*4,i.world.y*17)));
  base*=lerp(.22,1.12,smoothstep(.13,.21,bark));
 }else if(_Foliage==1){
  float2 leaf=i.world.xz*float2(5,6)+i.world.y*float2(2,7);
  float pat=hash21(floor(leaf));
  float rim=1-abs(dot(n,v));clip(pat-.24*smoothstep(.55,.97,rim));
  base*=.71+pat*.49+smoothstep(-.4,.6,n.y)*.25;
 }else if(_Foliage>2.5)base*=1.22;
 if(_Scale==.055){
 float shore=1-smoothstep(-1145,-1120,i.world.x+sin(i.world.z*.064)*6);
 float3 sand=float3(.96,.78,.51)*(.58+max(0,dot(n,l))*s*.5)*(.83+.18*hash21(floor(i.world.xz*49)));
 sand*=.55+.45*smoothstep(-.38,.47,i.world.y);
 sand*=1+.046*sin(i.world.z*7+i.world.x*1.11+sin(i.world.x*.8)*2)+.028*sin(i.world.z*14+i.world.x*2.11);
 sand=lerp(sand,float3(.038,.37,.39),smoothstep(.55,3.25,-i.world.y));
 sand+=.099*pow(saturate(sin(i.world.z*4+_Time.y+1.6*sin(i.world.x*3))+.76*cos(i.world.x*3-_Time.y*.74+i.world.z*.27+sin(i.world.z*.79))),5)*smoothstep(.53,.78,-i.world.y);
 base=lerp(base,sand,shore);
 float foam=sin(i.world.z*.22+_Time.y)+.4*sin(i.world.z*1.3)+sin(_Time.y*1.7);
 base=lerp(base,float3(.91,.94,.99),shore*.56*(1-smoothstep(.01,.088,abs(i.world.y+.52+foam*.055))));
 base=lerp(base,float3(.83,.9,.96)*(.57+.45*s),smoothstep(209,260,i.world.y)*saturate(n.y));
 }
 if(_Scale==.055)base*=.91+.14*sin(i.world.x*.06+i.world.z*.04)+.082*cos(i.world.z*.117);
 
 #if defined(RR_PAVEMENT)
 // The asphalt, curb and sidewalk share one mesh and the same depth everywhere.
 float2 ground=i.world.xz;
 float verge=i.uv.x,town=saturate(i.uv.y),drive=i.uv.z;
 float apron=1-smoothstep(-.055,.055,drive);
 float aa=clamp(fwidth(verge)*.55,.012,.32);
 float width=lerp(1.30,4.9,town);
 float road=1-smoothstep(-aa,aa,verge);
 float street=max(apron,1-smoothstep(width-aa,width+aa,verge));
 float3 asphalt=tex2D(_RoadTex,ground*.079).rgb*float3(.357,.378,.424);
 float3 slab=tex2D(_ConcreteTex,ground*.27).rgb*float3(.91,.91,.86);
 float3 gravel=tex2D(_StoneTex,ground*.063).rgb*float3(.77,.73,.63);
 float2 seams=abs(frac(ground*.5+.5)-.5);
 float grout=paintedBand(min(seams.x,seams.y),.006);
 slab*=1-.14*grout;
 float3 shoulder=lerp(gravel,slab,town);
 float curb=paintedBand(verge-.123,.119)*town;
 shoulder=lerp(shoulder,float3(.79,.80,.75),curb);
 shoulder=lerp(shoulder,slab*.83,apron);
 float lateral=i.lanes.x,station=i.lanes.y,lanewidth=i.lanes.z;
 float junction=smoothstep(.01,1.25,i.uv.w);
 float major=step(6.99,lanewidth);
 float dash=1-smoothstep(.17,.2,abs(frac(station/12)-.5));
 float centerline=lerp(paintedBand(lateral,.085)*dash,paintedBand(abs(lateral)-.145,.068),major)*junction;
 float separator=paintedBand(abs(lateral)-lanewidth*.5,.078)*dash*major*junction;
 float outside=paintedBand(verge+.42,.083)*(1-apron);
 float puddles=saturate(.55+.27*sin(ground.x*.48)+.21*cos(ground.y*.71)+.08*sin(ground.x*2+ground.y*3));
 asphalt=lerp(asphalt,asphalt*.53+float3(.14,.21,.32)*(.14+f)*puddles,_Rain);
 asphalt=lerp(asphalt,lerp(float3(.98,.88,.63),float3(1,.72,.32),major),centerline);
 asphalt=lerp(asphalt,float3(.96,.96,.92),max(separator,outside));
 base=lerp(base,lightFactor*lerp(shoulder,asphalt,road),street);
 #endif
 base=lerp(base,_Color.rgb,_Glow);
 if(_Damage>0 && _Gloss>0){
 float3 p=i.local;float t=p.x*.9+p.z*1.13;
 float grit=hash21(floor(float2(t*9+p.y*6,p.y*183+t*24+sin(p.z*17)*2)));
 float scratch=smoothstep(.996-.038*_Damage,1,grit)*step(p.y,1.19);
 float3 local=mul(unity_WorldToObject,float4(i.world,1)).xyz;
 float nearHit=saturate(1.28-length(local-_Hit.xyz)*.66);
 float scrape=step(.86,hash21(floor(float2((p.x+p.z)*17,p.y*193+t*32))))*nearHit;
 base=lerp(base,float3(.54,.54,.51),saturate(scratch*.52*nearHit+scrape*_Damage*1.54));base*=1-.21*_Damage-nearHit*.32;
 if(_Finish==2&&_Damage>.32){
  float2 uv=float2(p.x+.31*p.z,p.y+.2*p.z);
  float a=atan2(uv.y-.9,uv.x-.21);
  float crack=abs(sin(a*11+.23*sin(uv.x*117)+sin(uv.y*28)));
  base+=float3(.35,.42,.47)*(1-smoothstep(.01,.082,crack))*_Damage;
 }
 }
 fixed4 col=fixed4(base*(.75+.25*s),1);
 float dist=length(_WorldSpaceCameraPos-i.world);col.rgb=lerp(col.rgb,unity_FogColor.rgb, saturate(1-exp(-pow(max(0,dist-30)*unity_FogParams.x*.85,2))));return col;}
 ENDCG
 }
 Pass {
 Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
 ZWrite On ZTest LEqual Cull Off
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment ps
 #pragma multi_compile_shadowcaster
 #include "UnityCG.cginc"
 struct shadowData { V2F_SHADOW_CASTER; };
 shadowData vs(appdata_base v){shadowData o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o;}
 float4 ps(shadowData i):SV_Target{SHADOW_CASTER_FRAGMENT(i)}
 ENDCG
 }
 }
 Fallback "Diffuse"
}




