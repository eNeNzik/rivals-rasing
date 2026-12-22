Shader "Hidden/Valdoria/Lens" {
 Properties { _MainTex("Frame",2D)="black"{} }
 SubShader {
  ZTest Always ZWrite Off Cull Off
  CGINCLUDE
  #pragma target 3.0
  #include "UnityCG.cginc"
  UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
  sampler2D _MainTex,_Contact,_Halation;
  float4 _MainTex_TexelSize,_Contact_TexelSize,_RRClimate;
  float _Full,_Studio;
  sampler2D _Archive;
  float4 _Swap;
  float depthEye(float2 uv) {
   return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));
  }
  float2 depthUV(float2 uv){
  #if UNITY_UV_STARTS_AT_TOP
   if(_MainTex_TexelSize.y<0)uv.y=1-uv.y;
  #endif
   return uv;
  }
  float obscurance(float2 uv,float2 delta,float center,float reach){
   float left=center-depthEye(uv-delta);
   float right=center-depthEye(uv+delta);
   float bias=reach*.022;
   // Opposite samples cancel on ramps and sloping hoods.
   float2 closeSample=max(0,float2(left,right)-bias);
   float2 gain=closeSample/(closeSample+reach*.24);
   float2 cutoff=saturate(1-closeSample/reach);
   return dot(gain*cutoff,saturate((float2(left,right)+min(float2(right,left),0)) / max(.001,reach*.09)));
  }
  float4 contact(v2f_img i):SV_Target{
   float2 uv=depthUV(i.uv);
   float eye=depthEye(uv);
   if(eye>108)return float4(1,1,0,1);
   float2 pixel=abs(_MainTex_TexelSize.xy);
   float radius=clamp(.14/(.12+eye),1.35*pixel.y,11*pixel.y);
   float2 d=radius*float2(pixel.x/pixel.y,1);
   float reach=min(2.7,.46+.038*eye);
   float hits=obscurance(uv,d*float2(1,0),eye,reach)+obscurance(uv,d*float2(0,1),eye,reach);
   hits+=obscurance(uv,d*float2(.43,-.43),eye,reach*.62)+obscurance(uv,d*float2(.43,.43),eye,reach*.62);
   if(_Full>.5){
    hits+=obscurance(uv,d*float2(1.38,.81),eye,reach*1.48)+obscurance(uv,d*float2(-.81,1.38),eye,reach*1.48);
    hits*=.7;
   }
   return float4(1-saturate(hits*.185)*(1-smoothstep(46,108,eye)),saturate(log2(eye+1)*.145),0,1);
  }
  float4 bright(v2f_img i):SV_Target{
   float2 stepUV=abs(_MainTex_TexelSize.xy);
   float3 c=(tex2D(_MainTex,i.uv+stepUV).rgb+tex2D(_MainTex,i.uv-stepUV).rgb+
    tex2D(_MainTex,i.uv+float2(-stepUV.x,stepUV.y)).rgb+tex2D(_MainTex,i.uv+float2(stepUV.x,-stepUV.y)).rgb)*.25;
   float peak=max(max(c.r,c.g),c.b);
   float glow=smoothstep(lerp(.74,.56,_RRClimate.x),1,peak);
   return float4(c*glow,1);
  }
  float4 blur(float2 uv,float2 delta) {
   float4 c=tex2D(_MainTex,uv)*.227027;
   c+=.316216*(tex2D(_MainTex,uv+delta*1.384615)+tex2D(_MainTex,uv-delta*1.384615));
   c+=.070270*(tex2D(_MainTex,uv+delta*3.230769)+tex2D(_MainTex,uv-delta*3.230769));
   return c;
  }
  float4 blurX(v2f_img i):SV_Target{return blur(i.uv,float2(_MainTex_TexelSize.x*1.47,0));}
  float4 blurY(v2f_img i):SV_Target{return blur(i.uv,float2(0,_MainTex_TexelSize.y*1.23));}
  int _HotCount;
  float4 _Source[4];
  float _Power[4];
  sampler2D _RRNoise;
  float2 heatOffset(float2 uv){
   float2 screen=depthUV(uv);
   float2 span=0;
   float eye=depthEye(screen);
   [loop]for(int k=0;k<_HotCount;k++){
    float4 anchor=_Source[k];
    float2 pos=(screen-anchor.xy)*anchor.w;
    pos.x*=_ScreenParams.x/_ScreenParams.y;
    float r2=dot(pos,pos);
    if(r2>1)continue;
    float visible=smoothstep(-.121,.196,eye-anchor.z+.033);
    float fall=1-smoothstep(.053,1,r2);
    float2 wave=pos*float2(.033,.077)-float2(.051,.154)*_Time.y;
    float2 jitter=tex2Dlod(_RRNoise,float4(wave,0,0)).rg-.5;
    jitter+=.243*sin(pos.yx*float2(14,21)-_Time.y*float2(23,13));
    span+=jitter*abs(_Power[k])*fall*visible*(.6+.4*_Full);
   }
   return span*abs(_MainTex_TexelSize.xy)*5.14;
  }
  int _SpinCount;
  float4 _Rim[4],_Axes[4];
  float3 expose(float2 uv,float3 src,float eye){
   float2 p=depthUV(uv);
   [loop]for(int i=0;i<_SpinCount;i++){
    float4 c=_Rim[i];
    if(abs(eye-c.z)>.298)continue;
    float4 e=_Axes[i];
    float2 d=p-c.xy;
    if(any(abs(d)>abs(e.xy)+abs(e.zw)))continue;
    float determinant=e.x*e.w-e.z*e.y;
    float2 hub=float2(d.x*e.w-d.y*e.z,d.y*e.x-d.x*e.y)/determinant;
    float r2=dot(hub,hub);
    if(r2>.994||r2<.01)continue;
    float blur=smoothstep(.024,.207,r2)*(1-smoothstep(.827,.994,r2))*smoothstep(.064,.434,c.w);
    // Calipers stand still while the spokes rotate. Preserve the red pad.
    blur*=1-.86*smoothstep(.146,.526,src.r-max(src.b,src.g));
    float3 sum=src;
    [unroll]for(int j=-3;j<=3;j++){
     if(j==0)continue;
     float a=c.w*j*.133;
     float2 b=hub*(1-a*a*.5)+float2(-hub.y,hub.x)*a*(1-a*a*.1667);
     float2 samplePoint=depthUV(c.xy+e.xy*b.x+e.zw*b.y);
     sum+=tex2Dlod(_MainTex,float4(samplePoint,0,0)).rgb;
    }
    return lerp(src,sum*.142857,blur);
   }
   return src;
  }
  // Ray positions are in camera space with +Z forward. Work in native
  // depth coordinates, then flip only when reading a resolved colour target.
  float4 _WetView, _WetUp, _WetRight, _WetAhead;
  sampler2D _RoadMirror;
  float _ShowWet;
  float wetZ(float2 uv){
   return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv,0,0)));
  }
  float3 wetPos(float2 uv,float z){
   return float3((uv*2-1)*_WetView.xy,1)*z;
  }
  float3 roadDerivative(float2 p,float2 s,float3 at){
   float3 forward=wetPos(p+s,wetZ(p+s))-at;
   float3 previous=at-wetPos(p-s,wetZ(p-s));
   return abs(forward.z)<abs(previous.z)?forward:previous;
  }
  float2 wetUV(float3 p){
   return p.xy*_WetView.zw/p.z+.5;
  }
  float4 reflectRoad(v2f_img i):SV_Target{
   float wet=saturate(1-tex2Dlod(_MainTex,float4(i.uv,0,0)).a);
   float2 px=depthUV(i.uv);
   float z=wetZ(px);
   if(wet<.11||z<.58||z>116)return 0;
   float3 pt=wetPos(px,z);
   float2 sampleSpan=abs(_MainTex_TexelSize.xy)*1.88;
   float3 xdir=roadDerivative(px,float2(sampleSpan.x,0),pt);
   float3 ydir=roadDerivative(px,float2(0,sampleSpan.y),pt);
   float3 n=normalize(cross(ydir,xdir));
   float up=dot(n,_WetUp.xyz);
   if(up<.854)return 0;
   // Scuffs are locked to world space, so they stay put on a moving camera.
   float2 pavement=float2(dot(pt,_WetRight.xyz)+_WetRight.w,dot(pt,_WetAhead.xyz)+_WetAhead.w);
   float3 grain=tex2Dlod(_RRNoise,float4(pavement*.064,0,0)).rgb-.5;
   float scatter=.038-.029*wet;
   n=normalize(n+scatter*(_WetRight.xyz*grain.x+_WetAhead.xyz*grain.y));
   float3 view=normalize(pt);
   float facing=saturate(dot(-view,n));
   float3 ray=reflect(view,n);
   if(ray.z<.068||facing<.012||facing>.955)return 0;
   float3 start=pt+n*.047;
   float unit=max(.127,.023*z);
   float at=.74*unit, stride=.79*unit;
   float prev=at;
   bool found=false;
   float2 hit=px;
   // March to the first *visible* crossing, skipping the silhouettes of
   // objects closer to the camera than the water film.
   [loop]for(int j=0;j<26;j++){
    at+=stride;stride*=1.178;
    if(at>78)break;
    float3 q=start+ray*at;
    float2 uv=wetUV(q);
    if(any(abs(uv-.5)>.495))break;
    float scene=wetZ(uv);
    if(scene>q.z){prev=at;continue;}
    if(scene<z-.08||q.z-scene>1.6+.89*stride){prev=at;continue;}
    float lo=prev,hi=at;
    [unroll]for(int b=0;b<4;b++){
     float t=.5*(lo+hi);
     float3 stepPoint=start+ray*t;
     float behind=stepPoint.z-wetZ(wetUV(stepPoint));
     if(behind>0)hi=t;else lo=t;
    }
    float3 trial=start+ray*hi;
    hit=wetUV(trial);
    float closeZ=wetZ(hit);
    if(closeZ>=z-.039&&abs(trial.z-closeZ)<.293+.036*hi){
     at=hi;found=true;break;
    }
    prev=at;
   }
   if(!found)return 0;
   float2 reach=abs(hit-.5);
   float edge=1-smoothstep(.425,.491,max(reach.x,reach.y));
   float2 uv=depthUV(hit);
   float2 spread=abs(_MainTex_TexelSize.xy)*float2(.68,1.85)*(.6+min(at*.16,1.57))*(1.29-.68*wet);
   float3 target=tex2Dlod(_MainTex,float4(uv,0,0)).rgb*.4;
   target+=tex2Dlod(_MainTex,float4(uv+spread,0,0)).rgb*.23;
   target+=tex2Dlod(_MainTex,float4(uv-spread,0,0)).rgb*.23;
   target+=tex2Dlod(_MainTex,float4(uv+float2(-spread.x,spread.y),0,0)).rgb*.14;
   float glancing=.14+.86*pow(1-facing,2.65);
   float gain=(.244+.53*wet)*glancing*(1-smoothstep(46,100,z));
   gain*=edge*(1-smoothstep(30,75,at));
   return float4(target*gain,gain);
  }
  float3 blendRoad(float2 uv,float3 scene,float alpha){
   float wet=1-alpha;
   if(wet<.11)return scene;
   float4 shine=tex2Dlod(_RoadMirror,float4(uv,0,0));
   float3 rgb=shine.rgb/max(.01,shine.a);
   // Preserve road markings in a shallow film. Strong glints can show
   // through even where sky reflection already dominates the wet tarmac.
   float amount=saturate(shine.a*(.31+.94*wet));
   float3 radiance=scene*scene;
   float3 result=lerp(radiance,rgb*rgb,amount);
   return sqrt(max(result,0));
  }
  float4 grade(v2f_img i):SV_Target{
   float2 uv=i.uv;
   UNITY_BRANCH if(_HotCount>0)uv+=heatOffset(uv);
   float4 frame=tex2D(_MainTex,uv);
   float3 c=frame.rgb;
   UNITY_BRANCH if(_ShowWet>.5)c=blendRoad(uv,c,frame.a);
   float oldFrame=0;
   float3 sweep=0;
   UNITY_BRANCH if(_Swap.x>0){
    float t=smoothstep(0,1,1-_Swap.x);
    float edgePosition=lerp(-.13,1.10,t);
    float at=(_Swap.y>0?uv.x:1-uv.x)-.116*(uv.y-.5);
    oldFrame=smoothstep(-.05,.05,at-edgePosition);
    c=lerp(c,tex2D(_Archive,uv).rgb,oldFrame);
    sweep=float3(.544,.765,.941)*exp2(-2859*(at-edgePosition)*(at-edgePosition))*.125;
   }
   float2 sampleAO=tex2D(_Contact,uv).rg;
   float eye=depthEye(depthUV(uv));
   UNITY_BRANCH if(_SpinCount>0)c=expose(uv,c,eye);
   float depth=saturate(log2(eye+1)*.145);
   float confidence=1-smoothstep(.004,.03,abs(sampleAO.g-depth));
   float ao=(1-sampleAO.x)*confidence;
   float3 light=tex2D(_Halation,uv).rgb;
   float val=dot(c,float3(.229,.685,.086));
   c*=1.0-.68*ao*(1-oldFrame);
   float saturation=lerp(.961,.925,_RRClimate.z);
   c=lerp(dot(c,float3(.26,.68,.06)),c,saturation+.074*_Studio);
   c=c*c*(.139-.12*c)+.956*c;
   c+=float3(.007,.012,.019)*(1-val)*(1-val);
   c+=light*(.156+.28*_RRClimate.x+.049*_RRClimate.z)*(1-c*.74);
   float2 ndc=uv*2-1;
   c*=1.0-min(.155,.047*dot(ndc,ndc)*dot(ndc,ndc));
   return float4(saturate(c+sweep),1);
  }
  ENDCG
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment contact
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment bright
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment blurX
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment blurY
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment grade
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment reflectRoad
   ENDCG
  }
 }
}
