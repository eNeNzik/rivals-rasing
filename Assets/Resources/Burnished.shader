Shader "Valdoria/Burnished floor" {
 Properties {
  _Stone ("Aggregate",2D)="white"{}
  _Floor ("Worked concrete",2D)="white"{}
 }
 SubShader {
  Tags {"RenderType"="Opaque" "Queue"="Geometry+2"}
  Pass {
   Tags {"LightMode"="ForwardBase"}
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   #include "../ValdoriaLight.cginc"
   sampler2D _Stone,_Floor,_BayMirror;
   float _FloorCoat;
   float4x4 _BayVP;
   struct Out {
    float4 pos:SV_POSITION;
    float3 p:TEXCOORD0;
   };
   Out vert(appdata_base v){
    Out o;
    o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.pos=UnityObjectToClipPos(v.vertex);
    return o;
   }
   float edgeMask(float d,float s,float aa){return 1-smoothstep(s,s+aa,abs(d));}
   float4 frag(Out i):SV_Target{
    float2 q=i.p.xz;
    float r=length(q);
    float aa=max(fwidth(r),.001);
    float3 v=normalize(_WorldSpaceCameraPos-i.p);
    float3 stone=tex2D(_Stone,q*.238).rgb;
    float3 deck=tex2D(_Floor,(q.xy+float2(q.y,-q.x)*.23)*.111).rgb;
    float3 c=lerp(float3(.241,.254,.275),float3(.386,.403,.421),smoothstep(3.67,3.685,r));
    float2 gap=abs(frac((q+1.22)/2.44)-.5)*2.44;
    float joint=min(gap.x,gap.y);
    c*=1-.58*edgeMask(joint,.004,aa)*step(3.69,r);
    c*=.741+deck.g*.278+stone.r*.234;
    c*=.817+.183*smoothstep(.0,.21,joint+.26*step(r,3.68));
    float seam=edgeMask(r-3.601,.098,aa);
    c=lerp(c,float3(.069,.079,.092),seam);
    float rim=edgeMask(r-3.486,.012,aa)+edgeMask(r-3.711,.017,aa);
    c=lerp(c,float3(.625,.636,.659),saturate(rim));
    float turn=atan2(q.x,q.y)/6.283185+.5;
    float teeth=smoothstep(.741,.802,frac(turn*88.001));
    float strip=edgeMask(r-3.601,.032,aa);
    float3 chalk=float3(.824,.785,.668);
    float3 copper=float3(.981,.259,.057);
    float worn=saturate((.84-deck.r*.87+stone.r)*1.38);
    float2 tile=abs(q);
    float maxD=max(tile.x,tile.y);
    float chevron=edgeMask(tile.x-4.109,.204,aa)*step(tile.y,4.029)*step(.435,frac((tile.y-tile.x*.48)*2.009));
    float hazard=edgeMask(tile.y-4.756,.031,aa)*step(tile.x,4.32)*step(2.065,tile.x);
    c=lerp(c,chalk,worn*saturate(hazard+edgeMask(tile.x-4.383,.032,aa)*step(tile.y,4.77)));
    c=lerp(c,copper,worn*saturate(.831*chevron+edgeMask(maxD-9.766,.064,aa)));
    float b=abs(tile.x-tile.y);
    // Breaking up the surface around drains keeps equipment grounded.
    float drain=edgeMask(tile.y-5.212,.137,aa)*step(tile.x,4.466);
    float slots=smoothstep(.36,.53,abs(frac(q.x*12)-.5))*step(abs(tile.y-5.212),.109);
    c=lerp(c,float3(.116,.121,.125)+.308*slots,drain);
    float3 reflection=rrReflection(reflect(-v,float3(0,1,0)),.38);
    float falloff=1-smoothstep(8.03,13.64,maxD);
    float light=exp2(-.022*r*r)+falloff*.226;
    float ao=.78+.22*falloff;
    float3 view=float3(.278,.334,.402)+float3(.571,.553,.493)*light;
    view+=float3(.253,.131,.039)*exp2(-.84*abs(tile.x-11.226))*saturate(1-tile.y*.085);
    float3 base=rrSquare(c)*view*ao;
    if(_FloorCoat>.01&&_PaintProbe>.5){
     float4 uv=mul(_BayVP,float4(i.p,1));
     float2 st=uv.xy/max(.01,uv.w)*.5+.5;
     float2 offset=stone.gb-deck.rb;
     st+=offset*.0047;
     float rough=lerp(2.55,3.89,smoothstep(1,5.3,r))+.419*offset.x+seam*.451;
     reflection=tex2Dlod(_BayMirror,float4(st,0,rough)).rgb;
    }
    float3 reflected=rrSquare(reflection);
    float factor=(.042+.28*rr5(1-saturate(v.y)))*(.46+.76*deck.g)*(.69+.36*light);
    float3 result=lerp(base,reflected,factor);
    result+=rrSquare(lerp(copper,float3(.931,.981,1),teeth*.234))*strip*(.66+.33*teeth);
    float contact=exp2(-.74*rrSq(q.x)-.184*rrSq(q.y));
    result*=1-.55*contact;
    return float4(rrTone(rrGamma(result)),1);
   }
   ENDCG
  }
 }
}
