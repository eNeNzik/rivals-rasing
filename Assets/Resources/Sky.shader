Shader "Valdoria/Sky" {
Properties { _Tint ("Light",Color)=(1,1,1,1) }
SubShader { Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
Cull Off ZWrite Off
Pass { CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float4 _Tint,_SunDir;
struct v2f {float4 pos:SV_POSITION;float3 ray:TEXCOORD0;};
v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.ray=v.vertex.xyz;return o;}
float hash(float2 p){return frac(sin(dot(p,float2(123.1,341.7)))*4421.87);}
float noise(float2 uv){float2 p=floor(uv),q=frac(uv);q=q*q*(3-2*q);return lerp(lerp(hash(p),hash(p+float2(1,0)),q.x),lerp(hash(p+float2(0,1)),hash(p+1),q.x),q.y);}
fixed4 frag(v2f i):SV_Target{
float3 d=normalize(i.ray);float h=max(d.y,0);
float2 p=d.xz/(h+.08)*1.9+_Time.x*.035;
float cl=noise(p)*.5+noise(p*2)*.3+noise(p*5)*.15+noise(p*14)*.05;
float a=max(0,dot(d,normalize(_SunDir.xyz)));
float3 c=lerp(float3(1,.836,.67),float3(.13,.49,.79),pow(saturate(h*1.7),.55));
c=lerp(c,float3(.98,.97,.95),smoothstep(.54,.75,cl)*smoothstep(.025,.18,h)*.81);
return float4((c+float3(1,.78,.48)*(pow(a,10)*.36+pow(a,250)*.6+smoothstep(.9996,.99985,a)))*_Tint.rgb,1);
}
ENDCG }
}}
