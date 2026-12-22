Shader "Valdoria/Course Paint" {
 Properties { _Ribbon("Half size, time and proximity",Vector)=(5.88,5.88,0,0) _Kind("Layout",Float)=0 }
 SubShader {
  Tags { "Queue"="Transparent-14" "RenderType"="Transparent" "IgnoreProjector"="True" }
  ZWrite Off Cull Off Offset -1,-1
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   #include "../ValdoriaLight.cginc"
   float4 _Ribbon;
   float _Kind;
   struct v2f {float4 pos:SV_POSITION;float3 worldP:TEXCOORD0;float2 mat:TEXCOORD1;};
   v2f vert(appdata_base v){
    v2f o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.mat=v.texcoord.xy*_Ribbon.xy;
    o.worldP=mul(unity_ObjectToWorld,v.vertex).xyz;
    return o;
   }
   float stroke(float x,float halfWidth,float aa){
    return 1-smoothstep(halfWidth-aa,halfWidth+aa,abs(x));
   }
   float4 frag(v2f i):SV_Target {
    float t=_Ribbon.z,focus=_Ribbon.w;
    float2 p=i.mat;
    float3 ray=_WorldSpaceCameraPos-i.worldP;
    float dist=max(length(ray),.001);
    float3 mint=float3(.127,1,.759),pearl=float3(.927,1,.996);
    float3 rgb;
    float alpha=0;
    if(_Kind==1){
     // Filter the checker cells in road space before the horizon becomes
     // sub-pixel. The near edge is retroreflective in rain and darkness.
     float2 cell=p/.449;
     float2 grad=max(fwidth(cell),.0008);
     float2 halfTone=smoothstep(.5-grad*.25,.5+grad*.25,abs(frac(cell*.5)*2-1));
     float value=abs(halfTone.x-halfTone.y);
     value=lerp(value,.5,smoothstep(.69,1.6,max(grad.x,grad.y)));
     float y=abs(p.y);
     float aa=max(.002,fwidth(y)*.73);
     float check=stroke(p.y,.898,aa);
     float border=stroke(y-1.009,.074,aa);
     float running=abs(frac(p.x*.227-t*1.25)-.5);
     float flash=stroke(y-1.21,.047,aa)*lerp(.18,1,step(running,.31));
     float3 base=lerp(float3(.044,.071,.097),pearl*.97,value);
     rgb=lerp(base,mint,step(.93,y));
     rgb=lerp(rgb,pearl,.47*flash);
     alpha=saturate(check*.965+border+flash*.92)*focus;
     rgb*=1-.125*_RRClimate.x+.065*_Rain;
    }else if(_Kind==2){
     float s=1-(1-t)*(1-t);
     float d=focus>.5?abs(p.y):length(p);
     float r=focus>.5?lerp(.07,1.838,s):lerp(2.33,5.46,s);
     float aa=max(.018,fwidth(d)*.72);
     float head=stroke(d-r,.102,aa);
     float wake=stroke(d-r+.28,.413,aa+.266);
     float fade=1-smoothstep(.18,1,t);
     alpha=fade*saturate(.96*head+.68*wake+.39*stroke(d-r+.73,.037,aa));
     rgb=lerp(mint,pearl,head);
    }else{
     float d=length(p);
     float aa=max(.004,.68*fwidth(d));
     float a=atan2(p.x,p.y+.000001)/6.2831853+.5;
     float cycle=frac(a*2-t*.8125);
     float compass=abs(frac(a*4+.5)-.5);
     float trail=pow(cycle,4);
     float ring=stroke(d-2.386,.098+min(.128,aa*.64),aa);
     float outside=stroke(d-2.733,.039,aa)*smoothstep(.12,.2,compass);
     float needle=stroke(d-2.82,.235,aa)*stroke(compass,.031,.017);
     float trace=stroke(d-2.15,.041,aa)*step(.35,cycle);
     float halo=stroke(d-2.4,.269,.37)*(.148+.23*trail);
     float wash=(1-smoothstep(1.85,2.38,d))*(.05+.082*focus);
     alpha=saturate(halo+wash+ring+outside*.86+needle+trace*.67);
     rgb=lerp(mint,pearl,saturate(.08+.89*trail+needle));
    }
    alpha*=1-smoothstep(119,235,dist);
    clip(alpha-.003);
    return float4(rrFog(rgb,ray/dist,dist),alpha);
   }
   ENDCG
  }
 }
}
