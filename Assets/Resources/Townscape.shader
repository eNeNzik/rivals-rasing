Shader "Valdoria/Townscape"{
 Properties{
  _Shopfront("Signboard",2D)="white"{}
  _CityPosters("Transit",2D)="white"{}
  _Interiors("Display cases",2D)="white"{}
  _ClayBrick("Brick",2D)="white"{}
  _Rooftile("Pan tiles",2D)="white"{}
  _Limewall("Plaster",2D)="white"{}
  _QuayStone("Stone",2D)="white"{}
  _DeckConcrete("Aggregate",2D)="white"{}
  _PineBark("Wood grain",2D)="white"{}
  _CrackedYard("Service yard",2D)="white"{}
  _BikeSignal("Street approach",Float)=0
  _Cut("Detail tier",Float)=0
 }
 SubShader{
  Tags{"RenderType"="Opaque" "Queue"="Geometry+1"}
  Cull Back
  CGINCLUDE
  #include "UnityCG.cginc"
  #include "../ValdoriaLight.cginc"
  sampler2D _Shopfront,_CityPosters,_Interiors,_ClayBrick,_Rooftile,_Limewall,_QuayStone,_DeckConcrete,_PineBark,_CrackedYard;
  float4 _RRTownRange;
  float _RRCyclePhase,_BikeSignal;
  float _Cut;
  struct corner{
   float4 vertex:POSITION;
   float3 normal:NORMAL;
   float4 tex:TEXCOORD0;
   float4 color:COLOR;
   UNITY_VERTEX_INPUT_INSTANCE_ID
  };
  float _RRFoamTime;
  // Wind is defined at the point in world space. Trim, reflections and
  // the sun shadow therefore animate around the same attached edge.
  void flutter(inout corner v){
   if(v.tex.z==47)v.vertex.x+=v.tex.w*.079*sin(_RRFoamTime*15+unity_ObjectToWorld._m23*.456);
   if(v.tex.z==45||v.tex.z==46){
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float x=v.tex.w;
    float t=_RRFoamTime*(1+.38*_Rain);
    float phase=dot(p.xz,float2(.292,.157));
    float gust=sin(phase-t*1.193)*.67+sin(phase*2.513-t*2.47)*.36;
    float3 delta;
    if(v.tex.z==45){
     delta=float3(.093+.083*gust,.118*gust+.044*sin(phase*4.29-t*5.13),.052*gust);
    }else{
     float wave=phase+t*5.18-x*7.824;
     delta=float3(-.127*gust,.129*gust+.047*sin(wave*1.17),.314*sin(wave)+.167*sin(wave*1.501));
     v.normal=normalize(v.normal+float3(cos(wave)*.724*x,.192*x*gust,0)*sign(v.normal.z));
    }
    v.vertex.xyz+=mul((float3x3)unity_WorldToObject,delta*(x*(.513+.487*x))*(.853+.693*_Rain));
   }
  }
  float townFade(float d){
   float end=_Cut>1.5?_RRTownRange.z:_Cut>.5?_RRTownRange.y:_RRTownRange.x;
   return 1-smoothstep(.867,1,d/max(end,1));
  }
  void fadeTrim(float2 p,float fade){
   clip(fade-frac(52.982*frac(dot(floor(p),float2(.06711056,.00583715))))-.00001);
  }
  ENDCG
  Pass{
   Name "Plaster and glass"
   Tags{"LightMode"="ForwardBase"}
   CGPROGRAM
   #pragma vertex vs
   #pragma fragment ps
   #pragma target 3.5
   #pragma multi_compile_instancing
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #include "Lighting.cginc"
   #include "AutoLight.cginc"
   struct townPixel {
    float4 pos:SV_POSITION;
    float4 pt:TEXCOORD0;
    float4 normal:TEXCOORD1;
    float4 uv:TEXCOORD2;
    float4 rgb:TEXCOORD3;
    SHADOW_COORDS(4)
   };
   townPixel vs(corner v){
    UNITY_SETUP_INSTANCE_ID(v);
    flutter(v);
    townPixel o;
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float3 origin=unity_ObjectToWorld._m03_m13_m23;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.pt=float4(p,townFade(distance(p,_WorldSpaceCameraPos)));
    o.normal=float4(UnityObjectToWorldNormal(v.normal.xyz),v.vertex.y);
    o.rgb=float4(v.color.rgb,rrHash(floor(origin.xz*1.65)));
    o.uv=v.tex;
    if(v.tex.z==24)o.uv.w=unity_ObjectToWorld._m11<.984?0:_BikeSignal;
    TRANSFER_SHADOW(o);
    return o;
   }
   float border(float2 v,float2 radius,float2 aa){
    float2 edge=1-smoothstep(radius-aa,radius+aa,abs(v));
    return edge.x*edge.y;
   }
   float3 mullion(float3 c,float3 n,float3 v,float2 pane,float kind,float2 span,float shade,
     float tint,float3 world,float2 aa,inout float spec,inout float3 emission,inout float indent){
    // A recessed loggia with a projected second frame, two sliding panes,
    // half-drawn fabric, recessed lighting and irregular room occupancy.
    float2 bay=floor(pane);
    float2 at=frac(pane)-float2(.5,.522);
    float2 id=bay+float2(tint*381,shade*13.3);
    float room=rrHash(id);
    float room2=rrHash(id+79.58);
    bool office=kind==12;
    bool works=kind==16;
    float2 size=office?float2(.477,.396):works?float2(.39,.184):
      kind==11?float2(.229,.326):kind==13?float2(.313,.352):float2(.27,.285);
    if(kind==15)size=float2(.328,.36);
    if(works)at.y-=.213;
    float2 pt=at/size;
    float2 blur=aa/size;
    if(kind==11){
     float arch=length(float2(at.x,max(at.y-.168,0)*1.481));
     pt.y=max(pt.y,arch/.23);
    }
    float front=border(pt,1.088,blur);
    float p=border(pt,.993,blur);
    float paneMask=border(pt,.911,blur);
    float glint=border(pt+float2(.071,-.039),1.142,blur);
    float sill=border(pt+float2(0,1.11),float2(1.16,.056),blur);
    float sillShadow=border(pt+float2(0,1.22),float2(1.03,.102),blur);
    float3 stone=lerp(float3(.872,.822,.701),float3(.96,.952,.889),tint);
    float3 metal=lerp(float3(.135,.164,.193),float3(.395,.425,.427),step(.47,tint));
    float3 frame=office||works?metal:stone;
    c*=1-.257*sillShadow-.20*(glint-front);
    c=lerp(c,frame,front);
    c=lerp(c,metal*(.64+.35*room),p);
    c=lerp(c,stone,sill*(office?0:1));
    float2 angle=float2(dot(v,cross(n,float3(0,1,0))),v.y)/max(.23,dot(v,n));
    float2 inside=pt-angle*.25;
    float reveal=border(inside,float2(.876,.87),blur);
    float mid=1-smoothstep(.014,.055+blur.x,abs(pt.x));
    float crossBar=1-smoothstep(.011,.043+blur.y,abs(pt.y-.363));
    float bars=max(crossBar*(office?.49:.95),mid);
    if(works)bars=max(bars,1-smoothstep(.014,.048+blur.x,abs(abs(pt.x)-.458)));
    float3 roomColor=lerp(float3(.119,.161,.178),float3(.363,.428,.49),room2);
    float curtains=smoothstep(room*.82+.066,room*.82+.122,abs(inside.x))*step(.518,room2);
    curtains*=.81+.173*sin(inside.x*48);
    float blinds=smoothstep(.447,.515,room)*smoothstep(.211+room2*.48,.245+room2*.48,inside.y);
    float slat=.69+.213*smoothstep(.22,.74,frac(inside.y*11));
    float cloth=max(curtains,blinds*slat);
    float3 glass=lerp(roomColor*.71,float3(.65,.59,.491),cloth);
    if(office)glass=glass*.366+float3(.12,.253,.347);
    float lamp=smoothstep(.445,.673,room)*(.61+.39*room2);
    float3 bulb=lerp(float3(1,.592,.241),float3(.738,.827,1),smoothstep(.52,.963,room2));
    float stripLux=border(inside-float2(.04,.53),float2(.46,.089),blur);
    float glow=lamp*max(_RRClimate.x,.69*_RRClimate.y);
    float visible=paneMask*(1-bars*.82);
    emission+=visible*glow*bulb*(.51+stripLux*.93+cloth*.16)*(reveal*.76+.24);
    spec=visible*(.59+.36*room2)*(1-glow*.57);
    indent=lerp(indent,.62+.379*reveal,paneMask);
    return lerp(c,glass,visible);
   }
   float4 ps(townPixel i):SV_Target{
    fadeTrim(i.pos.xy,i.pt.w);
    float3 p=i.pt.xyz,n=normalize(i.normal.xyz),v=_WorldSpaceCameraPos.xyz-p;
    float dist=max(.001,length(v));v/=dist;
    float3 l=_SunDir.xyz;
    float shadow=SHADOW_ATTENUATION(i);
    float2 uv=i.uv.xy;
    float2 aa=clamp(fwidth(uv)*.486,.00029,.164);
    float k=floor(i.uv.z+.5);
    float3 color=i.rgb.xyz;
    float id=i.rgb.a;
    float3 glow=0;
    float gloss=0,shaded=1;
    float3 hot=float3(.93,.787,.545);
    float dusk=saturate(.058+_RRClimate.x*.862+_RRClimate.y*.589);
    float2 g=abs(n.y)>.74?p.xz:float2(dot(p.xz,float2(-n.z,n.x)),p.y);
    float sun=dot(n,l);
    float4 variation=rrNoise(g*.183);
    float3 parget=tex2D(_Limewall,g*.304).rgb;
    float3 detail=tex2D(_DeckConcrete,g*.313).rgb;
    float tint=variation.r*.17+.847+id*.14;
    if(k>=64){
     float code=k-64;
     float2 key=float2(fmod(code,4),15-floor(code*.25));
     float2 xy=(key+(.016+.968*uv))*float2(.25,.0625);
     color*=tex2D(_Shopfront,xy).rgb;
     glow+=rrSquare(color)*(dusk*.73+.123)*i.uv.w;
     gloss=.048+.15*_Rain;
    }else if(k>=10&&k<20){
     float3 brick=tex2D(_ClayBrick,g*float2(.295,.34)).rgb;
     color*=lerp(float3(.94,.96,1),float3(1.173,1.062,.94),id)*(.7+parget*.38)*tint;
     if(k==17)color=brick*(1.316+.512*id);
     if(k==16)color*=.916+.072*sin(g.x*34)+variation.g*.094;
     if(k==12)color=float3(.21,.33,.405)*(.87+.18*id);
     color=mullion(color,n,v,uv,k,1,i.uv.w,id,p,aa,gloss,glow,shaded);
     shaded*=.763+.237*smoothstep(.09,2.12,abs(i.normal.w));
    }else if(k==1||k==2||k==3){
     if(k==1)color*=.68+parget*.5;
     if(k==2)color*=tex2D(_ClayBrick,g*.29).rgb*1.67;
     if(k==3)color*=tex2D(_QuayStone,g*.285).rgb*1.475;
     color*=tint;
    }else if(k==4){
     float3 tile=tex2D(_Rooftile,uv*float2(.254,.317)).rgb;
     color*=.42+tile*float3(.994,1.327,1.78);
     color*=.935+.171*variation.r;
     if(p.y>289)color=lerp(color,float3(.801,.872,.973),saturate((p.y-287)*.024+variation.y-.323));
     gloss=.081+.14*_Rain;
    }else if(k==5||k==21){
     gloss=.87;
     if(k==21){
      // Traverse the rear aisle and the dressing at the front as separate
      // depths. Keep cabinet positions stable across all window frames.
      float2 direction=float2(dot(v,cross(n,float3(0,1,0)))*.5,v.y)/max(.127,dot(v,n));
      float2 back=uv-direction*1.234,nearby=uv-direction*.364;
      float2 cell=float2(floor(id*11),floor(i.uv.w*.25+.5));
      float2 wa=float2(floor(back.x)+cell.x,7-cell.y);
      float2 sa=float2(floor(nearby.x)+cell.x,3-cell.y);
      wa.x=frac(wa.x*.25)*4;sa.x=frac(sa.x*.25)*4;
      float2 span=float2(.25,.125);
      float2 aCoord=(wa+.008+.984*float2(frac(back.x),saturate(back.y)))*span;
      float2 bCoord=(sa+.008+.984*float2(frac(nearby.x),saturate(nearby.y)))*span;
      float3 rear=tex2Dgrad(_Interiors,aCoord,ddx(back)*span,ddy(back)*span).rgb;
      float4 front=tex2Dgrad(_Interiors,bCoord,ddx(nearby)*span,ddy(nearby)*span);
      float floorMask=smoothstep(.483,.533,abs(back.y-.5));
      float2 floorUV=uv-direction*saturate(abs((uv.y-step(0,-direction.y))/max(abs(direction.y),.025)))*1.234;
      float tiles=.63+.28*step(.5,frac(floorUV.x*5+floor(back.y*8)*.499));
      rear=lerp(rear,lerp(float3(.521,.437,.31)*tiles,float3(.562,.538,.489),step(.5,back.y)),floorMask);
      float extra=step(.5,back.y)*step(.912,frac(back.y*3))*step(.3,frac(floorUV.x*2))*floorMask;
      float3 interior=lerp(rear+extra*.66,front.rgb,front.a*(1-smoothstep(.492,.511,abs(nearby.y-.5))));
      float blind=1-smoothstep(.617,1.05,abs(dot(n,v)-1));
      float cutoff=blind*(1-smoothstep(65,155,dist));
      color=lerp(float3(.114,.163,.185),interior*.729,cutoff);
      glow+=rrSquare(interior)*float3(1,.9,.773)*(.149+dusk*.668)*cutoff;
      glow+=hot*dusk*.031;
      gloss=lerp(.93,.545,cutoff);
     }
    }else if(k==6){
     gloss=.32; color*=.84+.21*variation.z;
    }else if(k==7){
     glow+=rrSquare(color)*(.3+dusk*1.44);
    }else if(k==8){
     float stripe=step(.5,frac(uv.x*2.2));
     float lines=smoothstep(.05,.12,frac(g.y*9.87));
     color*=lerp(.68,1,lines);
     if(color.r>.51||color.b>.44)color=lerp(color,float3(.93,.889,.777),stripe*.824);
    }else if(k==9||k==22||k==23){
     if(k==23){
      float3 yard=tex2D(_CrackedYard,g*.128).rgb;
      color*=.45+yard*1.21;
     }else{
      color*=detail*1.519;
      if(k==22){
       float2 seam=abs(frac(g*.92)-.5);
       color*=1-.29*smoothstep(.478,.50,max(seam.x,seam.y));
      }
     }
     color*=1-_Rain*.183;
     gloss=.059+_Rain*(.22+.36*smoothstep(.32,.674,variation.b));
    }else if(k==24){
     float code=i.uv.w;
     float time=frac((_RRCyclePhase+abs(code)-1+step(.5,-code)*8)*.0625)*16;
     float on=time<6?0:time<7.25?1:2;
     float slot=min(2,floor(uv.y*3));
     float2 lens=2*(frac(uv*float2(1,3))-.5);
     float radius=dot(lens,lens);
     float beam=(abs(slot-on)<.3&&abs(code)>.5)?1:0;
     float3 glass=slot<.5?float3(.035,.992,.359):slot<1.5?float3(1,.595,.02):float3(1,.028,.009);
     float cover=1-smoothstep(.491,.592,radius);
     float diode=.78+.22*smoothstep(.21,.48,abs(frac(lens.x*8)-.5)+abs(frac(lens.y*8)-.5));
     glow=glass*(diode*cover*2.33+.181*exp2(-radius*2.1))*beam;
     color=.065+cover*glass*(.209+beam);
     gloss=.249;
    }else if(k>=25&&k<41){
     float code=k-25;
     float2 cell=float2(fmod(code,4),3-floor(code*.25));
     color*=tex2D(_CityPosters,(cell+.006+uv*.988)*.25).rgb;
     glow+=rrSquare(color)*i.uv.w*(.047+dusk*.719);
     gloss=.081;
    }else if(k==49){
     float4 crystals=rrNoise(g*35.49);
     color*=.935+.087*variation.r+.114*(crystals.b-.52);
     gloss=.259+.142*_Rain;
    }else if(k==50){
     float facing=saturate(dot(v,n));
     glow=rrSquare(color)*(.059+.112*_RRClimate.x+.081*_RRClimate.y);
     glow+=rrSquare(color)*facing*rrHeadlights(p,n)*3.44;
     gloss=.073;
    }else if(k==48){
     float a=_RRFoamTime*.6283185+p.z*.038;
     float cone=dot(v.xz,float2(sin(a),cos(a)));
     float flash=pow(saturate(abs(cone)),32);
     glow=float3(1.269,.86,.321)*(.122+3.64*flash)*(.062+dusk);
     gloss=.21;
    }else if(k==44||k==46){
     float fiber=rrNoise(p.xz*183+p.y*64).z-.5;
     float weave=sin(g.x*544)*sin(g.y*412);
     color*=.923+.078*variation.x+(.062*weave+fiber*.166)*(1-smoothstep(2,13,dist));
     if(k==46)color*=.92+.08*sin(i.uv.w*13-_RRFoamTime*5.18);
     gloss=.02+.11*_Rain;
    }else if(k==45){
     color*=.803+.253*i.uv.w+.144*variation.g;
     float ray=saturate(dot(-n,l));
     glow=rrSquare(color)*rrSquare(_RRSolar.rgb)*(.164+.281*ray);
     gloss=.036+_Rain*.14;
    }else if(k==43){
     gloss=.214;
     glow=hot*saturate(dusk-.39)*.159;
    }else if(k==41||k==42){
     float t=k==41?uv.y*151:183*length(uv-.5);
     float ring=.84+sin(t+variation.r*7)*.101+sin(t*1.721)*.042;
     color*=ring*(.86+.221*rrNoise(p.xz*58+p.y*24).r);
    }else if(k==20){
     float rib=sin(g.y*39.06);
     color*=.881+.082*rib+.096*tint;
     gloss=.14;
    }
    float3 light=rrIrradiance(n,l,shadow);
    if(dist<365){
     light+=rrPavementLight(p,n)+rrNearLight(p,n);
     light+=rrSquare(rrHeadlights(p,n));
    }
    float3 result=rrSquare(color)*light*shaded+glow;
    if(gloss>.004){
     float3 ray=reflect(-v,n);
     float3 horizon=rrSky(ray.y);
     float3 r=lerp(_RRSkyLight.rgb*float3(.226,.257,.229),horizon,smoothstep(-.062,.33,ray.y));
     if(dist<124&&_PaintProbe>.5)r=lerp(r,rrReflection(ray,.19),.58);
     float fresnel=rr5(1-saturate(dot(n,v)));
     float strength=gloss*(.302+.499*fresnel);
     result+=rrSquare(r)*strength;
     result+=rrSpec(n,v,l,.216,.045)*rrSquare(_RRSolar.rgb)*shadow*gloss;
    }
    return float4(rrFog(rrTone(rrGamma(result)),v,dist),1);
   }
   ENDCG
  }
  Pass{
   Name "ShadowCaster"
   Tags{"LightMode"="ShadowCaster"}
   ZWrite On Cull Back ZTest LEqual
   CGPROGRAM
   #pragma target 3.5
   #pragma multi_compile_instancing
   #pragma multi_compile_shadowcaster
   #pragma vertex vs
   #pragma fragment ps
   struct stage{V2F_SHADOW_CASTER;};
   stage vs(corner v){
    UNITY_SETUP_INSTANCE_ID(v);flutter(v);stage o;
    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    return o;
   }
   float4 ps(stage i):SV_Target{SHADOW_CASTER_FRAGMENT(i)}
   ENDCG
  }
 }
}
