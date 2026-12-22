#ifndef RR_DASHBOARD
#define RR_DASHBOARD
sampler2D _RRRear,_RRAtlas;
float4 _RRPanel,_RRDrive;
float _RRInside;
int _RRLegs;
float4 _RRNavigation[24];
float rectFill(float2 p,float2 halfSize){
 float2 s=abs(p)-halfSize;return 1-smoothstep(-.008,.019,max(s.x,s.y));
}
float distSegment(float2 p,float2 a,float2 b){
 float2 d=b-a;return length(p-a-saturate(dot(p-a,d)/max(dot(d,d),.0001))*d);
}
float seven(float2 q,float digit){
 float h0=digit!=1&&digit!=4;
 float h1=digit!=1&&digit!=7&&digit!=0;
 float h2=digit!=1&&digit!=4&&digit!=7;
 float bar= h0*rectFill(q-float2(0,.404),float2(.213,.034));
 bar+=h1*rectFill(q,float2(.207,.035));
 bar+=h2*rectFill(q+float2(0,.404),float2(.212,.035));
 bar+=(digit!=1&&digit!=2&&digit!=3&&digit!=7)*rectFill(q-float2(-.216,.214),float2(.035,.159));
 bar+=(digit==0||digit==2||digit==6||digit==8)*rectFill(q-float2(-.216,-.214),float2(.035,.159));
 bar+=(digit!=5&&digit!=6)*rectFill(q-float2(.216,.214),float2(.035,.159));
 bar+=(digit!=2)*rectFill(q-float2(.216,-.214),float2(.035,.159));
 return saturate(bar);
}
float3 instrument(float2 uv){
 float2 z=(uv-.5)*float2(2.66,1);
 float kph=floor(_RRDrive.x+.5);
 float3 ice=float3(.64,.898,1);
 float3 vermilion=float3(1,.154,.051);
 float3 lcd=float3(.024,.043,.066);
 float2 q=float2(z.x+(z.x<0?.786:-.786),z.y);
 float radius=length(q);
 float theta=atan2(q.x,q.y);
 float a=abs(theta);
 float border=1-smoothstep(.009,.019,abs(radius-.429));
 float grad=step(.338,radius)*(1-smoothstep(.4,.425,radius));
 float fine=1-smoothstep(.026,.066,abs(frac(a*10)-.5));
 float heavy=1-smoothstep(.035,.069,abs(frac(a*2+.5)-.5));
 float3 dial=theta>1.42?vermilion:ice;
 lcd+=.45*dial*border*step(a,2.57);
 lcd+=dial*grad*(heavy+.63*fine)*step(a,2.42);
 float f=z.x<0?_RRDrive.y:saturate(kph/340);
 float2 pointer=float2(sin(lerp(-2.41,2.41,f)),cos(lerp(-2.41,2.41,f)));
 lcd+=vermilion*(1-smoothstep(.009,.022,distSegment(q,0,pointer*.357)));
 lcd+=ice*(1-smoothstep(.027,.043,radius));
 float2 digit=(z-float2(0,.045))*3.25;
 lcd+=ice*(seven(digit+float2(.618,0),floor(kph*.01))+seven(digit,fmod(floor(kph*.1),10))+seven(digit-float2(.618,0),fmod(kph,10)));
 float2 meter=z-float2(0,-.259);
 float bars=step(abs(meter.x),.288)*step(abs(meter.y),.029)*step(.27,frac(meter.x*18.2));
 lcd+=float3(.066,.815,1)*bars*(.173+.83*step(meter.x+.288,_RRDrive.z*.576));
 lcd+=lerp(vermilion,float3(.211,.963,.621),step(.313,_RRDrive.w))*rectFill(z-float2(0,.233),float2(.214*_RRDrive.w,.014));
 return lcd;
}
float3 dashboard(float2 uv){
 float2 q=(uv-float2(.5,.35))*float2(473,256);
 float c=cos(_RRPanel.w),s=sin(_RRPanel.w);
 float2 mapPos=(_RRPanel.xy+float2(c*q.x+s*q.y,c*q.y-s*q.x)*_RRPanel.z)/float2(300,240);
 float3 scene=tex2Dlod(_RRAtlas,float4(saturate(mapPos),0,0)).rgb;
 float dist=900;
 [loop] for(int j=0;j<_RRLegs;j++)dist=min(dist,distSegment(q,_RRNavigation[j].xy,_RRNavigation[j].zw));
 scene=lerp(scene,float3(.124,.898,1),1-smoothstep(3,6,dist));
 float marker=step(-12,q.y)*step(q.y,14)*step(abs(q.x),(16-q.y)*.46);
 return lerp(scene,float3(1,.209,.074),marker);
}
float3 rearImage(float2 uv,float localX){
 float centre=abs(localX)<.113;
 float mid=centre>.5?.5:(localX>0?.182:.818);
 float2 at=float2(mid-(uv.x-.5)*(centre>.5?.648:.351),lerp(.109,.918,uv.y));
 return tex2Dlod(_RRRear,float4(at,0,0)).rgb*float3(.829,.916,.949);
}
#endif
