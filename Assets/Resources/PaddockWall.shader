Shader "Valdoria/Officina" {
 Properties {
  _Print ("Printed panels",2D)="white"{}
  _Brick ("Masonry",2D)="white"{}
  _Panels ("Painted plaster",2D)="white"{}
 }
 SubShader {
  Tags {"RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Tags {"LightMode"="ForwardBase"}
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   #include "../ValdoriaLight.cginc"
   float4 _Swatch[32];
   sampler2D _Print,_Brick,_Panels;
   struct vout {
    float4 pos:SV_POSITION;
    float4 paint:TEXCOORD0;
    float3 normal:TEXCOORD1;
    float3 p:TEXCOORD2;
    float4 uv:TEXCOORD3;
   };
   vout vert(appdata_full v){
    vout o;
    o.pos=UnityObjectToClipPos(v.vertex);
    int id=clamp((int)floor(v.texcoord.x),0,31);
    o.paint=float4(_Swatch[id].rgb,id);
    o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.normal=UnityObjectToWorldNormal(v.normal);
    o.uv=float4((frac(v.texcoord.x)-.0625)/.875,v.texcoord.y,v.texcoord1.xy);
    return o;
   }
   float4 frag(vout i):SV_Target{
    float key=floor(i.paint.w+.48);
    float3 n=normalize(i.normal);
    float3 v=normalize(_WorldSpaceCameraPos-i.p);
    if(dot(n,v)<0)n=-n;
    float fres=rr5(1-saturate(dot(v,n)));
    float2 q=abs(n.y)>.65?i.p.xz:float2(abs(n.x)>.69?i.p.z:i.p.x,i.p.y);
    float ao=saturate(i.uv.z),baked=saturate(i.uv.w);
    float3 c=i.paint.rgb;
    float3 p=i.p;
    float3 diffuse=float3(.204,.246,.28)*(.983+.237*n.y)+float3(.757,.796,.822)*baked;
    float bounce=exp2(-.284*rrSq(p.y-2.13));
    float overhead=exp2(-.46*rrSq(p.y-4.025))*saturate(.8-.46*n.y);
    float warm=saturate(.18-p.z*.067);
    diffuse+=lerp(float3(.169,.271,.32),float3(.517,.308,.167),warm)*(.468*bounce+1.05*overhead);
    float side=abs(p.x)>abs(p.z)?p.z:p.x;
    float wall=abs(frac(side/4.393)-.5);
    float spotlight=exp2(-wall*wall*18)*exp2(-.242*rrSq(p.y-3.062));
    float aperture=exp2(-rrSq((p.y-2.301)*.64));
    diffuse*=.67+.078*baked;
    diffuse+=float3(.42,.368,.252)*spotlight;
    diffuse+=float3(.097,.138,.186)*aperture*exp2(-.241*abs(side));
    diffuse*=.743+.257*smoothstep(0,.182,abs(frac(side/4.393)-.01));
    diffuse*=.77+.23*smoothstep(.02,.747,p.y);
    float glow=0;
    if(key>=24){
     float k=key-24;
     float2 uv=lerp(.006,.994,saturate(i.uv.xy));
     c=tex2D(_Print,(uv+float2(fmod(k,2),3-floor(k*.5)))*float2(.5,.25)).rgb;
     if(k==2||k==3){
      float sweep=frac(_Time.y*.31);
      float trace=smoothstep(0,.972,frac(uv.x-sweep));
      float scan=.88+.12*sin(uv.y*733)*saturate(1-fwidth(uv.y)*171);
      glow=scan*(1.04+.171*trace);
      if(k==2&&uv.y<.813&&uv.x>.032&&uv.x<.96)c+=float3(.062,.533,.565)*exp2(-2668*rrSq(uv.x-sweep));
     }else glow=k==0?.51:.121;
    }else if(key==8||key==9||key==10||key==21)glow=2.43;
    else if(key==11){
     float2 panes=abs(frac(float2(q.x*.2395,q.y*.486))-.5);
     float3 reflected=rrReflection(reflect(-v,n),.125);
     float upper=smoothstep(4.7,5.13,p.y);
     c=lerp(float3(.163,.205,.238),float3(.721,.854,.951),upper);
     c*=.728+.292*smoothstep(.08,.27,max(panes.x,panes.y));
     c+=reflected*(.26+.58*fres);
     glow=upper*.676+.145;
    }else if(key==17||key==18){
     float3 color=key==18?tex2D(_Brick,q*float2(.323,.342)).rgb:tex2D(_Panels,q*.327).rgb;
     c=lerp(c,color,.69);
     c*=.79+.24*smoothstep(.0,.35,abs(frac(q.x/4.39)-.5));
    }else if(key==12){
     float grain=rrNoise(q*float2(31,2.23)).r;
     c*=.77+.4*grain;
    }else if(key==13){
     float t=sin(q.x*109+p.y*21);
     c*=.9+.22*saturate(t*3)*saturate(1-fwidth(q.x)*24);
    }else if(key==0&&p.y<2.71&&p.z<-12.79){
     // Tool-board perforations fade below a pixel.
     float d=length(frac(q*16)-.5);
     c*=lerp(.31,1,smoothstep(.111,.163+fwidth(q.x)*7,d));
    }
    if(key==5)c=lerp(c,float3(.61,.127,.074),.26);
    float3 outCol=rrSquare(c)*(diffuse*lerp(.073,1,ao)*(.39+.61*ao)+glow);
    if(key==1||key==2||key==3||key==4||key==5||key==22||key==20||key==15){
     float metal=key==4||key==3||key==22;
     float r=metal>.5?.23:key==5?.283:.428;
     float3 ray=reflect(-v,n);
     float3 reflection=rrSquare(rrReflection(ray,r));
     float3 F=lerp(.038,rrSquare(c)*.71,metal);
     float3 l=normalize(float3(-p.x,4.8-p.y,-p.z)+.0001);
     outCol+=ao*(reflection*(F+fres*.78)+rrSpec(n,v,l,r+.081,F)*baked*.275);
    }
    return float4(rrTone(rrGamma(outCol)),1);
   }
   ENDCG
  }
 }
}
