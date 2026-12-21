Shader "Valdoria/Breakers" {
Properties {_MainTex ("Ripple",2D)="gray"{}}
SubShader{
 Tags {"Queue"="Transparent-20" "RenderType"="Transparent"}
 Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _SunDir;
 struct Out { float4 pos:SV_POSITION;float3 w:TEXCOORD0;float distance:TEXCOORD1; };
 Out vert(appdata_base v){
  Out o;float3 p=v.vertex.xyz;
  float t=_Time.y;
  float d=v.texcoord.x;
  p.y+=.073*sin(p.x*.75+p.z*.091-t*1.7)+.041*cos(p.z*.41-t*1.5)+.11*sin(.24*p.x-t*.83)*saturate(d/40);
  o.pos=UnityObjectToClipPos(float4(p,1));o.w=p;o.distance=d;return o;
 }
 fixed4 frag(Out i):SV_Target{
  float2 p=i.w.xz;float t=_Time.y;float d=i.distance;
  float2 uv=p*float2(.081,.036);
  float2 w=tex2D(_MainTex,uv-float2(t*.044,t*.012)).rg;
  float2 b=tex2D(_MainTex,uv.yx*1.81+float2(.016,-.023)*t).gr;
  float2 ripple=w+b-1;
  float3 v=normalize(_WorldSpaceCameraPos-i.w);
  float rough=saturate(1-length(_WorldSpaceCameraPos-i.w)/275);
  float3 n=normalize(float3(.054*sin(p.x*.75+p.y*.091-t*1.7+ripple.y*3)*rough+ripple.x*.37,1,.047*cos(p.y*.41-t*1.5+p.x*.181+ripple.x*3)*rough+ripple.y*.32));
  float3 r=reflect(-v,n);
  float edge=pow(1-saturate(dot(v,n)),4);
  float deep=smoothstep(2,65,d);
  float3 c=lerp(float3(.055,.69,.655),float3(.022,.235,.326),deep);
  c+=.067*sin(d*.64+ripple.x*5+t*1.5)*exp(-abs(d)*.078)+.064*ripple.y;
  c=lerp(c,unity_FogColor.rgb*.87,.46*edge);
  float sparkle=pow(saturate(dot(normalize(_SunDir.xyz),r)),280);
  c+=sparkle*float3(1,.84,.63);
  float swash=d+1.02*sin(t*1.4+p.y*.134)+ripple.y*1.92+.33*sin(1.7*p.y);
  float streak=pow(saturate(.5+.5*cos(swash*.99+t*1.9)),7);
  float foam=saturate((1-smoothstep(.02,1.53,abs(swash-.41)))+streak*exp(-abs(d)*.13)*.54);
  c=lerp(c,float3(.95,.985,.963),foam*saturate(.83+ripple.x*1.2));
  c=lerp(c,unity_FogColor.rgb,smoothstep(310,1570,length(_WorldSpaceCameraPos-i.w)));
  return float4(c,saturate(smoothstep(-1.25,2.8,swash)*.36+smoothstep(1,23,d)*.73+foam*.72+sparkle));
 }
 ENDCG
 }
}
}
