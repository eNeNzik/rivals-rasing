Shader "Valdoria/Dials" {
 Properties {_MainTex("Atlas",2D)="white"{} _Font("Glyphs",Float)=0 _HudAlpha("Exit HUD opacity",Float)=1}
 SubShader { Tags {"Queue"="Overlay"} Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 Pass {CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_local _ RR_EXIT_HUD
 #pragma multi_compile_local _ RR_TAG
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
 #ifdef RR_TAG
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 float4 _TagProbe;
 float TagVisible(float dx){
  float2 uv=saturate(_TagProbe.xy+float2(dx*_TagProbe.w,0));
  return step(_TagProbe.z,LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv)));
 }
 #endif
 fixed4 frag(pos i):SV_Target {
  #ifdef RR_TAG
  // Test the visible chassis, not the sky behind the text. A narrow
  // lamp covering one sample should not hide the whole name.
  clip(TagVisible(0)+TagVisible(-1)+TagVisible(1)-1.5);
  #endif
  fixed4 c=tex2D(_MainTex,i.uv);if(_Font>0)c.rgb=1;return i.color*c;}
 ENDCG }
 }
}
