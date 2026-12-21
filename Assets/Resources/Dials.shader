Shader "Valdoria/Dials" {
 Properties {_MainTex("Atlas",2D)="white"{} _Font("Glyphs",Float)=0 _HudAlpha("Exit HUD opacity",Float)=1}
 SubShader { Tags {"Queue"="Overlay"} Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 Pass {CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_local _ RR_EXIT_HUD
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Font,_HudAlpha;
 struct pos { float4 p:SV_POSITION; fixed4 color:COLOR;float2 uv:TEXCOORD0;};
 pos vert(appdata_full v){
  pos o;o.p=UnityObjectToClipPos(v.vertex);o.color=v.color;o.uv=v.texcoord.xy;
  #ifdef RR_EXIT_HUD
  o.color.a*=_HudAlpha;
  #endif
  return o;
 }
 fixed4 frag(pos i):SV_Target {fixed4 c=tex2D(_MainTex,i.uv);if(_Font>0)c.rgb=1;return i.color*c;}
 ENDCG }
 }
}
