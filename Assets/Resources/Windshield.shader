Shader "Valdoria/Glazing" {
 Properties {
  _Condition("State",Vector)=(0,0,0,0)
  _Blade("Wipers",Vector)=(0,0,0,0)
  _Hit("Impact",Vector)=(0,0,0,0)
 }
 SubShader {
 Tags { "Queue"="Transparent+15" "RenderType"="Transparent" }
 ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "../ValdoriaLight.cginc"
 float4 _Condition,_Hit,_Blade;
 struct In { float4 p:SV_POSITION;float3 world:TEXCOORD0;float3 norm:TEXCOORD1;float3 local:TEXCOORD2;float clearLens:TEXCOORD3;};
 In vert(appdata_base v){In i;i.p=UnityObjectToClipPos(v.vertex);i.world=mul(unity_ObjectToWorld,v.vertex).xyz;i.norm=UnityObjectToWorldNormal(v.normal);i.local=v.vertex.xyz;i.clearLens=1-step(.5,v.texcoord.y);return i;}
 float wedge(float2 p,float b){
  float span=length(p);
  float ang=atan2(p.y,p.x);
  return smoothstep(.06,.21,span)*(1-smoothstep(.64,.712,span))*smoothstep(-.04,.02,ang)*(1-smoothstep(b*1.15,b*1.15+.113,ang));
 }
 fixed4 frag(In i):SV_Target{
  float3 v=normalize(_WorldSpaceCameraPos-i.world),n=normalize(i.norm);
  float3 p=i.local;
  float nv=dot(v,n);
  float f=rr5(1-saturate(abs(nv)));
  bool inside=nv<0;
  float side=step(.56,abs(p.x))*step(.19,abs(n.x));
  float2 uv=lerp(float2(p.x,p.y-.7*p.z),float2(p.z,p.y),side);
  float bead=0;
  if(_Rain>.001&&_RRQuality>.1){
   float2 flow=uv*51+float2(0,_Time.y*.738);
   float2 t=floor(flow);
   float flicker=rrHash(t);
   float2 at=frac(flow)-float2(.33+.381*flicker,.51);
   float meniscus=length(at*float2(1,1-.453*flicker));
   float rain=step(.566,flicker)*(1-smoothstep(.036,.168,meniscus));
   if(_Blade.w>.5&&side<.6&&p.z>.094){
    float2 plane=float2(_Blade.y-p.x,length(float2(p.z-_Blade.w,p.y-_Blade.z)));
    float arc=max(wedge(plane,_Blade.x),wedge(plane-float2(_Blade.y,0),_Blade.x));
    rain*=1-.97*arc;
   }
   bead=rain*(.029+.237*saturate(1-at.y*9));
   n=normalize(n+float3(at.x,at.y,.014)*rain*1.6);
  }
  float3 r=reflect(-v,n);
  float3 env=rrReflection(r,.109);
  float3 shade=lerp(float3(.025,.058,.082)*_RRSkyLight.rgb,env,.267+.695*f);
  float a=inside?.084+.31*f:.484+.474*f;
  if(inside)shade=env*.164;
  a=lerp(a,.092+.351*f,i.clearLens);
  if(_Condition.z>.046){
   float3 d=p-_Hit.xyz;
   float2 q=lerp(float2(d.x,d.y-d.z*.24),float2(d.z,d.y),side);
   q+=float2(.069,-.312);
   float rad=length(q);
   float phase=atan2(q.y,q.x);
   float randomness=rrNoise(uv*47).g;
   float radial=abs(sin(phase*8+sin(phase*5)*1.87+sin(rad*60)*.151+randomness*.42));
   float chips=abs(sin(rad*37+sin(phase*4)*.89+randomness*.92));
   float cut=1-smoothstep(.016,.117,min(radial,chips*.824+.031));
   float distress=smoothstep(.097,.68,_Condition.z)*saturate(1.507-length(d)*.78);
   shade+=float3(.697,.754,.8)*distress*cut;
   a+=distress*(.085+cut*.51);
  }
  shade+=bead;a+=bead;
  shade=lerp(shade,float3(.052,.043,.042),_Condition.w);
  return float4(rrFog(shade,v,length(_WorldSpaceCameraPos-i.world)),saturate(a+_Condition.w));
 }
 ENDCG
 }
 }
}