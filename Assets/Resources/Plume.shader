Shader "Valdoria/Plume" {
 Properties{_Streak("Type",Float)=0}
 SubShader{
 Tags{"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
 Blend SrcAlpha OneMinusSrcAlpha
 Cull Off ZWrite Off
 Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Streak;
 struct Vertex{float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 struct Pixel{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 Pixel vert(Vertex v){Pixel o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
 fixed4 frag(Pixel i):SV_Target{
  float2 p=i.uv*2-1;
  float alpha=saturate(1-dot(p,p));
  if(_Streak>.5)alpha=smoothstep(0,.11,i.uv.x)*smoothstep(0,.11,1-i.uv.x)*(.49+.51*step(.37,frac(i.uv.y*4+abs(p.x)*.94)));
  return fixed4(i.color.rgb,i.color.a*alpha);
 }
 ENDCG
 }
 }
}
