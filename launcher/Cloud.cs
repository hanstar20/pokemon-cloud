using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Net.Http;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using static System.IO.Path;

public class Game {
    public int id,gen;
    public string title,sha,rom,filename,platform,code,titleId;
    public bool checking;
    public string extension;
    public string fan,version;
    public bool IsFan=>!string.IsNullOrEmpty(fan);
    public string Group=>IsFan?"fan":platform;
    public bool Three=>platform=="3ds";
    public bool NeedsFile=>Three && string.IsNullOrEmpty(sha);
    public bool Gba=>platform=="gba";
    public int SaveSize=>Three?((id==9||id==10)?0x65600:0x76000):Gba?131072:524288;
    public string Core=>Gba?"mgba_libretro.dll":"melondsds_libretro.dll";
    public long size;
    public string Name => title.Replace("포켓몬스터 ","");
}
public class Stamp {public long? rev;public string sha;}
public class Save : Stamp {public string data,status;}
public class Prefs {
    public string[] keys="up down left right x z s a q w enter rshift space l f".Split(' ');
    public string speed="3";
    public bool mute=true;
    public string Rate => speed=="0"?"무제한":speed+"×";
}
public class Profile { public int rev;public Prefs prefs; public bool pending; }
public partial class Cloud {
    public static string Json(object o)=>new JavaScriptSerializer().Serialize(o);
    public static T Parse<T>(string s)=>new JavaScriptSerializer().Deserialize<T>(s);
    public static Stream Resource(string name)=>Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
    public static string Read(string name){using(var r=new StreamReader(Resource(name)))return r.ReadToEnd().Trim();}
    public static readonly Game[] Games=Parse<Game[]>(Read("games.json"));
    public readonly string home, runtime;
    public readonly bool test;
    public Profile profile;
    public Action<string,int> Report=(s,n)=>{};
    public Func<string,bool?> Decide=s=>null;
    public Action<bool> Connected=b=>{};
    public string Version=Read("runtime.sha256");
    static readonly HttpClient client=new HttpClient(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false}) {
        BaseAddress=new Uri("http://"+Read("server-ip.txt")+":18983/v1/"),Timeout=TimeSpan.FromSeconds(50)
    };
    static Cloud(){client.DefaultRequestHeaders.Add("X-Pokemon-Cloud","1");}
    public Cloud(string sandbox=null) {
        test=sandbox!=null;
        home=GetFullPath(sandbox??Combine(AppDomain.CurrentDomain.BaseDirectory,"PokemonCloudData"));
        runtime=Combine(home,"Emulators",Version.Substring(0,12));
        try{
            foreach(var dir in new[]{"Settings","Emulators","Sync","Backups","States","Screenshots"})
                Directory.CreateDirectory(Combine(home,dir));
            foreach(var platform in new[]{"GBA","NDS","3DS"}){
                Directory.CreateDirectory(Combine(home,"ROMs",platform));
                Directory.CreateDirectory(Combine(home,"Saves",platform));
            }
        }catch(Exception e)when(e is IOException||e is UnauthorizedAccessException){
            throw new IOException("데이터 폴더를 만들 수 없어. 쓰기 가능한 폴더로 런처를 옮겨 줘.\n"+home,e);
        }
        profile=Load<Profile>(ProfileFile)??new Profile();
        if(profile.prefs==null)profile.prefs=new Prefs();
        if(File.Exists(CatalogFile)){
            try{ReadCatalog(Load<Cartridge[]>(CatalogFile));}
            catch(Exception e)when(e is ArgumentException||e is IOException||e is InvalidOperationException){ReadCatalog(new Cartridge[0]);}
        }
    }
    public static T Load<T>(string path) where T:class =>File.Exists(path)?Parse<T>(File.ReadAllText(path)):null;
    string ProfileFile=>Combine(home,"Settings","keys.json");
    public string Recent=>Combine(home,"Settings","last.txt");
    public Game Last=>Games.FirstOrDefault(g=>File.Exists(Recent)&&File.ReadAllText(Recent)==g.id.ToString())??Games[0];
    public string RomDir(Game g)=>g.IsFan?Combine(home,"ROMs","FanGames",g.fan):Combine(home,"ROMs",g.platform.ToUpperInvariant());
    public string Rom(Game g)=>Combine(RomDir(g),g.Three?g.titleId+"-"+g.sha+g.extension:g.filename);
    public string Local(Game g)=>g.Three?MainSave(g):Combine(g.IsFan?Combine(home,"Saves","FanGames",g.fan):Combine(home,"Saves",g.platform.ToUpperInvariant()),GetFileNameWithoutExtension(g.filename)+".srm");
    public string SaveDir(Game g){
        var dir=GetDirectoryName(Local(g));
        return g.Three&&!Directory.Exists(dir)?Combine(home,"Saves","3DS"):dir;
    }
    // Only launcher-managed filenames for the selected title, never a recursive delete.
    public string[] Downloads(Game g){
        var folder=RomDir(g);
        if(!Directory.Exists(folder))return new string[0];
        if(!g.Three)return File.Exists(Rom(g))?new[]{Rom(g)}:new string[0];
        return Directory.GetFiles(folder,g.titleId+"-*").Where(p=>{
            var name=GetFileNameWithoutExtension(p);
            var ext=GetExtension(p).ToLowerInvariant();
            return (ext==".cci"||ext==".3ds")&&name.StartsWith(g.titleId+"-",StringComparison.OrdinalIgnoreCase)
                &&name.Length==g.titleId.Length+65&&name.Substring(g.titleId.Length+1).All(Uri.IsHexDigit);
        }).OrderBy(x=>x).ToArray();
    }
    public void RemoveDownloads(Game g,string[] confirmed){
        using(var guard=new FileStream(Combine(home,"Sync","running.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
            foreach(var dir in new[]{home,Combine(home,"ROMs"),RomDir(g)})
                if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)
                    throw new IOException("연결된 폴더에서는 삭제할 수 없어.");
            var files=Downloads(g);
            if(files.Length==0||!files.SequenceEqual(confirmed))throw new IOException("파일 목록이 바뀌었어. 다시 확인해 줘.");
            foreach(var path in files){
                if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("연결된 파일은 보존했어.");
                string hash=g.Three?GetFileNameWithoutExtension(path).Substring(g.titleId.Length+1):g.sha;
                if(!string.Equals(Digest(path),hash,StringComparison.OrdinalIgnoreCase))
                    throw new IOException("원본과 다른 파일이 있어 삭제를 중단했어.\n"+path);
            }
            foreach(var path in files)File.Delete(path);
        }
    }
    string Marker(Game g)=>Combine(home,"Sync",g.id+".json");
    public bool Installed(Game g)=>!g.NeedsFile&&File.Exists(Rom(g))&&new FileInfo(Rom(g)).Length==g.size;
    public bool Ready=>File.Exists(Combine(runtime,"retroarch.exe"))&&File.Exists(Combine(runtime,"cores","melondsds_libretro.dll"));
    public static void Atomic(string path,byte[] bytes){
        string temp=Combine(GetDirectoryName(path),GetRandomFileName());
        try {
            File.WriteAllBytes(temp,bytes);
            if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
        } finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public static void Write(string path,string s)=>Atomic(path,Encoding.UTF8.GetBytes(s));
    static string Hex(byte[] b)=>BitConverter.ToString(b).Replace("-","").ToLowerInvariant();
    public static string Hash(byte[] b){if(b==null)return null;using(var h=SHA256.Create())return Hex(h.ComputeHash(b));}
    public static string Digest(string path){using(var h=SHA256.Create())using(var f=File.OpenRead(path))return Hex(h.ComputeHash(f));}
    static async Task<T> Call<T>(string path,object obj=null){
        using(var timeout=new CancellationTokenSource(path=="profile"?6500:46500))
        using(var req=new HttpRequestMessage(obj==null?HttpMethod.Get:HttpMethod.Post,path)){
            if(obj!=null)req.Content=new StringContent(Json(obj),Encoding.UTF8,"application/json");
            using(var res=await client.SendAsync(req,timeout.Token)){
                if((int)res.StatusCode==409)throw new InvalidOperationException("다른 PC에서 설정을 변경했어. 설정을 다시 열어 줘.");
                if((int)res.StatusCode==403)throw new InvalidOperationException("내 Tailscale 계정으로 연결한 Windows PC에서만 사용할 수 있어.");
                if(!res.IsSuccessStatusCode)throw new IOException("서버가 요청을 완료하지 못했어. 잠시 후 다시 시도해 줘. ("+(int)res.StatusCode+")");
                return Parse<T>(await res.Content.ReadAsStringAsync());
            }
        }
    }
    static bool Network(Exception e)=>e is HttpRequestException || e is TaskCanceledException;
    public async Task<bool> Refresh(){
        try{
            var other=await Call<Profile>("profile");
            if(profile.pending){
                if(other.rev!=profile.rev){
                    var keep=Decide("오프라인에서 바꾼 설정과 서버 설정이 달라.\n\n예  ·  이 PC 설정을 모든 PC에 적용\n아니요  ·  서버 설정 사용\n취소  ·  나중에 결정");
                    if(keep==null)return false;
                    if(!keep.Value)profile=other;
                }
                if(profile.pending)other=await Upload(profile.prefs,other.rev);
            }
            if(other.prefs!=null)profile=other;
            Write(ProfileFile,Json(profile));Connected(true);return true;
        }catch(Exception e)when(Network(e)){Connected(false);return false;}
    }
    static Task<Profile> Upload(Prefs p,int rev)=>Call<Profile>("profile",new {rev,prefs=new {p.keys,p.speed,p.mute}});
    public async Task SetPrefs(Prefs p){
        try{profile=await Upload(p,profile.rev);Connected(true);}
        catch(Exception e)when(Network(e)){profile=new Profile{rev=profile.rev,prefs=p,pending=true};Connected(false);}
        Write(ProfileFile,Json(profile));
    }
    async Task Download(string endpoint,string path,string sha,string title){
        string temp=path+".part";
        try{
            using(var res=await client.GetAsync(endpoint,HttpCompletionOption.ResponseHeadersRead)){
                res.EnsureSuccessStatusCode();
                long total=res.Content.Headers.ContentLength??0, pos=0;
                if(total<=0||total>4294967296L)throw new IOException("다운로드 크기 오류");
                using(var src=await res.Content.ReadAsStreamAsync())
                using(var dest=File.Create(temp)){
                    int last=-1;
                    byte[] chunk=new byte[131072];
                    while(pos<total){
                        var read=src.ReadAsync(chunk,0,chunk.Length);
                        using(var timer=new CancellationTokenSource()){
                            if(await Task.WhenAny(read,Task.Delay(30000,timer.Token))!=read)throw new IOException("다운로드 시간이 초과됐어. Tailscale 연결을 확인해 줘.");
                            timer.Cancel();
                        }
                        int n=await read;
                        if(n==0)throw new IOException("다운로드 중단");
                        dest.Write(chunk,0,n); pos+=n;
                        int done=(int)(pos*100/total);
                        if(last!=done){last=done;Report(title+"   "+pos/1048576+" / "+total/1048576+" MB",done);}
                    }
                }
            }
            if(Digest(temp)!=sha)throw new IOException("다운로드한 파일의 검증에 실패했어.");
            File.Move(temp,path);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public async Task PrepareEngine(Game g){
        if(g.Three){
            await PreparePlus();
            return;
        }
        if(!Ready){
            var archive=runtime+".zip";
            if(!File.Exists(archive)||Digest(archive)!=Version){
                if(File.Exists(archive))File.Delete(archive);
                await Download("runtime/"+Version,archive,Version,"실행 엔진 다운로드");
            }
            Report("RetroArch 실행 엔진 준비 중",-1);
            var tmp=runtime+"-"+Guid.NewGuid().ToString("N");
            ZipFile.ExtractToDirectory(archive,tmp);
            Directory.CreateDirectory(Combine(tmp,"system"));
            if(Directory.Exists(runtime))Directory.Move(runtime,tmp+"-old");
            Directory.Move(tmp,runtime);
            File.Delete(archive);
        }
        if(g.Gba){
            using(var bundle=new ZipArchive(Resource("mgba.zip"),ZipArchiveMode.Read)){
                foreach(var n in new[]{g.Core,"mgba_libretro.info"}){
                    var path=Combine(runtime,n==g.Core?"cores":"info",n);
                    using(var stream=bundle.GetEntry(n).Open())
                    using(var buffer=new MemoryStream()){
                        stream.CopyTo(buffer);
                        var bytes=buffer.ToArray();
                        if(!File.Exists(path)||Digest(path)!=Hash(bytes))Atomic(path,bytes);
                    }
                }
            }
        }
    }
    public async Task Install(Game g){
        if(g.IsFan)Directory.CreateDirectory(SaveDir(g));
        if(g.NeedsFile)throw new IOException("RomM에서 3DS 게임 파일을 확인해 줘.");
        await PrepareEngine(g);
        Directory.CreateDirectory(RomDir(g));
        if(!File.Exists(Rom(g)))await Download(g.Three?"romm/3ds/"+g.id+"/"+g.sha:"rom/"+g.id,Rom(g),g.sha,g.Name+" 다운로드");
        else if(!Installed(g)||Digest(Rom(g))!=g.sha)throw new IOException("게임 파일이 원본과 달라. 기존 파일을 보존했어.\n"+Rom(g));
        if(g.Three)using(var file=File.OpenRead(Rom(g)))ValidateCard(g,file);
    }
    void Backup(Game g,byte[] bytes){
        if(bytes==null)return;
        string dir=Combine(home,"Backups",g.id.ToString());
        Directory.CreateDirectory(dir);
        string hash=Hash(bytes),p=Combine(dir,hash+(g.Three?".sav":".srm"));
        if(!File.Exists(p))Atomic(p,bytes);
        if(Digest(p)!=hash)throw new IOException("세이브 백업 확인 실패");
    }
    byte[] Current(Game g){
        if(!File.Exists(Local(g)))return null;
        var b=File.ReadAllBytes(Local(g));Backup(g,b);
        if(!Valid(g,b))throw new IOException("PC 세이브 형식을 확인할 수 없어. 백업을 보존했어.");
        return b;
    }
    static bool Valid(Game g,byte[] b)=>b.Length==g.SaveSize&&b.Distinct().Take(3).Count()==3&&(!g.Three||BitConverter.ToUInt32(b,b.Length-0x1f0)==0x42454546);
    void Mark(Game g,Stamp s)=>Write(Marker(g),Json(new Stamp{rev=s.rev,sha=s.sha}));
    public static string Pick(Stamp basis,string local,Stamp server){
        if(local==server.sha)return "same";
        if(server.sha!=null&&(local==null||local==basis.sha))return "pull";
        if(local!=null&&server.sha==basis.sha&&server.rev==basis.rev)return "push";
        return "ask";
    }
    async Task Push(Game g,byte[] b,Stamp basis){
        if(test)throw new InvalidOperationException("Test write blocked");
        string sha=Hash(b);
        Backup(g,b);
        var reply=await Call<Save>("save/"+g.id,new {sha,engine=g.Three?"azaharplus":null,data=Convert.ToBase64String(b),@base=new Stamp{rev=basis.rev,sha=basis.sha}});
        if(reply.sha!=sha||!(reply.status=="saved"||reply.status=="unchanged"))throw new IOException("다른 기기에서 저장했어. 양쪽 파일을 보존했어. 다시 실행해서 확인해 줘.");
        Mark(g,reply);
    }
    public async Task Sync(Game g){
        var basis=Load<Stamp>(Marker(g))??new Stamp();
        var local=Current(g);
        Report("서버에서 최신 레포트 확인 중",-1);
        var s=await Call<Save>("save/"+g.id);
        await Merge(g,basis,local,s);
    }
    async Task Merge(Game g,Stamp basis,byte[] local,Save s){
        if(s.status!="read"||s.data==null)throw new IOException("서버 응답 오류");
        byte[] remote=s.data.Length==0?null:Convert.FromBase64String(s.data);
        if((remote!=null&&!Valid(g,remote))||Hash(remote)!=s.sha)throw new IOException("서버 세이브 검증 실패");
        Backup(g,remote);
        string action=Pick(basis,Hash(local),s);
        if(action=="ask"){
            bool? choice=Decide(g.Name+"의 저장 기록이 서로 달라. 양쪽 파일을 백업했어.\n\n예  ·  서버 저장본으로 이어하기\n아니요  ·  이 PC 저장본을 서버에 올리기\n취소  ·  두 저장본 유지하고 실행 취소");
            if(choice==null||(choice.Value&&remote==null))throw new OperationCanceledException("양쪽 저장본을 그대로 유지했어.");
            action=choice.Value?"pull":"push";
        }
        if(Hash(Current(g))!=Hash(local))throw new IOException("세이브가 변경됐어. 다시 시작해 줘.");
        if(action=="push")await Push(g,local,s);
        else{
            if(action=="pull"){
                Directory.CreateDirectory(GetDirectoryName(Local(g)));
                Atomic(Local(g),remote);
            }
            Mark(g,s);
        }
        Connected(true);
    }
    public string Config(Prefs p,bool gba=false,Game title=null){
        string[] actions="player1_up player1_down player1_left player1_right player1_a player1_b player1_x player1_y player1_l player1_r player1_start player1_select toggle_fast_forward hold_fast_forward toggle_fullscreen".Split(' ');
        var lines=Read("base.cfg").Replace("@SAVE@",title!=null?SaveDir(title):Combine(home,"Saves",gba?"GBA":"NDS")).Replace("@HOME@",home).Replace("@RA@",runtime);
        if(gba)lines=lines.Replace("video_windowed_scale = \"2\"","video_windowed_scale = \"3\"").Replace("video_scale = \"2\"","video_scale = \"3\"");
        for(int i=0;i<actions.Length;i++){
            string key=p.keys[i];
            if(key=="lctrl")key="ctrl";
            if(key=="lshift")key="shift";
            lines+="\ninput_"+actions[i]+" = \""+key+"\"";
        }
        return lines+"\nfastforward_ratio = \""+(p.speed=="1.5"?"1.500000":p.speed+".000000")+"\"\naudio_fastforward_mute = \""+(p.mute?"true":"false")+"\"\n";
    }
    public async Task<string> Play(Game g){
        using(var guard=new FileStream(Combine(home,"Sync","running.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.ReadWrite)){
            guard.Lock(0,1);
            Report("게임 파일 확인 중",-1);
            await Install(g);
            bool online=true;
            try{await Sync(g);}
            catch(Exception e)when(Network(e)&&!test){
                Connected(false);
                if(!File.Exists(Local(g))||Decide("서버에 연결할 수 없어. 이 PC의 저장본으로 오프라인에서 플레이할까?\n다시 연결한 뒤 이 게임을 실행하면 저장본을 비교해.")!=true)throw new IOException("Tailscale 연결 후 다시 실행해 줘.");
                online=false;
            }
            var before=Current(g);
            bool plus=g.Three;
            var cfg=Combine(home,"Settings",(g.IsFan?g.fan:g.platform)+".cfg");
            if(!plus)Write(cfg,Config(profile.prefs,g.Gba,g)+(test?"audio_mute_enable = \"true\"\npause_nonactive = \"false\"\n":""));
            Write(Recent,g.id.ToString());
            Report("플레이 중   ·   게임 안에서 레포트를 쓴 뒤 Esc로 종료해 줘.",-2);
            var info=plus?StartPlus(Rom(g)):new ProcessStartInfo(Combine(runtime,"retroarch.exe"),(test?"-v -M load-nosave --max-frames=180 ":"")+"-c \""+cfg+"\" -L \""+Combine(runtime,"cores",g.Core)+"\" \""+Rom(g)+"\""){
                WorkingDirectory=runtime,UseShellExecute=false,CreateNoWindow=true,WindowStyle=test?ProcessWindowStyle.Hidden:ProcessWindowStyle.Normal,RedirectStandardError=test
            };
            var started=DateTime.UtcNow;
            using(var proc=Process.Start(info)){
                if(test&&!plus)File.WriteAllText(Combine(home,"native.log"),await proc.StandardError.ReadToEndAsync());
                proc.WaitForExit();
                if(proc.ExitCode!=0)throw new IOException("게임이 비정상 종료돼서 업로드를 보류했어. PC 백업을 확인해 줘.");
            }
            if(plus){
                var log=Combine(PlusDir,"user","log","azahar_log.txt");
                if(File.Exists(log)&&File.GetLastWriteTimeUtc(log)>=started&&
                   File.ReadLines(log).Any(s=>s.Contains("Failed to load ROM")))
                    throw new IOException("AzaharPlus가 게임을 열지 못했어. 레포트 업로드를 보류했어.");
            }
            if(before==null&&File.Exists(Local(g))){
                var raw=File.ReadAllBytes(Local(g));
                if(raw.Length==g.SaveSize&&!Valid(g,raw)){
                    Backup(g,raw);File.Move(Local(g),Combine(home,"Backups",g.id.ToString(),Guid.NewGuid()+".blank"));
                    if(g.Three){var d=GetDirectoryName(Local(g));if(Directory.Exists(d)&&!Directory.EnumerateFileSystemEntries(d).Any()){
                        Directory.Delete(d);
                        if(File.Exists(d+".metadata"))File.Move(d+".metadata",Combine(home,"Backups",g.id.ToString(),Guid.NewGuid()+".metadata"));
                    }}
                }
            }
            var after=Current(g);
            if(before!=null&&after==null)throw new IOException("세이브 파일을 찾지 못했어. 백업은 보존했어.");
            if(!online)return "오프라인 · 다음 실행 시 저장본을 비교해.";
            if(Hash(before)==Hash(after))return "종료 완료   ·   변경된 레포트가 없어.";
            Report("새 레포트 백업 및 업로드 중",-1);
            try{await Push(g,after,Load<Stamp>(Marker(g)));}
            catch(Exception e)when(Network(e)){Connected(false);return "PC에 저장됨   ·   재연결 후 이 게임을 실행하면 동기화돼.";}
            return "레포트 동기화 완료   ·   다른 PC에서 이어할 수 있어.";
        }
    }
}
