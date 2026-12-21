Shader "Valdoria/Glazing" {
 Properties { _Damage("Stress",Float)=0 }
 SubShader {
 Tags { "Queue"="Transparent+15" "RenderType"="Transparent" }
 ZWrite Off Cull Back Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 samplerCUBE _EnvRoad;
 float _Damage,_Studio;
 struct In { float4 p:SV_POSITION;float3 world:TEXCOORD0;float3 norm:TEXCOORD1;float3 local:TEXCOORD2;};
 In vert(appdata_base v){In i;i.p=UnityObjectToClipPos(v.vertex);i.world=mul(unity_ObjectToWorld,v.vertex).xyz;i.norm=UnityObjectToWorldNormal(v.normal);i.local=v.vertex.xyz;return i;}
 fixed4 frag(In i):SV_Target{
 float3 v=normalize(_WorldSpaceCameraPos-i.world),n=normalize(i.norm),r=reflect(-v,n);
 float f=pow(1-saturate(dot(v,n)),3);
 float3 e=texCUBE(_EnvRoad,r).rgb;
 float3 col=lerp(float3(.044,.099,.128),e,.29+f*.57);
 float2 q=i.local.xy+float2(.25,-1.01)+float2(.17,.07)*i.local.z;
 float crack=abs(sin(atan2(q.y,q.x)*13+.19*sin(q.y*142+q.x*78)));
 col+=smoothstep(.32,.95,_Damage)*(.54*(1-smoothstep(.018,.091,crack))+.21*(1-smoothstep(.012,.056,abs(sin(87*length(q)+crack)))));
 return float4(col,.58+.38*f);
 }
 ENDCG
 }
 }
}
