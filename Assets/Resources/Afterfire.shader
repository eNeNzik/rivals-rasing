Shader "Valdoria/Burning gas" {
 SubShader {
  Tags{"Queue"="Transparent+6" "RenderType"="Transparent" "IgnoreProjector"="True"}
  ZWrite Off Blend SrcAlpha One Cull Off
  Pass{
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "../ValdoriaLight.cginc"
   struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Pixel {float4 screen:SV_POSITION;float2 uv:TEXCOORD0;float wobble:TEXCOORD1;};
   Pixel vert(Input i){
    UNITY_SETUP_INSTANCE_ID(i);
    float phase=_Time.y*42.7+dot(unity_ObjectToWorld._m03_m13_m23,float3(1.13,.61,.63));
    float z=i.uv.y;
    i.vertex.y+=z*z*(1.12+.48*sin(phase-21*z));
    i.vertex.x+=z*.285*cos(phase*1.17-z*16);
    Pixel o;o.screen=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.wobble=phase;
    return o;
   }
   half4 frag(Pixel i):SV_Target{
    float z=i.uv.y;
    float4 gas=rrNoise(i.uv*float2(6,11)+float2(.57*i.wobble,-i.wobble*.85));
    float cell=.85+.15*sin(z*30.0-1.04+gas.r*1.38);
    float axis=abs(i.uv.x*2-1)*(.787+.429*gas.g);
    float beam=saturate((1-z)*.527+.194*gas.r+z*(1-z)*.76-axis*.978);
    float core=smoothstep(.21,.483,beam)*cell*(1-smoothstep(.09,.573,z));
    float3 plasma=lerp(float3(.064,.387,1),float3(.139,.087,.594),saturate(z*1.64));
    plasma=lerp(plasma,float3(.329,.767,1),core);
    plasma=lerp(plasma,float3(1,.39,.117),smoothstep(.51,.856,z)*smoothstep(.52,.78,gas.b));
    return half4(plasma,saturate((beam*.79+core*.36)*(1.135-z))*smoothstep(.002,.098,1-z));
   }
   ENDCG
  }
 }
}