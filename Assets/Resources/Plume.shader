Shader "Valdoria/Plume" {
 Properties{_Streak("Rubber",Float)=0 _Kind("Particle",Float)=0}
 SubShader{
 Tags{"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
 Blend SrcAlpha OneMinusSrcAlpha
 Cull Off ZWrite Off
 Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.5
 #include "UnityCG.cginc"
 #include "../ValdoriaLight.cginc"
 float _Streak,_Kind;
 struct Vertex{float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 struct Pixel{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;float3 world:TEXCOORD1;};
 Pixel vert(Vertex v){
  Pixel o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;
  o.world=mul(unity_ObjectToWorld,v.vertex).xyz;return o;
 }
 fixed4 frag(Pixel i):SV_Target{
  float2 p=i.uv*2-1;
  float alpha=saturate(1-dot(p,p));
  float3 c=i.color.rgb;
  if(_Streak>.5){
   float speck=rrNoise(i.world.xz*71).a;
   float contact=smoothstep(0,.084,i.uv.x)*smoothstep(0,.084,1-i.uv.x);
   float grooves=smoothstep(.057,.163,abs(frac(i.uv.x*5)-.5));
   float cut=step(.211,frac(i.uv.y*5+abs(p.x)*.777));
   alpha=contact*(.376+.34*grooves+.279*cut)*(.637+.513*speck);
   c*=.598+.467*_RRSkyLight.rgb;
  }else if(_Kind==1){
   float2 flow=float2(i.world.x*.642+i.world.z*.688,i.world.y);
   float3 torch=rrNoise(flow*float2(6,2)-_Time.y*float2(.03,4.7)).rgb;
   float3 flame=rrNoise(flow*float2(15,7)-_Time.y*float2(.63,5.9)).rgb;
   float rumble=dot(torch,float3(.427,.328,.245));
   float2 at=float2((p.x+(rumble-.5)*.51)*(1.29+.46*p.y),p.y*.89);
   float f=1-dot(at,at);
   float torn=flame.b*.53+rumble*.74+.32*torch.g-.88;
   float tongues=smoothstep(.017,.32,f+torn);
   alpha=tongues*saturate(1.434-abs(p.y)*1.425)*saturate((1-abs(p.x))*6.47);
   float heat=saturate((f*.71+flame.g*.267+.26*rumble)*i.color.a);
   c=lerp(float3(1,.116,.008),float3(1,.693,.112),heat);
   c=lerp(c,float3(1,.962,.709),smoothstep(.738,.959,heat));
   c.r*=1.143;c.g*=.82+.27*flame.r;
  }else if(_Kind==2||_Kind==3||_Kind==4){
   float2 origin=float2(i.world.x+.37*i.world.z,i.world.y+i.world.z*.32);
   float3 eddy=rrNoise(origin*4-_Time.y*float2(.206,1.25)).rgb;
   float3 wisp=rrNoise(origin*10-_Time.y*float2(.31,2.13)).rgb;
   float n=dot(eddy,float3(.39,.25,.36))+.247*wisp.b;
   float d=length(p+(eddy.rg-.5)*.212);
   alpha=smoothstep(.001,.722,1-d+(n-.627)*.672)*saturate((1.0-length(p)) * 4.1);
   float3 skylight=_RRSkyLight.rgb*1.01+.234;
   if(_Kind==2)c*=lerp(.832,1.677,n)*skylight;
   else c*=lerp(.648,1.19,n)*skylight;
   if(_Kind==4)alpha*=.467+.653*wisp.r;
  }else if(_Kind==7){
   float2 flow=float2(i.world.x*.812+i.world.z*.637,i.world.y+i.world.z*.152);
   float breaks=rrNoise(flow*12-_Time.y*float2(.23,3.44)).r;
   float mist=rrNoise(flow*3.6-_Time.y*float2(.27,1.58)).a;
   float core=saturate(1-dot(p,p));
   alpha=core*core*(.256+.447*breaks+.653*mist);
   c*=.354+.728*_RRSkyLight.rgb;
  }else if(_Kind==6){
   alpha=1;c*=.461+.643*_RRSkyLight.rgb;
  }else if(_Kind==5){
   alpha*=.438+.562*smoothstep(0,.17,abs(p.x));
   c=lerp(c,c*.67,saturate(_RRClimate.x));
  }
  return float4(c,i.color.a*alpha);
 }
 ENDCG
 }
 }
}