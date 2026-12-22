Shader "Valdoria/Regional terrain" {
 Properties {
  _RoadTex("Basalt",2D)="gray"{}
  _Second("Patched",2D)="gray"{}
  _RoadRelief("Road normals",2D)="bump"{}
  _RoadMicro("AO roughness",2D)="white"{}
  _Gravel("Unpaved",2D)="gray"{}
  _Walk("Concrete",2D)="gray"{}
  _Meadow("Sod",2D)="gray"{}
  _Heather("Moor",2D)="gray"{}
  _Rock("Ledges",2D)="gray"{}
  _RockRelief("Stone normals",2D)="bump"{}
  _Sand("Strand",2D)="gray"{}
  _Snow("Snow",2D)="gray"{}
 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #pragma multi_compile_fwdbase nolightmap nodynlightmap novertexlight
   #pragma multi_compile_local _ RR_PAVEMENT RR_AERODROME
   #ifdef RR_AERODROME
   #define RR_PAVEMENT 1
   #endif
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   #include "AutoLight.cginc"
   #include "../ValdoriaLight.cginc"
   float4 _RRTailR,_RRTailL;
   sampler2D _RoadTex,_Second,_RoadRelief,_RoadMicro,_Walk,_Gravel,_Sand;
   UNITY_DECLARE_TEX2D(_Meadow);
   sampler2D _Heather,_Rock,_RockRelief,_Snow;
   struct v2f {
    float4 pos:SV_POSITION;
    float3 world:TEXCOORD0;
    float3 normal:TEXCOORD1;
    float4 surface:TEXCOORD2;
    float4 lane:TEXCOORD3;
    SHADOW_COORDS(4)
    float bank:TEXCOORD5;
    float2 scree:TEXCOORD6;
   };
   v2f vert(appdata_full v){
    v2f o;o.pos=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.normal=UnityObjectToWorldNormal(v.normal);o.bank=(v.color.r*255-88)/18;
    o.scree=v.color.gb;
    o.surface=v.texcoord;o.lane=v.texcoord1;
    TRANSFER_SHADOW(o);return o;
   }
   float2 rotateGround(float2 uv){return float2(.8*uv.x-.6*uv.y,.6*uv.x+.8*uv.y);}
   float band(float x,float width){
    float pixel=clamp(fwidth(x)*.55,.008,.64);
    return (1-smoothstep(width-pixel,width+pixel,abs(x)))*saturate(1.91*width/pixel);
   }
   #ifdef RR_AERODROME
   #include "../Aerodrome.cginc"
   #endif
   UNITY_DECLARE_TEX2D_NOSAMPLER(_RRCanopy);
   UNITY_DECLARE_TEX2D_NOSAMPLER(_RRParcel);
   UNITY_DECLARE_TEX2D_NOSAMPLER(_RRPlot);
   float3 planted(float3 baseColor,float2 p,float dist,float fleck,float4 macro){
    float2 addr=(floor((p+float2(1600,10000))*.1)+.5)/float2(1280,2000);
    float i=floor(UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_RRParcel,_Meadow,addr,0).r*65535+.5);
    if(i<.5)return baseColor;
    float2 uv=(float2(fmod(i*2,128),floor(i/64))+.5)/float2(128,64);
    float4 loc=UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_RRPlot,_Meadow,uv,0);
    float4 shape=UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_RRPlot,_Meadow,uv+float2(1./128.,0),0);
    float2 q=float2(dot(p-loc.xy,loc.zw),dot(p-loc.xy,float2(-loc.w,loc.z)));
    float2 margin=shape.xy-abs(q);
    float d=min(margin.x,margin.y);
    float amount=smoothstep(-.63,.984,d+(fleck-.5)*.509);
    float crop=shape.z;
    float2 stage=q+shape.xy;
    float stride=crop==1?3.8125:crop==3?2.576:crop==4?6.45:crop==0?2.78125:1.5;
    float offset=crop==1?2.5:crop==4?4.45:1.916;
    float pulse=abs(frac((stage.x-offset)/stride+.5)-.5);
    float ridge=smoothstep(.108,.427,pulse);
    float3 leaf=crop<.5?float3(.723,.579,.304):crop<1.5?float3(.241,.397,.139):
     crop<2.5?float3(.511,.617,.27):crop<3.5?float3(.728,.531,.153):
     crop<4.5?float3(.487,.482,.209):float3(.624,.468,.259);
    float fallow=crop>4.5?1:0;
    float bank=smoothstep(1.29,2.381,d);
    float strip=.5+.5*abs(sin((stage.x+fleck*.036)*11.158));
    float pigment=(.917+.139*macro.b+.242*(fleck-.5))*shape.w;
    float3 tilth=float3(.371,.247,.144)*pigment*(.813+.23*strip);
    float fade=smoothstep(27,139,dist);
    float3 vegetation=leaf*pigment*(.92+.093*strip);
    float trough=(crop==1?.923:crop==3?.608:crop==4?.418:.175);
    float3 farView=lerp(vegetation,tilth,trough*ridge);
    float3 nearView=lerp(tilth*(.776+ridge*.33),vegetation,fallow*.89+step(crop,.5)*.237);
    if(crop==0)nearView=lerp(nearView,farView,smoothstep(21,84,dist)*.713);
    if(crop>=4&&crop<5)nearView=lerp(nearView,vegetation,.34);
    float vergeNoise=rrNoise(p*.78).y;
    amount*=smoothstep(-.617,.025,d+vergeNoise*.44);
    bank*=.85+.15*smoothstep(.08,.342,abs(frac((q.y+shape.y)*.147)-.5));
    float3 soil=lerp(nearView,farView,fade);
    return lerp(baseColor,lerp(tilth,soil,bank),amount);
   }
   float2 patchSeed(float2 cell){
    return float2(rrHash(cell),rrHash(cell+134.777));
   }
   // The three vertices of each simplex have stable texture translations.
   // The weights coincide on the common edge, including at negative XZ.
   float3 shoreGrain(float2 uv){
    float2 dx=ddx(uv),dy=ddy(uv);
    float2 tile=float2(uv.x-.57735*uv.y,uv.y*1.1547)*1.308;
    float2 cell=floor(tile),f=frac(tile);
    float u=1-f.x-f.y;
    float2 a=u>0?cell:cell+1;
    float3 w=u>0?float3(u,f.x,f.y):float3(-u,1-f.y,1-f.x);
    w*=w;w/=max(.0001,w.x+w.y+w.z);
    float3 c=tex2Dgrad(_Sand,uv+patchSeed(a),dx,dy).rgb*w.x
           +tex2Dgrad(_Sand,uv+patchSeed(cell+float2(1,0)),dx,dy).rgb*w.y
           +tex2Dgrad(_Sand,uv+patchSeed(cell+float2(0,1)),dx,dy).rgb*w.z;
    return c;
   }
   float3 natural(float3 p,inout float3 n,float4 macro,float4 broad,float dist,float bank){
    float2 uv=p.xz+(macro.gb-.5)*1.73+(broad.ag-.5)*5.79;
    // Drift the material domain on two distant scales. Detail at the tyre
    // stays sharp and the long alpine exposures lose their repetition.
    float speck=rrNoise(uv*.187).a;
    float alt=p.y+20*(broad.z-.5)+8*macro.g+3*speck;
    float slope=saturate((1-n.y)*6+macro.b*.38-.12);
    float dry=smoothstep(.34,.72,broad.x*.56+macro.x*.24+broad.w*.20);
    float3 sodSample=UNITY_SAMPLE_TEX2D(_Meadow,uv*.297).rgb;
    float distant=smoothstep(61,298,dist);
    float2 resample=rotateGround(uv-(broad.zw-.5)*14.3-(macro.rb-.5)*4.13);
    float3 moorSample=tex2D(_Heather,rotateGround(uv*.028)).rgb;
    float3 upland=tex2D(_Heather,resample.yx*.01136).rgb;
    moorSample=lerp(moorSample,upland,.187+distant*(.38+.381*macro.g));
    float mult=dot(sodSample,float3(1.06,1.52,.1))+.114;
    mult=lerp(mult,moorSample.g*2.1+.19,.35+distant*.53);
    mult=lerp(mult,1.004+(broad.g-.5)*.14,.46*distant);
    float3 fresh=lerp(float3(.232,.344,.161),float3(.499,.603,.307),broad.y*.62+macro.r*.17+speck*.21);
    float3 sod=lerp(fresh,float3(.659,.566,.313),dry*.437);
    sod=lerp(sod,float3(.274,.356,.221),smoothstep(103,217,alt)*.58);
    float3 grass=sod*mult*(.74+.25*broad.g+.19*macro.a+.11*speck);
    float grove=UNITY_SAMPLE_TEX2D_SAMPLER(_RRCanopy,_Meadow,(p.xz+float2(1600,10000))/float2(12800,20000)).r;
    float moss=smoothstep(.034,.902,grove+.17*(macro.a-.5));
    float fibre=rrNoise(uv*float2(6.7,7.82)).r;
    grass*=1+.286*(macro.a-.5)+.18*(fibre-.5)*(1-smoothstep(56,132,dist));
    grass*=lerp(float3(1,1,1),float3(.636,.704,.698),moss);
    float alpine=smoothstep(4190,6000,p.z)*smoothstep(2300,4940,p.x);
    float moraine=max(0,alt-lerp(212,173,alpine))*.0041;
    float stone=smoothstep(.36,.94,slope+moraine+speck*.18);
    float east=smoothstep(6390,8050,p.x)*smoothstep(620,1810,-p.z)*(1-smoothstep(3720,5620,-p.z));
    float dust=smoothstep(.33,.86,east*.83+.32*macro.g+.16*speck);
    if(dust>.001){
     float3 mesa=shoreGrain(uv*.156)*lerp(float3(1.22,.88,.616),float3(1.02,.996,.866),broad.a);
     mesa=lerp(mesa,tex2D(_Sand,resample.yx*.0431).rgb*float3(1.21,.831,.538),.236+distant*.51);
     grass=lerp(grass,mesa*(.71+.43*macro.a),dust);
    }
    if(stone>.002){
     float2 u=rotateGround(uv*.097)+p.y*float2(.036,.071);
     float3 rock=tex2D(_Rock,u).rgb*float3(.829,1.0,1.135);
     float3 strata=tex2D(_Rock,uv.yx*.023-p.y*float2(.018,.031)).rgb;
     rock=lerp(rock,strata*float3(.81,.96,1.036),.25+.33*smoothstep(27,340,dist))*(.89+.25*macro.g);
     rock*=lerp(float3(1,1,1),float3(1.26,.82,.57),dust*.79);
     rock=lerp(rock,tex2D(_Rock,resample*.0143).rgb*float3(.88,1.03,1.14)*lerp(float3(1,1,1),float3(1.29,.81,.574),dust*.873),.38*distant);
     rock*=.96+.063*sin(p.y*.96+macro.r*2.66+dot(p.xz,float2(.034,.016)));
     grass=lerp(grass,rock,stone);
     if(_RRQuality>.5){
      float2 facets=tex2D(_RockRelief,u).rg*2-1;
      n=normalize(n+float3(facets.x,0,facets.y)*.64*stone);
     }
    }
    float snowLine=lerp(338,292,alpine)+macro.a*34+broad.r*13-14;
    float snow=smoothstep(snowLine-28,snowLine+9,alt)*(1-smoothstep(.132,.68,1-n.y+.09*speck));
    if(snow>.01){
     float3 drift=tex2D(_Snow,rotateGround(uv*.113)).rgb;
     float3 scatter=tex2D(_Snow,resample.yx*.0317).rgb;
     drift=lerp(drift,scatter,.202+distant*.34+macro.r*.14);
     drift=lerp(drift,.794+.104*broad.g+.051*speck,.817*smoothstep(32,176,dist));
     grass=lerp(grass,drift*float3(1.021,1.073,1.123),snow);
    }
    if(bank<8.3){
     float wetness=1-smoothstep(.06,1.72,bank-.38*speck);
     float3 pebbles=tex2D(_Rock,uv*.225).rgb;
     float3 shallows=lerp(float3(.673,.607,.491),float3(.482,.531,.50),saturate(macro.b+stone*.44));
     shallows*=.34+pebbles.g*1.4+.16*speck;
     shallows*=1-.46*wetness;
     grass=lerp(grass,shallows,1-smoothstep(.7,3.95,bank-speck*1.3-macro.r*1.1));
    }
    float sand=1-smoothstep(-1155,-1116,p.x+sin(p.z*.064)*6+macro.r*9);
    if(sand>.001){
     float3 strand=shoreGrain(uv*.164);
     float3 flecks=tex2D(_Sand,resample.yx*.0589).rgb;
     strand=lerp(strand,flecks,.122+.283*macro.r+.242*distant)*float3(1.213,1.19,1.12);
     strand*=.871+.16*macro.b+.119*broad.g+.068*(speck-.5);
     float tideMark=smoothstep(.326,.479,p.y+speck*.078-.124*macro.z);
     strand*=.857+.143*tideMark;
     float ridges=sin(uv.x*24.91+sin(uv.y*4.14+speck)*.81+speck*4.5);
     float rippleMask=(1-smoothstep(6,32,dist))*tideMark*smoothstep(.31,.85,macro.y);
     n=normalize(n+float3(.04,0,.022)*ridges*rippleMask);
     strand*=.66+.34*smoothstep(-.33,.84,p.y+speck*.11);
     float foam=sin(p.z*.22+_Time.y)+.4*sin(p.z*1.3)+sin(_Time.y*1.7);
     float wash=1-smoothstep(.01,.088,abs(p.y+.52+foam*.055));
     strand=lerp(strand,float3(.8,.85,.84),wash*.43);
     strand=lerp(strand,float3(.033,.315,.344),smoothstep(.68,3.9,-p.y));
     grass=lerp(grass,strand,sand);
    }
    return planted(grass,p.xz,dist,fibre,macro)*(1-_Rain*.145);
   }
   // All markings are evaluated on the same triangles as the contact patch.
   // The intersection field fades out lane paint before a second street begins.
   float4 frag(v2f i):SV_Target{
    float3 p=i.world;
    float2 q=p.xz;
    float3 n=normalize(i.normal),view=_WorldSpaceCameraPos-p;
    float dist=length(view);
    float3 v=view/max(.001,dist);
    float3 l=normalize(_SunDir.xyz);
    float indoor=rrSubgrade(p);
    float s=SHADOW_ATTENUATION(i)*(1-indoor);
    float rainfall=_Rain*(1-indoor);
    float4 macro=rrNoise(rotateGround(q)*.023),broad=rrNoise(q*.0053);
    float cloud=rrNoise(q*.0019-_Time.y*float2(.008,.003)).r;
    s*=1-.169*smoothstep(.47,.92,cloud);
    float3 albedo=0;
    float water=0,rough=.82,reflectivity=.0,road=0,town=0,nightFixture=0;
    float2 roadFine=0;
    #if defined(RR_PAVEMENT)
    float verge=i.surface.x;
    town=saturate(i.surface.y);
    float apron=1-smoothstep(-.06,.06,i.surface.z);
    float aa=clamp(fwidth(verge)*.55,.012,.32);
    float width=lerp(1.30,4.9,town);
    float fray=(rrNoise(q*2.25).x-.5)*.134+(macro.g-.5)*.18;
    float street=max(apron,1-smoothstep(width-aa,width+aa,verge+fray));
    road=1-smoothstep(-aa,aa,verge+fray*.34);
    if(street<.999)albedo=natural(p,n,macro,broad,dist,i.bank);
    if(street>.001){
     float lateral=i.lane.x,station=i.lane.y,lanewidth=i.lane.z;
     float junction=smoothstep(.01,1.36,i.surface.w);
     float major=step(6.99,lanewidth);
     float trackOffset=abs(lateral)-lanewidth*.5;
     float wheelDist=abs(trackOffset)-.825;
     if(major>.5)wheelDist=abs(abs(trackOffset)-lanewidth*.25)-.825;
     float grooves=exp2(-rrSq(wheelDist)*5.45)*junction;
     float dust=smoothstep(-1.1,.07,verge+fray*1.65)*(.37+macro.b*.56);
     float2 rockUV=q*.191;
     float2 spinUV=rotateGround(q*.0737);
     float3 chips=tex2D(_RoadTex,rockUV).rgb;
     float3 old=tex2D(_Second,spinUV).rgb;
     float3 mixTone=chips*float3(.862,.935,1.032);
     float grain=chips.g-.34;
     float4 film=rrNoise(q*.357+macro.gr);
     float weathered=smoothstep(.29,.78,macro.b*.51+broad.a*.49);
     float patch=0;
     if(_RRQuality>.5){
      float2 cell=q/float2(5,7.5)+fray*.17;
      float2 panel=abs(frac(cell)-.5);
      float id=rrHash(floor(cell));
      patch=step(.925,id)*(1-smoothstep(.19,.207,max(panel.x*1.48,panel.y)));
      float3 relief=tex2D(_RoadRelief,rockUV).rgb;
      roadFine=relief.rg*2-1;
     }
     float3 tar=old*float3(.869,.946,1.011);
     tar*=.86+.19*macro.r+grain*.39;
     float3 asphalt=lerp(mixTone,tar,.17+weathered*.46);
     asphalt*=1.01+(.08*film.g-.04)-major*.094-.158*patch-grooves*(.054+rainfall*.144);
     asphalt*=.86+macro.g*.16+broad.x*.063;
     float3 gravel=tex2D(_Gravel,rotateGround(q)*.223).rgb*float3(.935,.896,.805);
     asphalt=lerp(asphalt,gravel,dust*.33*(1-town));
     float dash=1-smoothstep(.167,.20,abs(frac(station/12)-.5));
     float center=lerp(band(lateral,.081)*dash,band(abs(lateral)-.145,.062),major)*junction;
     float sep=band(abs(lateral)-lanewidth*.5,.074)*dash*major*junction;
     float outside=band(verge+.428,.084)*(1-apron);
     float wear=saturate(.945+.43*grain-.35*smoothstep(.60,.74,film.x+.27*grain)-.136*patch);
     // Paired stop bars and a pedestrian crossing before a city intersection.
     float crossing=town*band(i.surface.w-3.8,1.52)*step(.01,lanewidth);
     float stripes=crossing*band(frac(lateral*.922)-.5,.255);
     stripes=max(stripes,town*band(i.surface.w-6.37,.158)*smoothstep(.08,.26,lateral));
     stripes*=1-smoothstep(-1.26,-.59,verge);
     center*=1-crossing;sep*=1-crossing;
     asphalt=lerp(asphalt,lerp(float3(.935,.857,.638),float3(1,.737,.296),major),center*wear);
     asphalt=lerp(asphalt,float3(.928,.934,.924),max(max(sep,outside),stripes)*wear);
     float unsealed=smoothstep(.15,.85,i.lane.w);
     float3 dirt=gravel*(.91+film.r*.14)*(1-.157*grooves);
     asphalt=lerp(asphalt,dirt,unsealed);
     float3 slab=tex2D(_Walk,q*.233).rgb*float3(1.05,1.079,1.13);
     float2 seams=abs(frac(q*.536+.5)-.5);
     slab*=1-.245*band(min(seams.x,seams.y),.0064);
     float3 shoulder=lerp(gravel,slab,town);
     float curb=band(verge-.153,.155)*town;
     shoulder=lerp(shoulder,slab*1.24,curb);
     shoulder*=1-.34*band(verge-.008,.055)*town;
     shoulder=lerp(shoulder,slab*.794,apron);
     float3 pavement=lerp(shoulder,asphalt,road);
     if(_RRQuality>.5){
      float2 fine=tex2D(_RoadMicro,rockUV).rg;
      pavement*=lerp(1,.84+.213*fine.r,road);
      rough=lerp(rough,fine.g-.088,road);
     }
     float pool=0;
     if(rainfall>.01){
      float2 bank=rrNoise(q*1.43).ba;
      float channel=rrNoise(rotateGround(q)*float2(.45,8.3)).b;
      float poolField=film.a*.25+macro.x*.22+film.y*.13+broad.r*.12+bank.x*.129+bank.y*.086+channel*.065;
      pool=smoothstep(.547,.599,poolField-.056*grooves+.063*grain);
     }
     water=rainfall*(.306+.65*pool)*street*(1-.39*unsealed);
     n=normalize(n+float3(roadFine.x,0,roadFine.y)*road*.5*(1-.88*water));
     pavement*=1-rainfall*(.22+water*.143);
     rough=lerp(rough,.091,water);
     albedo=lerp(albedo,pavement,street);
     reflectivity=street*(.151+rainfall*.38+water*.42)*(1-unsealed*.65);
    }
    #else
    albedo=natural(p,n,macro,broad,dist,i.bank);
    #endif
    #ifdef RR_AERODROME
    rrApron(p.xz,macro.bg,rainfall,albedo,reflectivity,rough,water);
    #endif
    [branch] if(min(i.scree.x,i.scree.y)<.999){
     float path=i.scree.x*31.875;
     float weathering=i.scree.y;
     float2 activeUv=q+float2(p.y*.61,p.y*.124);
     float3 stone=tex2D(_Rock,activeUv*.113).rgb;
     float3 layer=tex2D(_Rock,activeUv.yx*.039+p.y*float2(.023,.016)).rgb;
     float3 rock=lerp(stone,layer,.364+macro.b*.2)*float3(1.027,1.107,1.132);
     float3 clay=tex2D(_Sand,q*.183).rgb*float3(.944,.857,.716);
     float banding=sin(p.y*3.12+macro.a*2.2+dot(q,float2(.027,.039)));
     rock*=.847+.086*banding+.17*macro.r;
     float slope=smoothstep(.736,.931,n.y);
     float3 chalk=lerp(rock,clay*(.618+.198*macro.b),slope*.774);
     float track=1-smoothstep(5.41,6.81,path+.51*macro.a);
     float tire=1-smoothstep(.96,1.418,abs(path-3.38));
     float3 dirt=lerp(clay*float3(.965,.916,.893),stone,.21);
     dirt*=.844-.13*tire-.12*macro.g;
     float3 pit=lerp(chalk,dirt,track)*(.88+.22*broad.g);
     float patch=max(1-weathering,track)*(1-road);
     albedo=lerp(albedo,pit*(1-.21*rainfall),patch);
     reflectivity=max(reflectivity,patch*rainfall*.16);
    }
    float3 h=rrHeadlights(p,n);
    float3 illum=rrLining(p,n,rrIrradiance(n,l,s),indoor)+rrSquare(h)*1.9+rrPavementLight(p,n)+rrNearLight(p,n);
    float3 color=rrSquare(albedo)*illum;
    if(reflectivity>.001){
     float3 spec=rrSpec(n,v,l,rough,.038);
     color+=spec*rrSquare(_RRSolar.rgb)*s*reflectivity;
     if(rainfall>.01){
      float3 r=reflect(-v,n);
      if(_RRQuality>1.5){
       float2 cell=q*1.33;
       float stamp=frac(rrHash(floor(cell))+_Time.y*2.35);
       float2 rad=frac(cell)-.5;
       float ripple=sin((length(rad)-stamp*.43)*84)*(1-stamp)*(1-smoothstep(.024,.124,abs(length(rad)-stamp*.43)));
       r.xz+=rad*.16*ripple*water;
      }
      float3 env=rrReflection(normalize(r),rough*.86+.09);
      float fresnel=.041+.42*rr5(1-saturate(dot(v,n)));
      color+=rrSquare(env)*fresnel*reflectivity*(.22+.55*water);
     }
    }
    float3 result=rrGamma(color);
    if(_RRTailR.w+_RRTailL.w>0){
     float2 delta=p.xz-_RRHead.xy;
     float4 socket=dot(delta,float2(_RRHead.w,-_RRHead.z))<0?_RRTailL:_RRTailR;
     float2 rel=p.xz-socket.xz;
     float2 trail=float2(dot(rel,float2(_RRHead.w,-_RRHead.z)),dot(rel,_RRHead.zw)+.27);
     float shine=exp2(-dot(trail*float2(4,1.34),trail))*saturate(1-abs(p.y-socket.y+.7)*.62);
     result+=shine*float3(1,.052,.009)*socket.w*(.155+.403*rainfall+.092*_RRClimate.x);
    }
    // Alpha is the complement of the film depth on an opaque receiver.
    // The lens pass consumes it before compositing the HUD.
    return float4(rrFog(rrTone(result),v,dist),1-saturate(water));
   }
   ENDCG
  }
  UsePass "Valdoria/Paint/SHADOWCASTER"
 }
}
