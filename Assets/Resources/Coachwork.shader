Shader "Valdoria/Coachwork" {
 Properties {
  _Finishes ("Surface library", 2D)="white"{}
  _Basecoat ("Paint",Color)=(.56,.07,.04,1)
  _Alloy ("Rim",Color)=(.592,.6,.61,1)
  _Rubber ("Sidewall",Color)=(.09,.11,.13,1)
  _LED ("Running lights",Color)=(.92,.95,1,1)
  _Bodykit ("Splitter",Color)=(.1,.1,.1,1)
  _Filaments ("Right and left bulbs",Vector)=(1,1,1,1)
  _Condition ("Dust, braking, wear, charring",Vector)=(0,0,0,0)
  _Hit ("Dominant dent",Vector)=(0,0,0,0)
  _Prior ("Second dent",Vector)=(0,0,0,0)
  _Old ("Third dent",Vector)=(0,0,0,0)
 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Tags {"LightMode"="ForwardBase"}
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #pragma multi_compile_fwdbase nolightmap nodynlightmap novertexlight
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   #include "AutoLight.cginc"
   #include "../ValdoriaLight.cginc"
   #include "../Cockpit.cginc"
   UNITY_INSTANCING_BUFFER_START(Fleet)
    UNITY_DEFINE_INSTANCED_PROP(float4,_Basecoat)
    UNITY_DEFINE_INSTANCED_PROP(float4,_Alloy)
    UNITY_DEFINE_INSTANCED_PROP(float4,_Rubber)
    UNITY_DEFINE_INSTANCED_PROP(float4,_LED)
    UNITY_DEFINE_INSTANCED_PROP(float4,_Bodykit)
    UNITY_DEFINE_INSTANCED_PROP(float4,_Condition)
    UNITY_DEFINE_INSTANCED_PROP(float4,_Filaments)
    UNITY_DEFINE_INSTANCED_PROP(float4,_Hit)
    UNITY_DEFINE_INSTANCED_PROP(float4,_Prior)
    UNITY_DEFINE_INSTANCED_PROP(float4,_Old)
   UNITY_INSTANCING_BUFFER_END(Fleet)
   #define READ(name) UNITY_ACCESS_INSTANCED_PROP(Fleet,name)
   sampler2D _Finishes;
   struct attr {
    float4 vertex:POSITION;
    float3 normal:NORMAL;
    float2 texcoord:TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct vf {
    float4 pos:SV_POSITION;
    float4 local:TEXCOORD0;
    float4 n:TEXCOORD1;
    float3 world:TEXCOORD2;
    float4 baseCol:TEXCOORD3;
    float4 state:TEXCOORD4;
    float4 hit:TEXCOORD5;
    float2 display:TEXCOORD7;
    float scar:TEXCOORD8;
    SHADOW_COORDS(6)
   };
   vf vert(attr v){
    UNITY_SETUP_INSTANCE_ID(v);
    vf o;
    float key=floor(v.texcoord.x+.004);
    float4 swatch=tex2Dlod(_Finishes,float4((key+.5)/64,.5,0,0));
    if(key==0)swatch.rgb=READ(_Basecoat).rgb;
    else if(key==1)swatch.rgb=READ(_Bodykit).rgb;
    else if(key==3)swatch.rgb=READ(_Alloy).rgb;
    else if(key==4)swatch.rgb=READ(_Rubber).rgb;
    else if(key==7)swatch.rgb=READ(_LED).rgb;
    float4 bulbs=READ(_Filaments);
    if(key==7||key==8||key==30){
     float functional=key==7?(v.vertex.x>0?bulbs.x:bulbs.y):(v.vertex.x>0?bulbs.z:bulbs.w);
     swatch.rgb*=lerp(.169,1,functional);
    }
    o.display=float2((frac(v.texcoord.x)-.0625)/.875,v.texcoord.y);
    o.baseCol=swatch;
    o.state=READ(_Condition);
    o.hit=READ(_Hit);
    float4 last=READ(_Prior),earlier=READ(_Old);
    o.scar=max(last.w*saturate(1.23-distance(last.xyz,v.vertex.xyz)*.888),earlier.w*saturate(1.16-distance(earlier.xyz,v.vertex.xyz)*.9));
    o.local=float4(v.vertex.xyz,key);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.n=float4(UnityObjectToWorldNormal(v.normal),v.texcoord.y);
    o.pos=UnityObjectToClipPos(v.vertex);
    TRANSFER_SHADOW(o);
    return o;
   }
   float3 shellReflection(float3 dir,float rough){
    float3 env=rrReflection(dir,rough);
    if(_Studio>.5){
     float2 at=dir.xz/max(.037,dir.y);
     float blur=rough*.31+.03;
     float stripe=1-smoothstep(.079,.079+blur,abs(abs(at.x)-.79));
     stripe*=1-smoothstep(.926,1.04+blur,abs(at.y));
     float bars=(1-smoothstep(.07,.087+blur,abs(abs(at.y)-1.88)))*(1-smoothstep(.93,1.27,abs(at.x)));
     env=env*.78+float3(.84,.916,1)*(.609*stripe+.358*bars)*smoothstep(.08,.46,dir.y);
    }
    return env;
   }
   float4 frag(vf i):SV_Target{
    float id=floor(i.local.w+.5);
    float3 p=i.local.xyz;
    float3 v=_WorldSpaceCameraPos.xyz-i.world;
    float range=max(.001,length(v));v/=range;
    if(id>=36&&id<39&&_RRInside>.5&&range<2.4){
     float3 screen=id==36?rearImage(i.display,p.x):id==37?dashboard(i.display):instrument(i.display);
     return float4(screen,1);
    }
    float3 n=normalize(i.n.xyz);
    // Two-sided stamped and recessed details shade from their visible side.
    if(dot(n,v)<0)n=-n;
    float indoor=rrSubgrade(i.world);
    float shadow=SHADOW_ATTENUATION(i)*(1-indoor);
    float3 l=normalize(_SunDir.xyz);
    float3 sky=rrLining(i.world,n,rrIrradiance(n,l,shadow),indoor);
    float3 albedo=i.baseCol.rgb;
    float gloss=i.baseCol.a;
    float coat=id<.5;
    float metallic=(id==2||id==3||id==11||id==15||id==19||id==20||id==21);
    float glazing=(id==21||id==28||id==35||id==36||id==42);
    float rubber=id==4||id==13;
    float rough=1-gloss;
    float nv=saturate(dot(n,v));
    float fres=rr5(1-nv);
    float3 localLight=rrPavementLight(i.world,n)+rrNearLight(i.world,n)+rrSquare(rrHeadlights(i.world,n));
    if(_Studio>.5){
     float lobe=saturate(dot(n,normalize(float3(1,.92,.43))));
     float soft=saturate(dot(n,normalize(float3(-.88,.65,.87))));
     float back=saturate(dot(n,normalize(float3(.43,.54,-1))));
     sky=float3(.099,.118,.147)*(.863+.426*n.y)
        +float3(.814,.852,.966)*lobe+float3(.839,.67,.514)*soft+float3(.495,.555,.642)*back;
     sky*=.618+.382*smoothstep(-.185,1.12,i.world.y);
    }
    float3 light=sky+localLight;
    float2 st=abs(n.y)>.7?p.xz:(abs(p.x)<abs(p.z)*.535?p.xy:p.zy);
    float cabin=(id==6||id==17||id==33||id==32||id>=39);
    float contact=lerp(.48,1,smoothstep(.019,.72,p.y));
    float ao=lerp(1,contact,saturate(coat+.46*(id==1)));
    if(id<36||id>38)ao*=saturate(i.n.w+.021);
    float dirt=0;
    float scuff=0;
    float scar=0;
    float burnt=i.state.w;
    if(_RRQuality>.4&&range<25){
     if(id==14){
      float2 weave=st*241;
      float band=sin(weave.x+weave.y)*sin(weave.x-weave.y);
      albedo*=1+.177*band*(1-smoothstep(3.1,6,range));
     }
     if(id==13||id==4){
      float grooves=sin(atan2(p.z,p.y)*113+abs(p.x)*46);
      albedo*=.941+.129*smoothstep(.1,.54,grooves);
     }
     if(coat>.5){
      float2 q=st*float2(895,1031);
      albedo*=.965+.073*tex2D(_RRNoise,q/256).b;
      if(_Rain*(1-indoor)>.001){
       float2 uv=st*49+abs(n.y)*.115;
       float2 e=frac(uv)-.5;
       float drop=rrHash(floor(uv));
       float mask=(1-smoothstep(.043,.156,length(e)))*step(.53,drop);
       n=normalize(n+float3(e.x,.036,e.y)*mask*.87);
       rough*=.801;
      }
     }
    }
    if(i.state.x>.001||burnt>.001){
     float4 grain=rrNoise(st*float2(121,153));
     float4 spray=rrNoise(st*float2(12,7)+p.xz*6);
     float grit=spray.b*.413+spray.r*.32+grain.b*.28;
     float edge=1.27-saturate(p.y+.23)*1.04;
     float mask=smoothstep(.575,1.17,grit*.75+edge*i.state.x);
     dirt=mask*i.state.x*(1-cabin)*(1-.44*rubber);
     dirt*=1-.73*glazing;
     dirt*=id==7||id==8||id==30?.25:1;
     float3 earth=lerp(float3(.516,.413,.287),float3(.277,.198,.118),_Rain);
     albedo=lerp(albedo,earth*(.72+.58*grain.g),.829*dirt);
     albedo=lerp(albedo,float3(.083,.076,.074)*(.59+.54*grain.b+spray.r*.43),burnt);
     rough=lerp(rough,.819,saturate(dirt+burnt));
    }
    if(i.state.z>.001&&id<39){
     float3 diff=p-i.hit.xyz;
     float reach=max(saturate(1.22-length(diff)*.758)*sqrt(i.hit.w),i.scar);
     float2 uv=float2(st.x*10,(st.y+.057*sin(st.x*3.67)+.013*sin(st.x*21))*316);
     float streaks=smoothstep(.663,.904,rrNoise(uv).b)*smoothstep(.267,.557,rrNoise(st*15).g);
     float bare=smoothstep(.602,.92,rrNoise(st*14).r)*smoothstep(.326,.74,reach)*.702;
     scuff=saturate(.386+i.state.z*2.69)*reach;
     scar=scuff*saturate(streaks+bare);
     albedo=lerp(albedo*(1-scuff*.183),float3(.624,.627,.607),scar);
     rough+=.154*scuff;
    }
    rough=clamp(rough,.118,.964);
    float3 c=rrSquare(albedo);
    float3 base=c*light*(1-cabin*.5);
    float3 color=base;
    if(gloss>.14){
     float3 f0=lerp(.031,c*.818+.074,metallic);
     float3 ray=reflect(-v,n);
     float3 reflection=shellReflection(ray,rough);
     if(_Studio>.5){
      // Box projection gives the windows and roof lights parallax across
      // the much wider span of a bonnet, roof or rear deck.
      float3 toEdge=(lerp(float3(-13.26,0,-13.26),float3(13.26,5.741,13.26),step(0,ray))-i.world);
      float3 d=abs(toEdge)/max(.0001,abs(ray));
      float3 parallax=normalize(i.world-float3(0,1.36,0)+ray*min(d.x,min(d.y,d.z)));
      reflection=shellReflection(parallax,max(.194,rough));
      float belt=exp2(-rrSq((abs(parallax.y)-.347)*13.2));
      reflection+=float3(.162,.206,.267)*belt*step(.0,parallax.y);
     }
     if(indoor>.01){
      float side=abs(dot(ray.xz,float2(_RRBore.w,-_RRBore.z)));
      float row=(1-smoothstep(.03,.078+rough*.47,abs(ray.y-.83*side)))*saturate(ray.y*6);
      reflection=lerp(reflection,reflection*.27+float3(.76,.712,.59)*(row+.14),indoor);
     }
     float3 F=f0+fres*(1-f0);
     float3 sun=rrSpec(n,v,l,rough,f0)*rrSquare(_RRSolar.rgb)*shadow;
     if(coat>.5){
      float3 pearl=base*(.64+.391*nv)*lerp(.766,1.02,n.y*.5+.5);
      float3 sheen=rrSquare(reflection)*(F*1.155+c*.068);
      float3 spec=rrSpec(n,v,l,.4,c*.16+.009)*rrSquare(_RRSolar.rgb)*shadow;
      if(_Studio>.5){
       float stripe=exp2(-rrSq((n.y-.294)*7.4));
       pearl*=.88+.205*stripe;
       sheen*=1.69;sun*=.35;
      }
      color=pearl*(1-F)+(spec+sheen+sun)*(1-.719*saturate(dirt+scuff+burnt))*1.1;
     }else if(glazing>.5){
      float strength=id==21||id==36?.856:id==35?.22:.105;
      color=base*.28+rrSquare(reflection)*(strength+fres*.517)+sun;
     }else{
      float3 reflective=rrSquare(reflection)*(F+.022*metallic);
      color=base*(1-metallic*.516)+reflective*(1-rough)*(.89+.33*metallic)+sun*gloss;
      color*=1-rubber*.167;
     }
    }
    float brake=i.state.y;
    float running=saturate(indoor+_RRClimate.x+.41*_RRClimate.y+.69*_Rain+.46*_RRClimate.w);
    float glow=0;
    if(id==7)glow=.749+.791*running;
    if(id==8)glow=.524+.393*running+.922*brake;
    if(id==23)glow=.689;
    if(id==29)glow=.078+.92*running;
    if(id==30)glow=.028+1.87*brake;
    if(id==31)glow=.601;
    if(id==42){
     // Coated polycarbonate. Tint at the centre, grazing amber at the edge.
     float3 tint=lerp(float3(.021,.109,.142),float3(.412,.186,.032),fres);
     color=color*float3(.491,.696,.814)+tint*(.327+gloss*.49*nv)*light;
    }
    if(id>=39&&id!=42){
     float cloth=id==40||id==41||id==43||id==45;
     float threads=sin((st.x+st.y)*1271)*sin((st.x-st.y)*1198);
     color*=1+cloth*.079*threads*(1-smoothstep(.35,1.815,range));
     color+=c*float3(.088,.091,.096)*(1-burnt);
    }
    if(id==9){color+=c*.167*brake;}
    if(id==10||id==18||id==34)color*=.571;
    color=color*ao+glow*c*(1-burnt);
    color=lerp(color,c*light*.87,burnt);
    return float4(rrFog(rrTone(rrGamma(color)),v,range),1);
   }
   ENDCG
  }
  UsePass "Valdoria/Paint/SHADOWCASTER"
 }
}
