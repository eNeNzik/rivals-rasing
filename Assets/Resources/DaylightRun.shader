Shader "Valdoria/Running lights" {
 SubShader {
  Tags {"Queue"="Transparent+86" "RenderType"="Transparent"}
  ZTest LEqual ZWrite Off Cull Off Blend One One
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _RRClimate;
   float _RRQuality;
   struct Out {float4 p:SV_POSITION;float2 corner:TEXCOORD0;float4 color:TEXCOORD1;};
   Out vert(appdata_full v){
    Out o;
    float3 center=UnityObjectToViewPos(v.vertex);
    float d=max(0,-center.z);
    float3 relative=normalize(_WorldSpaceCameraPos-v.vertex.xyz);
    float facing=saturate(dot(v.normal,relative));
    float head=v.texcoord.z;
    float fog=_RRClimate.w;
    float width=lerp(.52,.764,head)+min(1.64,d*.0104);
    width*=1+fog*.78;
    center.z+=min(.093,.031*d);
    center.xy+=v.texcoord.xy*width;
    o.p=mul(UNITY_MATRIX_P,float4(center,1));
    float reach=(_RRQuality<.5?102:(_RRQuality<1.5?171:263))*(1-.42*fog);
    float peak=smoothstep(.38,1,facing);
    float gain=(.053*smoothstep(.086,.26,facing)+.947*peak*peak)*smoothstep(1.27,4.21,d);
    float haze=1-smoothstep(reach*.51,reach,d);
    o.color=float4(v.color.rgb*(gain*haze),head);
    o.corner=v.texcoord.xy;
    return o;
   }
   float4 frag(Out i):SV_Target{
    float r2=dot(i.corner,i.corner);
    float bulb=exp2(-294*r2)*.94;
    float halo=saturate(1-r2)/(1+32*r2);
    float glint=exp2(-abs(i.corner.y)*65)*(1-smoothstep(.03,.98,abs(i.corner.x)));
    float power=bulb+.625*halo+glint*(.107+.109*i.color.a);
    return float4(i.color.rgb*power,0);
   }
   ENDCG
  }
 }
}
