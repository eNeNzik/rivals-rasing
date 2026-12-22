static partial class NetChecks {
 public static async Task PolicyCheck(){
  Sandbox("Policy");
  var token=Guid.NewGuid().ToString("N");
  var identity=new Vault();var friend=new Vault();
  var config=new Options{bind="127.0.0.1",port=0,civilians=0,racers=0,maxPlayers=2,strictVersionCheck=true};
  int one,two;
  using(var h=new Host(config)){
   var running=h.Run();
   try{
    var (l1,p1)=await Join(h,identity,3);using var a=l1;
    var (l2,p2)=await Join(h,friend,3);using var b=l2;
    one=p1.id;two=p2.id;
    if(p1.code==null||p2.code==null||p1.code==p2.code)throw new Exception("identity issue");
    var duplicate=await Until(a,"frame",m=>m.cars.Length==2);
    Check(duplicate.cars.All(c=>c.name.EndsWith("#"+c.id))&&one!=two&&duplicate.code==null,"duplicate suffixes and public numeric IDs");
    var (third,denied)=await Join(h,new(),7);third.Dispose();
    Check(denied.text=="FULL","capacity");
    await a.Write(new(){op="friend",n=two});
    await Until(b,"text",m=>m.text.Contains("friend?"));
    await b.Write(new(){op="friend",n=one});
    await Until(a,"text",m=>m.text=="Friend added");
    var online=await Until(a,"frame",m=>m.cars.Any(c=>c.friend&&c.id==two));
    Check(online.cars.Single(c=>c.id==one).friend==false&&online.cars.Single(c=>c.id==two).friend,"per-view friendship without self or third-party disclosure");
    await Task.Delay(640);
    await a.Write(new(){op="chat",text="Привіт, Valdoria!"});
    var text=await Until(b,"text",m=>m.n==one);
    Check(text.text.Contains("Привіт, Valdoria!")&&!text.flag,"Ukrainian public chat");
    await b.Write(new(){op="admin",text="weather rain"});
    var response=await Until(b,"text",m=>m.flag);
    Check(response.text=="Denied","normal players cannot change weather");
    Check(h.Command($"user {two} add world.weather")=="OK","grant individual permission");
    await Task.Delay(640);
    await b.Write(new(){op="admin",text="weather rain"});
    Check((await Until(b,"text",m=>m.flag)).text=="OK","permitted command in admin channel");
    var got=await Until(b,"frame",m=>m.weather==3);
    Check(got.admin&&!(await Until(a,"frame",m=>m.weather==3)).admin,"weather synced; admin list private");
    h.Command("group dispatcher add chat.mute");h.Command($"user {two} add @dispatcher");
    h.Command($"user {two} remove world.weather");
    await Task.Delay(640);
    await b.Write(new(){op="admin",text="mute "+one});
    Check((await Until(b,"text",m=>m.flag)).text=="OK","custom group command only");
    await a.Write(new(){op="chat",text=token});
    await a.Write(new(){op="ping",n=15});await Until(a,"pong");
    await b.Write(new(){op="ping",n=15});
    using(var end=new CancellationTokenSource(4000)){
     for(;;){
      var m=await b.Receive(end.Token,2097152);
      if(m.op=="pong")break;
      if(m.op=="text"&&m.text?.Contains(token)==true)throw new Exception("mute");
     }
    }
    h.Command($"unmute {one}");h.Command($"user {two} remove @dispatcher");
    Check(h.Command("permissions reload")=="Loaded","reload custom permissions");
    await Until(b,"frame",m=>!m.admin&&m.weather==3);
    var before=Directory.GetFiles("backups","*.db").ToHashSet();
    Check(h.Command("save")=="OK"&&h.Command("backup")=="OK","save and backup commands");
    var after=Directory.GetFiles("backups","*.db").Where(file=>!before.Contains(file)).ToArray();
    Check(after.Length>0,"new backup produced independently of autosave");
    foreach(var file in after){
     using var db=new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={file};Mode=ReadOnly;Pooling=False");
     db.Open();using var q=db.CreateCommand();
     q.CommandText="PRAGMA quick_check";
     Check((string)q.ExecuteScalar()=="ok","SQLite backup integrity");
     q.CommandText="SELECT COUNT(*) FROM profiles WHERE id IN ($one,$two) AND length(body)>0";
     q.Parameters.AddWithValue("$one",one);q.Parameters.AddWithValue("$two",two);
     Check((long)q.ExecuteScalar()==2,"both test drivers saved");
    }
    if(File.ReadAllText("logs/server.log").Contains(p1.code)||File.ReadAllText("logs/server.log").Contains(token))
     throw new Exception("Private material in test log");
    await a.Write(new(){op="bye"});await b.Write(new(){op="bye"});
   }finally{h.Stop();await running;}
  }
  config.duplicateNames="reject";
  using(var h=new Host(config)){
   var running=h.Run();
   try{
    var (l1,p1)=await Join(h,identity,3);using var a=l1;
    var (cl,duplicate)=await Join(h,friend,3);cl.Dispose();
    Check(p1.id==one&&duplicate.text=="DUPLICATE NAME","restart, stable ID and duplicate policy");
    var (l2,p2)=await Join(h,friend,4);using var b=l2;
    var picture=await Until(b,"frame",m=>m.cars.Any(c=>c.id==one&&c.friend));
    Check(p2.id==two&&picture.cars.Length==2,"friends survive restart and rename");
    await b.Write(new(){op="friend",n=one});
    await Until(a,"text",m=>m.text=="Friend removed");
    await Until(a,"frame",m=>m.cars.All(c=>!c.friend));
    h.Command($"ban {two}");
    var (rejected,ban)=await Join(h,friend,4);rejected.Dispose();
    Check(ban.text=="ACCESS","ban remains bound to the same server identity");
    h.Command($"unban {two}");
    using var probe=await Link.Dial("127.0.0.1",h.Port,CancellationToken.None);
    var hello=await Until(probe,"hello");
    var change=friend.Sign(probe.Pin,hello,new(){name="Renamed"});
    change.version="old-build";await probe.Write(change);
    Check((await Until(probe,"error")).text=="VERSION","optional exact release check");
   }finally{h.Stop();await running;}
  }
  config.friends=false;config.whitelist=true;
  using(var h=new Host(config)){
   var running=h.Run();
   try{
    var (x,n)=await Join(h,identity,3);x.Dispose();
    Check(n.text=="ACCESS","whitelist required");
    h.Command($"whitelist add {one}");
    var (admitted,login)=await Join(h,identity,3);using var a=admitted;
    Check(login.op=="welcome"&&!login.friends,"server can disable friends");
   }finally{h.Stop();await running;}
  }
  // Use a generated testing identity and an isolated vault. Report no
  // private file contents, recovery values, passphrases or login messages.
  string path=Directory.CreateDirectory("sandbox").FullName;
  string source=Path.Combine(path,"test-vault.json"),dest=Path.Combine(path,"restored.json");
  Wire.Save(source,identity);
  var request=new RRPacket{op="export",pass=token,text="qa-profile"};
  var orig=Console.Out;using var capture=new StringWriter();
  try{
   Console.SetOut(capture);LocalBridge.Backup(path,source,request);request.op="import";
   LocalBridge.Backup(path,dest,request);
  }finally{Console.SetOut(orig);}
  Check(Wire.Encode(Wire.Read(dest,new Vault()))==Wire.Encode(identity)&&capture.ToString().Contains("qa-profile"),
   "synthetic portable backup and restore round trip");
  Console.WriteLine("POLICY_PASS");
 }
}
