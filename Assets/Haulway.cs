using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using System.Collections.Generic;

public partial class Rivals {
 // Private, unsealed haul road. Keep public traffic off the pit floor.
 const int pitMinX=7160,pitMinZ=-3430,pitPixels=313;
 static readonly byte[] pitGrid=new byte[pitPixels*pitPixels];
 static readonly List<V> haul=new List<V>();
 static float MineRadius(V p){
  float x=(p.x-7550)*.92f,z=p.z+3060;
  return Sqrt(x*x+z*z);
 }
 static float HaulGap(V p){
  int a=RoundToInt((p.x-pitMinX)*.4f),b=RoundToInt((p.z-pitMinZ)*.4f);
  if(a<0||a>=pitPixels||b<0||b>=pitPixels)return 128;
  return pitGrid[a+b*pitPixels]*.125f;
 }
 static void CutBenches(){
  if(haul.Count>0)return;
  // A curved entry joins Cantera at a right angle, then drops 37 metres.
  var points=new List<V>();
  float begin=landform.Sample(7201,-2981);
  points.Add(new V(7200.7f,begin,-2981.1f));points.Add(new V(7227,begin+.926f,-2978));
  points.Add(new V(7265,121.4f,-2985));points.Add(new V(7294,124.6f,-3009));
  points.Add(new V(7308,125.42f,-3032));
  for(int j=0;j<=58;j++){
   float t=j/58f;
   float r=218-153*t;
   float a=PI+PI*1.88f*t;
   points.Add(new V(7550+Cos(a)*r/.92f,125.3f-35.83f*t,-3060+Sin(a)*r));
  }
  points.Add(new V(7494,88.12f,-3073));
  points.Add(new V(7511,88,-3102));
  points.Add(new V(7543,88,-3106));
  points.Add(new V(7551,88,-3084));
  points.Add(new V(7551,88,-3066));
  for(int j=1;j<points.Count;j++){
   V a=points[j-1],b=points[j];
   V d=(j==1?b-a:(b-points[j-2])*.5f);
   V e=(j==points.Count-1?b-a:(points[j+1]-a)*.5f);
   int n=CeilToInt((b-a).magnitude/3.19f);
   for(int i=0;i<n;i++){
    float t=(float)i/n;
    haul.Add(a+(b-a)*((3-2*t)*t*t)+d*(t*(1-t)*(1-t))-e*(t*t*(1-t)));
   }
  }
  haul.Add(points[points.Count-1]);
  float[] gap=new float[pitGrid.Length],level=new float[pitGrid.Length];
  System.Array.Fill(gap,42f);
  for(int k=1;k<haul.Count;k++){
   V a=haul[k-1],d=haul[k]-a;
   float inv=1/Flat(d).sqrMagnitude;
   int x=RoundToInt((a.x-pitMinX)*.4f),z=RoundToInt((a.z-pitMinZ)*.4f);
   for(int j=z-15;j<=z+15;j++)for(int i=x-15;i<=x+15;i++){
    if(i<0||j<0||i>=pitPixels||j>=pitPixels)continue;
    int m=j*pitPixels+i;
    V v=new V(i*2.5f+pitMinX-a.x,0,j*2.5f+pitMinZ-a.z);
    float t=Clamp01(V.Dot(v,d)*inv);
    V near=Flat(d)*t;
    float d2=(v-near).sqrMagnitude;
    if(d2>=gap[m]*gap[m])continue;
    gap[m]=Sqrt(d2);level[m]=a.y+d.y*t;
   }
  }
  for(int j=0;j<pitPixels;j++)for(int i=0;i<pitPixels;i++){
   int m=i+j*pitPixels;
   pitGrid[m]=(byte)Min(255,RoundToInt(gap[m]*8));
   if((i&1)!=0||(j&1)!=0)continue;
   int x=pitMinX+i/2*5,z=pitMinZ+j/2*5;
   var point=XZ(x,z);
   int b=(z-OriginZ)/5*Highlands.W+(x-OriginX)/5;
   float ground=landform.y[b]*.01f-32;
   float r=MineRadius(point);
   // Hard shelves with 6 m risers, softened by the 5 m elevation grid.
   float shake=SmoothStep(0,1,(r-65)*.021f);
   float radius=r+shake*(5.8f*Sin(x*.047f+z*.0139f)+4.82f*Cos(x*.0148f-z*.0394f)
            +1.73f*Sin(z*.168f+x*.035f)+8.4f*Sin(z*.0075f-x*.023f));
   radius+=shake*5.36f*Sin((x+z)*.086f)*Cos(x*.017f-z*.031f);
   float bench=88;
   for(int p=0;p<6;p++)bench+=10.09f*SmoothStep(0,1,(radius-88-p*34)/7);
   bench+=shake*(.466f*Sin(x*.137f-z*.027f)+.38f*Cos(z*.13f));
   float lip=(1-SmoothStep(0,1,(r-214)/83));
   ground=Lerp(ground,bench,lip);
   float skip=SmoothStep(0,1,(x-7216)*.067f);
   float cut=1-SmoothStep(0,1,(gap[m]-11.7f)/20.5f);
   ground=Lerp(ground,level[m],cut*skip);
   landform.y[b]=(ushort)RoundToInt((ground+32)*100);
  }
 }
}
