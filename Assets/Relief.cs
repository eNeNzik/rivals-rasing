using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Rivals {
 // 1 cm vertical resolution. Roads, suspension, scenery and map colour all read
 // one field. Only the 100 m blocks touching water need a second ground level.
 class Highlands {
  public const int W=2561,H=4001,U=128,L=200,Patch=21,N=Patch*Patch;
  public class Basin {
   public ushort[] cut=new ushort[N],surface=new ushort[N];
   public byte[] rapid,flow,margin;
  }
  public readonly Basin[] beds=new Basin[U*L];
  public readonly ushort[] y=new ushort[W*H];
  public readonly (int route,int start,int end,int mid)[] spans;
  readonly int ways,points;
  public Highlands(byte[] compressed){
   using var stream=new DeflateStream(new MemoryStream(compressed,false),CompressionMode.Decompress);
   using var r=new BinaryReader(stream);
   if(r.ReadUInt32()!=0x35475256||r.ReadInt32()!=W||r.ReadInt32()!=H||r.ReadInt32()!=5)
    throw new InvalidDataException("Land grid. Run Tools/relief.py");
   ways=r.ReadInt32();points=r.ReadInt32();
   // Read directly in rows rather than issuing ten million decompressor calls.
   byte[] row=new byte[W*2];
   for(int j=0;j<H;j++){
    int n=0;
    while(n<row.Length){
     int got=r.Read(row,n,row.Length-n);
     if(got==0)throw new EndOfStreamException("Height row "+j);
     n+=got;
    }
    int k=j*W,a=0;
    for(int i=0;i<row.Length;i+=2){a=(a+row[i]+(row[i+1]<<8))&65535;y[k++]=(ushort)a;}
   }
   int blocks=r.ReadInt32();
   for(int k=0;k<blocks;k++){
    int x=r.ReadUInt16(),z=r.ReadUInt16();
    var b=beds[z*U+x]=new Basin();
    Buffer.BlockCopy(r.ReadBytes(N*2),0,b.cut,0,N*2);
    Buffer.BlockCopy(r.ReadBytes(N*2),0,b.surface,0,N*2);
    b.rapid=r.ReadBytes(N);b.flow=r.ReadBytes(N);b.margin=r.ReadBytes(N);
   }
   spans=new (int,int,int,int)[r.ReadInt32()];
   for(int i=0;i<spans.Length;i++)spans[i]=(r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32());
   if(stream.ReadByte()!=-1)throw new InvalidDataException("Extra height field data");
   Debug.Log($"RELIEF {W}x{H} catchments={blocks} bridges={spans.Length}");
  }
  public void Check(Rivals game){
   int n=0;
   foreach(var route in game.routes)n+=route.path.Length;
   if(game.routes.Count!=ways||n!=points)
    throw new InvalidDataException($"Road survey mismatch {ways}:{points} vs {game.routes.Count}:{n}, rebake Tools/relief.py");
  }
  static float Weight(float a,float b,float c,float d,float u,float v){
   float ab=a+(b-a)*u,cd=c+(d-c)*u;
   return ab+(cd-ab)*v;
  }
  public float Sample(float x,float z){
   float a=Clamp((x-OriginX)*.2f,0,W-1),b=Clamp((z-OriginZ)*.2f,0,H-1);
   int i=Min(W-2,(int)a),j=Min(H-2,(int)b),k=j*W+i;
   return Weight(y[k],y[k+1],y[k+W],y[k+W+1],a-i,b-j)*.01f-32;
  }
  public Basin Lookup(float x,float z,out int k,out float u,out float v){
   float a=(x-OriginX)*.01f,b=(z-OriginZ)*.01f;
   k=0;u=v=0;
   if(a<0||b<0||a>=U||b>=L)return null;
   var block=beds[(int)b*U+(int)a];
   if(block==null)return null;
   a=(x-OriginX-(int)a*100)*.2f;b=(z-OriginZ-(int)b*100)*.2f;
   int i=Clamp((int)a,0,19),j=Clamp((int)b,0,19);
   k=j*Patch+i;u=a-i;v=b-j;
   return block;
  }
  public float Cut(float x,float z,out float margin){
   var p=Lookup(x,z,out int k,out float u,out float v);
   margin=20;if(p==null)return 0;
   var c=p.cut;var e=p.margin;
   margin=Weight(e[k],e[k+1],e[k+Patch],e[k+Patch+1],u,v)*.125f-14;
   return Weight(c[k],c[k+1],c[k+Patch],c[k+Patch+1],u,v)*.01f;
  }
  public float Level(float x,float z){
   var p=Lookup(x,z,out int k,out float u,out float v);
   if(p==null)return -300;
   var w=p.surface;
   if(w[k]==0||w[k+1]==0||w[k+Patch]==0||w[k+Patch+1]==0)return -300;
   return Weight(w[k],w[k+1],w[k+Patch],w[k+Patch+1],u,v)*.01f-32;
  }
 }
 const float BridgeEdge=1.34f;
 static Highlands landform;
 static void ReadRelief(){
  if(landform!=null)return;
  var asset=Resources.Load<TextAsset>("Land");
  if(!asset)throw new InvalidDataException("Land.bytes missing");
  landform=new Highlands(asset.bytes);
  Resources.UnloadAsset(asset);
  CutBenches();
 }
 static float RoadLevel(float x,float z){
  if(x< -1135){
   float dune=Dune(x,z);
   return x< -1260?dune:Min(dune,landform.Sample(x,z));
  }
  return landform.Sample(x,z);
 }
 static float Height(float x,float z){
  float y=RoadLevel(x,z);
  if(x> -1135){
   float depth=landform.Cut(x,z,out float d);
   if(d>BridgeEdge)y-=depth;
  }
  return y;
 }
 static bool WaterMargin(V p,float clearance=.96f){
  float y=landform.Level(p.x,p.z);
  if(y< -11)return false;
  var depth=landform.Cut(p.x,p.z,out _);
  return y+clearance>RoadLevel(p.x,p.z)-depth;
 }
 static bool Submerged(V q,out float water){
  water=landform.Level(q.x,q.z);
  return water> -10&&Height(q.x,q.z)<water-.96f;
 }
}
