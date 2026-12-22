Shader "Valdoria/Arc" {
 SubShader {
 Tags {"Queue"="Transparent+2" "RenderType"="Transparent" "IgnoreProjector"="True"}
 Blend SrcAlpha One Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct attr {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
 struct vary {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
 vary vert(attr v){vary o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
 fixed4 frag(vary i):SV_Target{
  float2 p=abs(i.uv*2-1);
  return float4(i.color.rgb+float3(.6,.341,.146)*smoothstep(.66,.87,i.uv.y),i.color.a*(1-smoothstep(.06,.995,p.x))*(1-p.y*p.y));
 }
 ENDCG
 }
 }
}