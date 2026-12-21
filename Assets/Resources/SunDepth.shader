Shader "Valdoria/SunDepth" {
 SubShader { Pass {
 Cull Off ZWrite On
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct Out {float4 clip:SV_POSITION; float z:TEXCOORD0;};
 Out vert(appdata_base v){
  Out o;o.clip=UnityObjectToClipPos(v.vertex);o.z=-UnityObjectToViewPos(v.vertex).z/640.;return o;
 }
 float frag(Out i):SV_Target{return i.z;}
 ENDCG
 } }
}
