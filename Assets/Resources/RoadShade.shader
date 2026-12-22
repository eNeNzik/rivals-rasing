Shader "Valdoria/Contact" {
 SubShader{
  Tags{"Queue"="Transparent-45" "RenderType"="Transparent"}
  Blend DstColor Zero
  ZWrite Off Cull Off Offset -1,-1
  Pass{
   CGPROGRAM
   #pragma target 3.5
   #pragma multi_compile_instancing
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct vtx {float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct pixel {float4 pos:SV_POSITION;float3 at:TEXCOORD0;};
   pixel vert(vtx p){
    UNITY_SETUP_INSTANCE_ID(p);
    pixel o;o.pos=UnityObjectToClipPos(p.vertex);
    float3 d=mul(unity_ObjectToWorld,p.vertex).xyz-_WorldSpaceCameraPos;
    o.at=float3(p.vertex.xz,1-smoothstep(43,96,length(d)));return o;
   }
   float4 frag(pixel i):SV_Target{
    float2 uv=abs(i.at.xy);
    float2 q=max(0,uv-float2(.34,.45));
    float sh=(1-smoothstep(.102,.566,length(q*float2(1.07,1.27))));
    float wheel=1-smoothstep(.026,.258,length((uv-float2(.516,.488))*float2(.95,1.86)));
    float strength=(sh*.678+wheel*.295)*i.at.z;
    return float4(1-strength,1-strength*.981,1-strength*.927,1);
   }
   ENDCG
  }
 }
}