Shader "Valdoria/Moving headlights" {
 SubShader {
  Pass {
   Cull Off ZTest Always ZWrite Off
   Blend One One, One Zero
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _RRCover;
   struct Out {float4 pos:SV_POSITION;float4 u:TEXCOORD0;float3 color:TEXCOORD1;};
   Out vert(appdata_full v){
    Out o;
    float2 clip=(v.vertex.xz-_RRCover.xy)*(2*_RRCover.z)-1;
    #if UNITY_UV_STARTS_AT_TOP
     clip.y=-clip.y;
    #endif
    o.pos=float4(clip,0,1);
    o.u=v.texcoord;
    o.color=v.color.rgb;
    return o;
   }
   float4 frag(Out i):SV_Target{
    float d=i.u.y;
    float side=abs(i.u.x);
    float farPlane=abs(i.u.w);
    float head=step(0,i.u.w);
    float cone=lerp(.59+.32*d,.78+.292*d,head);
    float flank=side/cone;
    float width=exp2(-4.74*flank*flank)*(1-smoothstep(.75,.995,flank));
    float gate=smoothstep(.0,lerp(.52,1.5,head),d);
    float reach=1-smoothstep(.41*farPlane,farPlane,d);
    float throwLight=width*gate*reach;
    clip(throwLight-.003);
    return float4(i.color*throwLight,.5+(i.u.z-_RRCover.w)/112);
   }
   ENDCG
  }
 }
}
