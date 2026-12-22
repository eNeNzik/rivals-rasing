using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using static System.Security.Cryptography.RandomNumberGenerator;

static class Wire {
 public const string Version="0.10.0";
 public static readonly JsonSerializerOptions Json=new(){IncludeFields=true,DefaultIgnoreCondition=JsonIgnoreCondition.WhenWritingNull,MaxDepth=24};
 public static readonly JsonSerializerOptions Pretty=new(){IncludeFields=true,WriteIndented=true};
 public static string Encode<T>(T item)=>JsonSerializer.Serialize(item,Json);
 public static T Read<T>(string file,T first){
  if(!File.Exists(file)){Save(file,first);return first;}
  return JsonSerializer.Deserialize<T>(File.ReadAllText(file),Json)??throw new InvalidDataException(file);
 }
 static FileStreamOptions PrivateFile(FileMode mode){
  var options=new FileStreamOptions{Mode=mode,Access=FileAccess.Write};
  if(!OperatingSystem.IsWindows())options.UnixCreateMode=UnixFileMode.UserRead|UnixFileMode.UserWrite;
  return options;
 }
 public static void Save<T>(string file,T value){
  var tmp=file+".tmp";
  using(var fs=new FileStream(tmp,PrivateFile(FileMode.Create))){
   JsonSerializer.Serialize(fs,value,Pretty);fs.Flush(true);
  }
  File.Move(tmp,file,true);
 }
 public static string Hash(string s)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
 public static string Finger(X509Certificate cert)=>cert.GetCertHashString(HashAlgorithmName.SHA256);
 public static string Password(string pass,string salt)=>Convert.ToHexString(Rfc2898DeriveBytes.Pbkdf2(pass,Convert.FromHexString(salt),600000,HashAlgorithmName.SHA256,32));
 public static bool Same(string a,string b)=>a!=null&&b!=null&&CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a),Encoding.UTF8.GetBytes(b));
 public static X509Certificate2 Certificate(string file){
  if(!File.Exists(file)){
   using var k=RSA.Create(3072);
   var req=new CertificateRequest("CN=Valdoria",k,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
   using var cert=req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1),DateTimeOffset.UtcNow.AddYears(10));
   using var fs=new FileStream(file,PrivateFile(FileMode.CreateNew));
   fs.Write(cert.Export(X509ContentType.Pfx));
  }
  return X509CertificateLoader.LoadPkcs12FromFile(file,null,OperatingSystem.IsWindows()?X509KeyStorageFlags.UserKeySet:X509KeyStorageFlags.EphemeralKeySet);
 }
 public static byte[] Challenge(string pin,string nonce)=>Encoding.UTF8.GetBytes("Rivals Racing login v1\n"+pin+"\n"+nonce);
 public static string Clean(string s,int max)=>new string((s??"").Where(c=>!char.IsControl(c)&&c!='<'&&c!='>'&&!char.IsSurrogate(c)).Take(max).ToArray()).Trim();
}
sealed class Link:IDisposable {
 readonly TcpClient client;
 public readonly SslStream tls;
 readonly Outbox outgoing=new();
 byte[] data=new byte[8192];int start,end;
 public Link(TcpClient incoming=null){
  if(incoming!=null){client=incoming;client.NoDelay=true;tls=new SslStream(client.GetStream());}
 }
 readonly WreckReader bodies;
 public Link(TcpClient connected,bool verifying){
  bodies=new();
  client=connected;client.NoDelay=true;
  // The peer's SHA-256 pin is verified before sending any credential.
  tls=new SslStream(client.GetStream(),false,(_,cert,_,_)=>cert!=null);
 }
 int disposed;
 public void Dispose(){
  if(Interlocked.Exchange(ref disposed,1)!=0)return;
  outgoing.Dispose();client?.Dispose();tls?.Dispose();
 }
 public static async Task<Link> Dial(string host,int port,CancellationToken stop){
  var tcp=new TcpClient();await tcp.ConnectAsync(host,port,stop);
  var link=new Link(tcp,true);
  try{await link.tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions{TargetHost=host,EnabledSslProtocols=SslProtocols.Tls12|SslProtocols.Tls13},stop);return link;}
  catch{link.Dispose();throw;}
 }
 public string Pin=>Wire.Finger(tls.RemoteCertificate);
 public static byte[] Pack(RRPacket p)=>Encoding.UTF8.GetBytes(Wire.Encode(p)+"\n");
 public Task Write(RRPacket p)=>tls.WriteAsync(Pack(p)).AsTask();
 public Action<string,int> countBytes;
 public void Send(RRPacket p){
  var bytes=Pack(p);
  Enqueue(new(p.op,bytes,bytes.Length,false));
 }
 public void Enqueue(Outbox.Item data){
  if(!outgoing.Offer(data))Dispose();
  else countBytes?.Invoke(data.Op,data.Length);
 }
 public async Task Pump(){
  try{
   while(true){
    var item=await outgoing.Take();
    if(item.Bytes==null)break;
    try{await tls.WriteAsync(item.Bytes.AsMemory(0,item.Length)).ConfigureAwait(false);}
    finally{item.Release();}
   }
  }catch(Exception ex)when(ex is IOException or ObjectDisposedException or OperationCanceledException or SocketException){Dispose();}
 }
 public async Task<RRPacket> Receive(CancellationToken token,int max=8192){
  while(true){
   int pos=Array.IndexOf(data,(byte)10,start,end-start);
   if(pos>=0){
    if(pos-start>max)throw new InvalidDataException();
    var p=JsonSerializer.Deserialize<RRPacket>(data.AsSpan(start,pos-start),Wire.Json);
    start=pos+1;
    if(p?.op==null)throw new InvalidDataException();
    if(bodies!=null&&!bodies.Deliver(p))continue;
    return p;
   }
   if(start>0){Buffer.BlockCopy(data,start,data,0,end-start);end-=start;start=0;}
   if(end>=max)throw new InvalidDataException();
   if(end==data.Length)Array.Resize(ref data,Math.Min(max,data.Length*2));
   int n=await tls.ReadAsync(data.AsMemory(end),token);
   if(n==0)throw new EndOfStreamException();
   end+=n;
  }
 }
}
sealed class Vault {
 public Dictionary<string,string> keys=new();
 public Dictionary<string,string> addresses=new();
 public Dictionary<string,string> recovery=new();
 public RRPacket Sign(string pin,RRPacket hello,RRPacket login){
  using var secret=ECDsa.Create(ECCurve.NamedCurves.nistP256);
  if(keys.TryGetValue(pin,out string stored))secret.ImportPkcs8PrivateKey(Convert.FromBase64String(stored),out _);
  else keys[pin]=Convert.ToBase64String(secret.ExportPkcs8PrivateKey());
  return new RRPacket{op="login",name=login.name,pass=login.pass,code=login.code,
   key=Convert.ToBase64String(secret.ExportSubjectPublicKeyInfo()),
   proof=Convert.ToBase64String(secret.SignData(Wire.Challenge(pin,hello.key),HashAlgorithmName.SHA256)),
   protocol=RRPacket.Protocol,map=RRPacket.Map,content=RRPacket.Content,version=Wire.Version};
 }
}
static class LocalBridge {
 internal static bool Forward(string op)=>op is "frame" or "jump" or "garage" or "depotDenied" or "score" or "text" or "invite" or "revoke" or "grid" or "race" or "cancel" or "shop" or "error" or "prop" or "loose" or "reset" or "hit" or "pong" or "finish" or "leave" or "repaired";
 // Reserved for the child's local stdin/stdout. No remote packet can invoke a file operation.
 static RRPacket Input()=>JsonSerializer.Deserialize<RRPacket>(Console.ReadLine()??throw new EndOfStreamException(),Wire.Json);
 static void Output(RRPacket p)=>Console.WriteLine(Wire.Encode(p));
 public static void Backup(string path,string vault,RRPacket request){
  if(request.pass?.Length<10)throw new InvalidDataException("Password length");
  string file=Path.Combine(path,"Backup.rrprofile");
  bool export=request.op=="export";
  if(!export&&new FileInfo(file).Length>8000000)throw new InvalidDataException();
  byte[] input=export?Encoding.UTF8.GetBytes(Wire.Encode(new {profile=request.text,identity=Wire.Read(vault,new Vault())})):File.ReadAllBytes(file);
  byte[] blob=export?GetBytes(input.Length+44):input;
  using var aes=new AesGcm(Rfc2898DeriveBytes.Pbkdf2(request.pass,blob.AsSpan(0,16),600000,HashAlgorithmName.SHA256,32),16);
  if(export){
   aes.Encrypt(blob.AsSpan(16,12),input,blob.AsSpan(44),blob.AsSpan(28,16));
   File.WriteAllBytes(file+".tmp",blob);File.Move(file+".tmp",file,true);
   Output(new(){op="exported"});
  }else{
   byte[] plain=new byte[blob.Length-44];
   aes.Decrypt(blob.AsSpan(16,12),blob.AsSpan(44),blob.AsSpan(28,16),plain);
   using var doc=JsonDocument.Parse(plain);
   var restored=doc.RootElement.GetProperty("identity").Deserialize<Vault>(Wire.Json);
   var current=Wire.Read(vault,new Vault());
   foreach(var pair in restored.keys)current.keys[pair.Key]=pair.Value;
   foreach(var pair in restored.addresses)current.addresses[pair.Key]=pair.Value;
   foreach(var pair in restored.recovery)current.recovery[pair.Key]=pair.Value;
   Wire.Save(vault,current);
   Output(new(){op="imported",text=doc.RootElement.GetProperty("profile").GetString()});
  }
 }
 public static async Task Run(string path){
  Directory.CreateDirectory(path);
  var request=Input();
  var file=Path.Combine(path,"identities.json");
  if(request.op=="export"||request.op=="import"){Backup(path,file,request);return;}
  var book=Wire.Read(file,new Vault());
  var target=new Uri("tcp://"+request.text);
  int port=target.Port<1?7777:target.Port;
  var address=target.IdnHost+":"+port;
  using var wait=new CancellationTokenSource(12000);
  using var link=await Link.Dial(target.IdnHost,port,wait.Token);
  string pin=link.Pin;
  if(book.addresses.TryGetValue(address,out var prior)&&prior!=pin){Output(new(){op="error",text="SERVER KEY CHANGED"});return;}
  var hello=await link.Receive(wait.Token);
  if(hello.op!="hello"||hello.protocol!=RRPacket.Protocol||hello.map!=RRPacket.Map||hello.content!=RRPacket.Content){
   Output(new(){op="error",text="VERSION / MAP / CONTENT"});return;
  }
  if(!book.keys.ContainsKey(pin)){
   Output(new(){op="trust",pin=pin,name=Wire.Clean(hello.name,36),n=hello.n,k=hello.k});
   var trust=Input();if(trust.op!="accept"||trust.pin!=pin)return;
  }
  book.addresses[address]=pin;
  var auth=book.Sign(pin,hello,request);
  Wire.Save(file,book);
  await link.Write(auth);
  using var authTime=new CancellationTokenSource(10000);
  var welcome=await link.Receive(authTime.Token);
  if(welcome.op!="welcome"){Output(new(){op="error",text=Wire.Clean(welcome.text,64)});return;}
  if(welcome.code!=null){
   book.recovery[pin]=welcome.code;Wire.Save(file,book);welcome.code=null;
  }
  welcome.pin=pin;Output(welcome);
  var sending=Task.Run(async()=>{
   while(true){var p=Input();await link.Write(p);if(p.op=="bye")return;}
  });
  var reading=Task.Run(async()=>{
   while(true){
    using var timeout=new CancellationTokenSource(18000);
    var p=await link.Receive(timeout.Token,2097152);
    if(Forward(p.op))Output(p);
   }
  });
  await await Task.WhenAny(sending,reading);
 }
}
