using static System.MathF;

// The road graph is 2D, but these pairs of roads have two distinct surfaces.
// A car keeps its current floor through the overlap even if it spins there.
internal static class RRGrade {
 internal const float Run=146,Flat=17,Lift=8.28f,Throat=14.5f;
 internal readonly struct Site {
  public readonly float x,z,width;
  public readonly int major,minor;
  public Site(float east,float north,int high,int low,float half){
   x=east;z=north;major=high;minor=low;width=half;
  }
 }
 internal static readonly Site[] Links={new Site(8250,2260,147,148,8.02f),new Site(5240,-6380,184,185,7.92f)};
 internal static int Near(float x,float z){
  if(Abs(x-8250)<Run+9&&Abs(z-2260)<74)return 0;
  if(Abs(x-5240)<Run+9&&Abs(z+6380)<74)return 1;
  return -1;
 }
 internal static bool Split(int a,int b)=>a==147&&b==148||a==148&&b==147||a==184&&b==185||a==185&&b==184;
 internal static float Rise(float x){
  float t=Max(0,Min(1,(Run-Abs(x))/(Run-Flat)));
  return Lift*t*t*(3-2*t);
 }
 // +1 is on the ramp, -1 below or beside it, zero means not in this zone.
 internal static int Floor(float x,float z,float fx,float fz,int old=0){
  int k=Near(x,z);if(k<0)return 0;
  var s=Links[k];
  float u=Abs(x-s.x),v=Abs(z-s.z);
  if(v>s.width+1.51f)return -1;
  if(u>Throat)return 1;
  return old!=0?old:Abs(fx)>Abs(fz)?1:-1;
 }
 internal static bool Different(int a,int b)=>a*b<0;
 internal static bool CrossTraffic(float x,float z,float fx,float fz,float tx,float tz,float dx,float dz){
  int first=Near(x,z);if(first<0||first!=Near(tx,tz))return false;
  return Different(Floor(x,z,fx,fz),Floor(tx,tz,dx,dz));
 }
}
