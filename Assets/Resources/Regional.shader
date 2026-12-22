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
   #pragma multi_compile_local _ RR_PAVEMENT
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   #include "AutoLight.cginc"
   #include "../ValdoriaLight.cginc"
   sampler2D _RoadTex,_Second,_RoadRelief,_RoadMicro,_Walk,_Gravel,_Sand;
   sampler2D _Meadow,_Heather,_Rock,_RockRelief,_Snow;
   struct v2f {
    float4 pos:SV_POSITION;
    float3 world:TEXCOORD0;
    float3 normal:TEXCOORD1;
    float4 surface:TEXCOORD2;
    float4 lane:TEXCOORD3;
    SHADOW_COORDS(4)
   };
   v2f vert(appdata_full v){
    v2f o;o.pos=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.normal=UnityObjectToWorldNormal(v.normal);
    o.surface=v.texcoord;o.lane=v.texcoord1;
    TRANSFER_SHADOW(o);return o;
   }
   float2 rotateGround(float2 uv){return float2(.8*uv.x-.6*uv.y,.6*uv.x+.8*uv.y);}
   float band(float x,float width){
    float pixel=clamp(fwidth(x)*.55,.008,.64);
    return (1-smoothstep(width-pixel,width+pixel,abs(x)))*saturate(1.91*width/pixel);
   }
   float3 natural(float3 p,inout float3 n,float4 macro,float4 broad,float dist){
    float2 uv=p.xz;
    float speck=rrNoise(uv*.187).a;
    float alt=p.y+20*(broad.z-.5)+8*macro.g+3*speck;
    float slope=saturate((1-n.y)*6+macro.b*.38-.12);
    float dry=smoothstep(.34,.72,broad.x*.56+macro.x*.24+broad.w*.20);
    float3 sodSample=tex2D(_Meadow,uv*.297).rgb;
    float3 moorSample=tex2D(_Heather,rotateGround(uv*.028)).rgb;
    float mult=dot(sodSample,float3(1.06,1.52,.1))+.114;
    mult=lerp(mult,moorSample.g*2.1+.19,.35+smoothstep(55,310,dist)*.53);
    float3 fresh=lerp(float3(.232,.344,.161),float3(.499,.603,.307),broad.y*.62+macro.r*.17+speck*.21);
    float3 sod=lerp(fresh,float3(.659,.566,.313),dry*.437);
    sod=lerp(sod,float3(.274,.356,.221),smoothstep(103,217,alt)*.58);
    float3 grass=sod*mult*(.74+.25*broad.g+.19*macro.a+.11*speck);
    float stone=smoothstep(.37,.86,slope+max(0,alt-146)*.0067);
    if(stone>.002){
     float2 u=rotateGround(uv*.097)+p.y*float2(.036,.071);
     float3 rock=tex2D(_Rock,u).rgb*float3(.829,1.0,1.135);
     rock*=.9+.27*macro.g;
     grass=lerp(grass,rock,stone);
     if(_RRQuality>.5){
      float2 facets=tex2D(_RockRelief,u).rg*2-1;
      n=normalize(n+float3(facets.x,0,facets.y)*.64*stone);
     }
    }
    float snow=smoothstep(205,248,alt)*(1-smoothstep(.16,.68,1-n.y));
    if(snow>.01)grass=lerp(grass,tex2D(_Snow,uv*.102).rgb*float3(1.076,1.12,1.17),snow);
    float sand=1-smoothstep(-1155,-1116,p.x+sin(p.z*.064)*6+macro.r*9);
    if(sand>.001){
     float3 strand=tex2D(_Sand,uv*.164).rgb*float3(1.22,1.19,1.12);
     strand*=.66+.34*smoothstep(-.33,.84,p.y+speck*.11);
     float foam=sin(p.z*.22+_Time.y)+.4*sin(p.z*1.3)+sin(_Time.y*1.7);
     float wash=1-smoothstep(.01,.088,abs(p.y+.52+foam*.055));
     strand=lerp(strand,float3(.8,.85,.84),wash*.43);
     strand=lerp(strand,float3(.033,.315,.344),smoothstep(.68,3.9,-p.y));
     grass=lerp(grass,strand,sand);
    }
    return grass*(1-_Rain*.145);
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
    float s=SHADOW_ATTENUATION(i);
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
    if(street<.999)albedo=natural(p,n,macro,broad,dist);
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
     asphalt*=1.01+(.08*film.g-.04)-major*.094-.158*patch-grooves*(.054+_Rain*.144);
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
     if(_Rain>.01){
      float2 bank=rrNoise(q*1.43).ba;
      float channel=rrNoise(rotateGround(q)*float2(.45,8.3)).b;
      float poolField=film.a*.25+macro.x*.22+film.y*.13+broad.r*.12+bank.x*.129+bank.y*.086+channel*.065;
      pool=smoothstep(.547,.599,poolField-.056*grooves+.063*grain);
     }
     water=_Rain*(.306+.65*pool)*street*(1-.39*unsealed);
     n=normalize(n+float3(roadFine.x,0,roadFine.y)*road*.5*(1-.88*water));
     pavement*=1-_Rain*(.22+water*.143);
     rough=lerp(rough,.091,water);
     albedo=lerp(albedo,pavement,street);
     reflectivity=street*(.151+_Rain*.38+water*.42)*(1-unsealed*.65);
    }
    #else
    albedo=natural(p,n,macro,broad,dist);
    #endif
    float3 h=rrHeadlights(p,n);
    float3 illum=rrIrradiance(n,l,s)+rrSquare(h)*1.9+rrPavementLight(p,n);
    float3 color=rrSquare(albedo)*illum;
    if(reflectivity>.001){
     float3 spec=rrSpec(n,v,l,rough,.038);
     color+=spec*rrSquare(_RRSolar.rgb)*s*reflectivity;
     if(_Rain>.01){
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
    if(_RRCar.z+_RRCar.w>0){
     float2 to=p.xz-_RRHead.xy;
     float2 trail=float2(abs(dot(to,float2(_RRHead.w,-_RRHead.z)))-.67,dot(to,_RRHead.zw)+2.61);
     float shine=exp2(-dot(trail*float2(4,1.34),trail))*saturate(1-abs(p.y-_RRCar.x)*.39);
     result+=shine*(float3(.14,.43,1)*_RRCar.z+float3(1,.052,.009)*_RRCar.w)*(.41+.59*_Rain);
    }
    return float4(rrFog(rrTone(result),v,dist),1);
   }
   ENDCG
  }
  UsePass "Valdoria/Paint/SHADOWCASTER"
 }
}
