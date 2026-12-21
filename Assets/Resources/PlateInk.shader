Shader "Valdoria/PlateInk"{
 Properties { _MainTex("Font",2D)="white"{} }
 SubShader{
 Tags { "Queue"="AlphaTest+10" "RenderType"="TransparentCutout" }
 Pass{
 Cull Off ZTest LEqual ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct v{float4 vertex:POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;};
 struct o{float4 pos:SV_POSITION;fixed4 c:COLOR;float2 uv:TEXCOORD0;};
 o vert(v i){o a;a.pos=UnityObjectToClipPos(i.vertex);a.c=i.color;a.uv=i.uv;return a;}
 fixed4 frag(o i):SV_Target{return fixed4(i.c.rgb,i.c.a*tex2D(_MainTex,i.uv).a);}
 ENDCG
 }
 }
}
