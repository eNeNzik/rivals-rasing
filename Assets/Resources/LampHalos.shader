Shader "Valdoria/Lamp optics" {
 SubShader {
  Tags { "Queue"="Transparent+85" "RenderType"="Transparent" }
  ZWrite Off ZTest LEqual Cull Off Blend One One
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _RRClimate;
   struct Out {float4 p:SV_POSITION;float2 corner:TEXCOORD0;float3 color:COLOR;};
   Out vert(appdata_full v){
    Out o;
    float3 center=UnityObjectToViewPos(v.vertex);
    float d=max(0,-center.z);
    float width=(.79+min(1.24,d*.012))*(1+_RRClimate.w*.64);
    center.xy+=v.texcoord.xy*width;
    center.z+=min(.67,d*.1);
    o.p=mul(UNITY_MATRIX_P,float4(center,1));
    float gain=saturate(_RRClimate.x+.64*_RRClimate.y+.32*_RRClimate.z+.54*_RRClimate.w);
    o.color=v.color.rgb*(gain*(1-smoothstep(138,415,d)));
    o.corner=v.texcoord.xy;
    return o;
   }
   float4 frag(Out i):SV_Target{
    float r2=dot(i.corner,i.corner);
    float bulb=exp2(-108*r2)*.82;
    float halo=saturate(1-r2)/(1+31*r2);
    float flare=exp2(-abs(i.corner.y)*67)*(1-smoothstep(.13,.94,abs(i.corner.x)));
    return float4(i.color*(bulb+.342*halo+.116*flare),1);
   }
   ENDCG
  }
 }
}
