Shader "Valdoria/Paint" {
 Properties {
  _Color("Base",Color)=(1,1,1,1)
  _MainTex("Texture",2D)="white"{}
  _Scale("Scale",Float)=0
  _Foliage("Foliage",Float)=0
  _Finish("Coat",Float)=0
  _Gloss("Gloss",Float)=0
  _Glow("Emission",Float)=0
  _Hit("Contact",Vector)=(0,0,0,0)
  _Damage("Wear",Float)=0
  _Dirt("Road dust",Float)=0
  _Lamp("Brake",Float)=0
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  Pass {
   Tags {"LightMode"="ForwardBase"}
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fwdbase nolightmap nodynlightmap novertexlight
   #pragma target 3.5
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   #include "AutoLight.cginc"
   #include "../ValdoriaLight.cginc"
   float4 _Hit,_Color;
   float _Gloss,_Damage,_Scale,_Glow,_Foliage,_Finish,_Dirt,_Lamp;
   sampler2D _MainTex;
   struct v2f {
    float4 pos:SV_POSITION;
    float3 norm:TEXCOORD0;
    float3 world:TEXCOORD1;
    float3 local:TEXCOORD2;
    float2 uv:TEXCOORD3;
    SHADOW_COORDS(4)
    fixed4 tint:COLOR;
   };
   v2f vert(appdata_full v){
    UNITY_SETUP_INSTANCE_ID(v);
    v2f o;o.tint=v.color;o.uv=v.texcoord.xy;o.local=v.vertex.xyz;
    o.norm=UnityObjectToWorldNormal(v.normal);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    if(_Foliage>2.5){
     float w=sin(dot(o.world.xz,float2(.82,.17))+_Time.y*2);
     o.world.xz+=float2(.048,.017)*w*saturate(v.texcoord.y);
     v.vertex=mul(unity_WorldToObject,float4(o.world,1));
    }
    o.pos=UnityObjectToClipPos(v.vertex);TRANSFER_SHADOW(o);return o;
   }
   float3 studioBoxes(float3 r,float rgh){
    // Ceiling softboxes. The workshop cubemap supplies the room and railings.
    float2 ceiling=r.xz/max(.015,r.y);
    float width=.105+rgh*.145;
    float strip=1-smoothstep(width,width+.022+rgh*.12,abs(abs(ceiling.x)-.68));
    strip*=1-smoothstep(.8,1.01,abs(ceiling.y));
    float window=smoothstep(.21,.23,r.y)*(1-smoothstep(.55,.58,r.y))*
     (1-smoothstep(.58,.6,abs(r.z)));
    return float3(.88,.93,1)*(strip*.73*step(.01,r.y)+window*.37);
   }
   float4 frag(v2f i):SV_Target{
    float3 n=normalize(i.norm);
    float3 l=normalize(_SunDir.xyz);
    float3 view=_WorldSpaceCameraPos-i.world;
    float dist=length(view);
    float3 v=view/max(.001,dist);
    float indoor=rrSubgrade(i.world);
    float s=SHADOW_ATTENUATION(i)*(1-indoor);
    float3 c=i.tint.rgb*_Color.rgb;
    float2 uv=abs(n.y)>.59?i.world.xz:(abs(n.x)>abs(n.z)?i.world.zy:i.world.xy);
    if(_Scale!=0){
     float2 mapped=_Scale<0?i.uv:uv*_Scale;
     float3 tex=tex2D(_MainTex,mapped).rgb;
     c*=tex*(_Scale<0?1:1.335);
     if(_Finish==5){
      float3 p=i.world;
      float rock=rrNoise(p.xz*.144+p.y*.09).r;
      float alpine=smoothstep(4190,6100,p.z)*smoothstep(2370,4790,p.x);
      float cold=smoothstep(181,309-52*alpine,p.y);
      c=lerp(c,c.ggg*float3(.863,.979,1.133),cold*.94);
      float snow=smoothstep(310,373,p.y+alpine*52+rock*32)*smoothstep(.32,.83,n.y+rock*.32);
      c=lerp(c,float3(.82,.887,.98)*(.93+rock*.09),snow);
     }
    }
    if(_Foliage==2){
     float bark=rrHash(floor(float2(i.world.x*4+i.world.z*4,i.world.y*17)));
     c*=lerp(.22,1.12,smoothstep(.13,.21,bark));
    }else if(_Foliage==1){
     float2 leaf=i.world.xz*float2(5,6)+i.world.y*float2(2,7);
     float pat=rrHash(floor(leaf));
     c*=.69+pat*.38+smoothstep(-.4,.6,n.y)*.24;
    }else if(_Foliage>2.5)c*=1.07;
    float3 light=rrLining(i.world,n,rrIrradiance(n,l,s),indoor)+rrPavementLight(i.world,n)+rrNearLight(i.world,n);
    float3 head=rrHeadlights(i.world,n);
    light+=rrSquare(head)*1.34;
    float3 color=rrSquare(c)*light;
    float3 p=i.local;
    if(_Gloss>.001){
     float coat=(_Finish==1);
     float glass=(_Finish==2);
     float metal=(_Finish==3);
     float rubber=(_Finish==4);
     float rough=lerp(.69,.13,saturate(_Gloss));
     float2 panelUV=abs(n.y)>.6?p.xz:(abs(p.x)>abs(p.z)*.53?p.zy:p.xy);
     float3 flake=1;
     if(coat>.5&&_RRQuality>.5&&dist<22){
      float2 q=panelUV*float2(1050,1207);
      float grain=tex2D(_RRNoise,q/256).b;
      flake=1+(grain-.5)*.12;
      if(_Rain>0){
       float2 dropsUV=panelUV*41+abs(n.y)*.115;
       float2 e=frac(dropsUV)-.5;
       float drop=rrHash(floor(dropsUV));
       float mask=(1-smoothstep(.049,.164,length(e)))*step(.56,drop);
       n=normalize(n+float3(e.x,.036,e.y)*mask*.96);
       rough*=.72;
      }
     }
     float nv=saturate(dot(n,v));
     float fres=rr5(1-nv);
     float3 r=reflect(-v,n);
     float3 env=rrReflection(r,rough);
     if(_Studio>.5)env=env*.65+studioBoxes(r,rough);
     float3 f0=lerp(.038,rrSquare(c)*.71+.118,metal);
     float3 F=f0+(1-f0)*fres;
     float3 spec=rrSpec(n,v,l,rough,f0)*rrSquare(_RRSolar.rgb)*s;
     float3 albedo=rrSquare(c);
     if(glass>.5){
      color=albedo*(.32+light*.27)+rrSquare(env)*(.295+.64*fres)+spec;
     }else if(coat>.5){
      float3 pearl=albedo*flake;
      float facing=(.42+.61*nv);
      float tint=lerp(.74,1.01,n.y*.5+.5);
      float3 base=pearl*light*facing*tint;
      float3 baseSpec=rrSpec(n,v,l,.39,albedo*.21+.014)*rrSquare(_RRSolar.rgb)*s;
      float3 sheen=rrSquare(env)*(F*1.16+albedo*.085);
      float floorAO=.51+.49*smoothstep(.025,.68,p.y);
      color=(base*(1-F)+baseSpec+sheen+spec*1.02)*floorAO;
     }else{
      float3 reflective=rrSquare(env)*(F+.021*metal);
      color=color*(1-.61*metal)+reflective*min(_Gloss*1.58,1)+spec*_Gloss;
      if(rubber>.5)color=color*.89+.0014;
     }
     if(_Dirt>.002){
      float grain=rrNoise(p.xz*float2(61,64)+p.y*17).b;
      float stain=rrNoise(p.xz*float2(4,7)+p.y*3).r;
      float wet=saturate((_Dirt+.23+grain*.38+stain*.59-p.y*1.46)*_Dirt);
      color=lerp(color,rrSquare(float3(.365,.286,.207))*(.58+grain*.52)*light,wet*.84);
     }
     if(_Damage>.001){
      float3 dif=p-_Hit.xyz;
      float close=saturate(1.18-length(dif)*.647);
      float2 st=float2(p.x*1.04+p.z,p.y+.12*p.z);
      float2 scrapeUV=float2(st.x*11,(st.y+.018*sin(st.x*14))*273);
      float scratch=smoothstep(.813,.93,rrNoise(scrapeUV).b)*smoothstep(.31,.66,rrNoise(st*12).g);
      color=lerp(color,light*.355,close*saturate(_Damage*2.6)*scratch);
      color*=1-.147*_Damage-.32*close;
      if(glass>.5&&_Damage>.12){
       float theta=atan2(dif.y,dif.x+dif.z*.49);
       float crack=abs(sin(theta*9+sin(theta*3)+rrNoise(st*35).g));
       color+=float3(.36,.386,.40)*(1-smoothstep(.016,.068,crack))*_Damage*close;
      }
     }
    }
    if(_Glow>.0){
     float lit=_Glow==2?(.06+.94*max(_RRClimate.x,_RRClimate.y*.72)):1;
     float3 emission=c;
     if(_Glow==2){
      float id=rrHash(floor(float2((i.world.x+i.world.z)*.112,i.world.y/3.8)));
      lit*=smoothstep(.173,.49,id);emission=lerp(float3(.765,.877,1),float3(1,.778,.467),id);
     }
     if(_Glow==3)emission*=.83+_Lamp*.48+_RRClimate.x*.22;
     color=lerp(color,rrSquare(emission),lit);
    }
    return float4(rrFog(rrTone(rrGamma(color)),v,dist),1);
   }
   ENDCG
  }
  Pass {
   Name "ShadowCaster"
   Tags {"LightMode"="ShadowCaster"}
   ZWrite On ZTest LEqual Cull Off
   CGPROGRAM
   #pragma vertex vs
   #pragma fragment ps
   #pragma multi_compile_shadowcaster
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   struct shadowData { V2F_SHADOW_CASTER; };
   shadowData vs(appdata_base v){UNITY_SETUP_INSTANCE_ID(v);shadowData o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o;}
   float4 ps(shadowData i):SV_Target{SHADOW_CASTER_FRAGMENT(i)}
   ENDCG
  }
 }
 Fallback "Diffuse"
}
