using static System.MathF;
using V=System.Numerics.Vector2;
sealed partial class Host {
 // These are generated from the contact meshes at the same time as the road
 // graph. Never interpret a collider, placement angle or impact from the peer.
 readonly Dictionary<string,RRMould> debrisTemplates=new(StringComparer.Ordinal);
 void LoadMoulds(){
  if(world.moulds==null)throw new InvalidDataException("Valdoria.json • missing prop shapes");
  foreach(var mould in world.moulds){
   if(string.IsNullOrEmpty(mould?.name)||mould.xyz==null||mould.ends==null||mould.ends.Length==0||
      mould.xyz.Length==0||mould.xyz.Length%3!=0||mould.ends[^1]!=mould.xyz.Length||
      mould.xyz.Any(a=>!float.IsFinite(a)||Abs(a)>30))
    throw new InvalidDataException("Valdoria.json • contact shape");
   int a=0;
   foreach(int end in mould.ends){
    if(end<=a||end%3!=0||end>mould.xyz.Length)throw new InvalidDataException("Valdoria.json • invalid part boundary");
    a=end;
   }
   debrisTemplates.Add(mould.name,mould);
  }
  foreach(var place in world.objects)if(!string.IsNullOrEmpty(place.kind)&&!debrisTemplates.ContainsKey(place.kind))
   throw new InvalidDataException("Valdoria.json • missing shape for "+place.kind);
 }
 struct ProjectedBox{
  public V offset;
  public float width,half;
  public ProjectedBox(V center,float w,float h){offset=center;width=w;half=h;}
 }
 // Each part gets a separate oriented footprint. A space below a sign
 // or between the canopy, chairs and central post remains driveable.
 sealed class DebrisOutline {
  readonly RRMould source;
  readonly ProjectedBox[] parts;
  float previousTilt=-10,along,across;
  readonly float ax,az,bx,bz;
  public DebrisOutline(RRMould mould,float yaw,float direction){
   source=mould;
   parts=new ProjectedBox[source.ends.Length];
   var tip=Dir(direction);
   V face=Dir(yaw);
   ax=V.Dot(tip,Right(face));az=V.Dot(tip,face);
   bx=V.Dot(Right(tip),Right(face));bz=V.Dot(Right(tip),face);
  }
  public void Project(Loose body,float tilt){
   // Root and tip rotate together after landing. Widths are now constant
   // even if bumped repeatedly, with no work while asleep.
   V right=Right(body.tip);
   if(tilt!=previousTilt){
    float lift=Sin(tilt),squeeze=Cos(tilt);
    var cloud=source.xyz;int first=0;
    float fmin=0,fmax=0,lmin=0,lmax=0;
    for(int k=0;k<parts.Length;k++){
     int end=source.ends[k];float lo=999,hi=-999,left=999,east=-999;
     for(int i=first;i<end;i+=3){
      float x=cloud[i],y=cloud[i+1],z=cloud[i+2];
      float v=(ax*x+az*z)*squeeze+y*lift;
      float u=bx*x+bz*z;
      lo=Min(lo,v);hi=Max(hi,v);left=Min(left,u);east=Max(east,u);
     }
     first=end;
     parts[k]=new ProjectedBox(new V((left+east)*.5f,(lo+hi)*.5f),(east-left)*.5f+.015f,(hi-lo)*.5f+.015f);
     lmin=Min(lmin,left);lmax=Max(lmax,east);fmin=Min(fmin,lo);fmax=Max(fmax,hi);
    }
    along=(fmin+fmax)*.5f;across=(lmin+lmax)*.5f;
    body.half=(fmax-fmin)*.5f+.023f;body.width=(lmax-lmin)*.5f+.023f;
    previousTilt=tilt;
   }
   body.centre=body.root+body.tip*along+right*across;
  }
  public bool Contact(V p,V f,float length,float width,Loose body){
   V delta=p-body.root,right=Right(body.tip);
   foreach(var b in parts){
    var v=delta-b.offset.X*right-b.offset.Y*body.tip;
    if(BoxesMeet(v,f,length,width,body.tip,b.half,b.width))return true;
   }
   return false;
  }
 }
}