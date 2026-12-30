using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
class Check {
 static string dir=AppDomain.CurrentDomain.BaseDirectory;
 static void Record(string s)=>File.AppendAllText(Path.Combine(dir,"check.log"),s+"\n");
 static void Require(bool ok){if(!ok)throw new Exception("Check failed");}
 [STAThread] static int Main(string[] args){
    Launcher.EnablePaths();
    try {
        if(args.Contains("--plus"))return Task.Run(CheckPlus).GetAwaiter().GetResult();
        if(args.Contains("--install-plus")){
            var local=new Cloud();
            Task.Run(()=>local.PreparePlus()).GetAwaiter().GetResult();
            local.WritePlusConfig();
            Record("Local install "+local.PlusReady);
            return 0;
        }
        if(args.Contains("--layout")){
            Launcher.TestLayout(new Cloud(Path.Combine(dir,"fresh")));Record("Layout 20 PASS");return 0;
        }
        if(args.Length==2&&args[0]=="--verify-data"){
            var deployed=new Cloud(args[1]);
            Require(deployed.Ready&&deployed.PlusReady);
            Require(deployed.Local(Cloud.Games.First(x=>x.Three)).StartsWith(deployed.home));
            foreach(var game in Cloud.Games.Where(x=>!x.Three||x.id==12)){
                Require(deployed.Installed(game)&&Cloud.Digest(deployed.Rom(game))==game.sha);
            }
            var hg=Cloud.Games.Single(x=>x.id==5);
            Require(Cloud.Digest(deployed.Local(hg))==Cloud.Load<Stamp>(Path.Combine(deployed.home,"Sync","5.json")).sha);
            Require(deployed.Config(deployed.profile.prefs).Contains(deployed.SaveDir(hg)));
            Record("20 games, 17 installed, engine paths, HeartGold save + sync PASS");
            return 0;
        }
        Launcher.TestLayout(new Cloud(Path.Combine(dir,"fresh")));
        Record("UI key reassignment, rate and reset PASS");
        return Task.Run(Test).GetAwaiter().GetResult();
    }catch(Exception e){Record(e.ToString());return 1;}
 }
 static async Task<int> CheckPlus(){
    var c=new Cloud(Path.Combine(dir,"p13"));
    var g=Cloud.Games.First(x=>x.Three);
    c.Report=(s,n)=>{if(n%25==0||n<0)Record(s);};
    await c.PrepareEngine(g);
    Require(c.PlusReady);
    var prefs=new Prefs{speed="1.5"};
    prefs.keys[4]="v";prefs.keys[12]="j";
    c.profile.prefs=prefs;
    c.WritePlusConfig();
    string ini=File.ReadAllText(c.PlusIni);
    Require(ini.Contains("turbo_limit=150")&&ini.Contains("KeySeq=J")&&ini.Contains("button_a=\"code:86,engine:keyboard\""));
    c.profile.prefs=new Prefs();
    Record("Plus settings, choice, shared save path PASS");
    var app=c.StartPlus(Path.Combine(dir,"az","test","loop.elf"));
    using(var proc=System.Diagnostics.Process.Start(app)){
        await Task.Delay(5500);
        proc.Refresh();
        Record("Plus running "+(!proc.HasExited)+" title="+proc.MainWindowTitle);
        if(!proc.HasExited){
            if(!proc.CloseMainWindow()||!proc.WaitForExit(6000)){
                if(!proc.HasExited&&proc.MainModule.FileName==c.PlusExe){proc.Kill();proc.WaitForExit();Record("Test process stopped");}
            }
        }
        Record("Plus exit "+proc.ExitCode);
        Require(proc.HasExited&&proc.ExitCode==0);
        var log=File.ReadAllText(Path.Combine(c.PlusDir,"user","log","azahar_log.txt"));
        Require(log.Contains("Azahar starting")&&log.Contains("DataStorage_SdmcDir: "+Path.Combine(c.home,"Saves","3DS","Azahar","sdmc").Replace('\\','/')));
        var loaded=File.ReadAllText(c.PlusIni);
        Require(loaded.Contains("turbo_limit=300")&&loaded.Contains(@"Toggle%20Turbo%20Mode\KeySeq=Space")&&loaded.Contains(@"Turbo%20Mode%20%28Hold%29\KeySeq=L")&&loaded.Contains(@"Exit%20Azahar\KeySeq=Esc"));
        Record("AzaharPlus game directory and Qt config readback PASS");
    }
    return 0;
 }
 static async Task<int> Test(){
    try{
        var c=new Cloud(Path.Combine(dir,"fresh"));
        c.Report=(s,n)=>{if(n%25==0||n<0)Record(s);};
        var g=Cloud.Games.First();
        Require(await c.Refresh());
        Require(c.profile.rev>0);
        var second=new Cloud(Path.Combine(dir,"secondPC"));
        Require(await second.Refresh()&&second.profile.rev>0&&Cloud.Json(second.profile.prefs)==Cloud.Json(c.profile.prefs));
        Require(Cloud.Json(new Cloud(second.home).profile.prefs)==Cloud.Json(c.profile.prefs));
        Record("second profile PASS");
        var portable=new Cloud();
        Require(portable.home==Path.Combine(dir,"PokemonCloudData"));
        Require(c.Config(c.profile.prefs).Contains(c.SaveDir(g))&&c.Config(c.profile.prefs,true).Contains(c.SaveDir(Cloud.Games.First(x=>x.Gba))));
        var tmp=Path.Combine(dir,"테스트 "+Guid.NewGuid().ToString("N"));
        var isolated=new Cloud(tmp);
        var changed=Path.Combine(dir,"새 위치 "+Guid.NewGuid().ToString("N"));
        Directory.Move(tmp,changed);
        var moved=new Cloud(changed);
        Require(moved.Config(c.profile.prefs).Contains(changed)&&!moved.Config(c.profile.prefs).Contains(tmp));
        Require(!moved.Downloads(g).Any());
        var fake=Cloud.Parse<Game>(Cloud.Json(g));
        var bytes=new byte[]{1,2,3,4};
        fake.sha=Cloud.Hash(bytes);fake.size=4;
        File.WriteAllBytes(moved.Rom(fake),bytes);
        File.WriteAllBytes(moved.Local(fake),bytes);
        string other=Path.Combine(moved.RomDir(fake),"other.nds");
        File.WriteAllBytes(other,bytes);
        bool blocked=false;
        try{moved.RemoveDownloads(fake,new[]{other});}catch(IOException){blocked=true;}
        Require(blocked&&moved.Installed(fake));
        moved.RemoveDownloads(fake,moved.Downloads(fake));
        Require(!moved.Installed(fake)&&File.Exists(moved.Local(fake))&&File.Exists(other));
        var three=Cloud.Games.First(x=>x.Three);
        string stem=Path.Combine(moved.RomDir(three),three.titleId+"-");
        File.WriteAllBytes(stem+fake.sha+".3ds",bytes);
        File.WriteAllBytes(stem+fake.sha+".cci",bytes);
        File.WriteAllBytes(stem+"mine.3ds",bytes);
        Require(moved.Downloads(three).Length==2);
        moved.RemoveDownloads(three,moved.Downloads(three));
        Require(!moved.Downloads(three).Any()&&File.Exists(stem+"mine.3ds"));
        Record("Portable root, relocation, safe NDS + 3DS deletion PASS");
        foreach(var f in Cloud.Games.Where(x=>x.IsFan)){
            await c.Install(f);
            if(!c.Config(c.profile.prefs,true,f).Contains(c.SaveDir(f))||!c.SaveDir(f).EndsWith(f.fan))throw new Exception("fan path");
            Record(await c.Play(f));
        }
        var existing=c;
        Require(Cloud.Games.Where(x=>!x.Three).All(x=>existing.Installed(x)&&Cloud.Digest(existing.Rom(x))==x.sha));
        Record("portable: all 16 DS/GBA ROMs match");
        var prev=new Stamp{sha="A",rev=1};
        Require(Cloud.Pick(prev,"B",prev)=="push"&&Cloud.Pick(prev,"B",new Stamp{sha="C",rev=2})=="ask");
        Require(Cloud.Pick(prev,"A",new Stamp{sha="B",rev=2})=="pull"&&Cloud.Pick(prev,null,prev)=="pull");
        var custom=new Prefs{speed="1.5",mute=false};custom.keys[12]="v";
        Require(c.Config(custom).Contains("\"1.500000\"")&&c.Config(custom).Contains("input_toggle_fast_forward = \"v\""));
        Record(await c.Play(g));
        Require(Cloud.Digest(c.Local(g))==Cloud.Load<Stamp>(Path.Combine(c.home,"Sync","5.json")).sha);
        Record("OK "+Cloud.Digest(c.Local(g)));
        foreach(var gba in Cloud.Games.Where(x=>x.Gba)){
            await c.Install(gba);
            await c.Sync(gba);
            Require(Cloud.Digest(c.Rom(gba))==gba.sha);
            Record("Verified "+gba.title);
        }
        var ruby=Cloud.Games.Single(x=>x.id==13);
        c.RemoveDownloads(ruby,c.Downloads(ruby));
        Require(!c.Installed(ruby));
        await c.Install(ruby);
        Require(c.Installed(ruby)&&Cloud.Digest(c.Rom(ruby))==ruby.sha);
        Record("GBA delete & reinstall PASS");
        Record(await c.Play(Cloud.Games.Single(x=>!x.IsFan&&x.code=="BPEE")));
        Record("GBA launch PASS");
        await c.Catalog();
        foreach(var game in Cloud.Games.Where(x=>x.Three)){
            await c.Sync(game);
            if(game.NeedsFile)Require(!c.Installed(game));
            else Require(c.Rom(game).Contains(Path.Combine("ROMs","3DS"))&&c.Rom(game).EndsWith(game.extension));
            bool rejected=false;
            try{using(var f=new MemoryStream(new byte[65536]))Cloud.ValidateCard(game,f);}
            catch(IOException){rejected=true;}
            Require(rejected);
            var probe=new Cloud(Path.Combine(dir,"save-test-"+Guid.NewGuid().ToString("N")));
            await probe.CheckMerge(game);
            Record(game.title+"  ·  save test PASS, RomM checks PASS");
        }
        Cloud.CheckLibrary(c);
        Record("20 games PASS");
        return 0;
    }catch(Exception e){Record(e.ToString());return 1;}
 }
}
public partial class Cloud{
    public static void CheckLibrary(Cloud c){
        if(!c.test)throw new Exception();
        var g=Games.First(x=>x.Three);
        var item=new Cartridge{id=g.id,rommId=99,extension=".cci",size=65536,pending=true};
        ReadCatalog(new[]{item});
        if(!g.NeedsFile||!g.checking||c.Installed(g))throw new Exception("pending");
        item.pending=false;
        item.sha=new string('a',64);
        ReadCatalog(new[]{item});
        string first=c.Rom(g);
        if(g.NeedsFile||g.checking||!first.EndsWith(".cci")||!first.Contains(Path.Combine("ROMs","3DS")))throw new Exception("catalog");
        item.extension=".3ds";item.sha=new string('b',64);
        ReadCatalog(new[]{item});
        if(!c.Rom(g).EndsWith(".3ds")||first==c.Rom(g))throw new Exception("cache");
        ReadCatalog(new Cartridge[0]);
        if(!g.NeedsFile||c.Installed(g))throw new Exception("stale");
    }
    public async Task CheckMerge(Game g){
        if(!test)throw new Exception();
        var b=new byte[g.SaveSize];new Random(g.id).NextBytes(b);
        BitConverter.GetBytes(0x42454546).CopyTo(b,b.Length-0x1f0);
        var remote=new Save{status="read",rev=42,sha=Hash(b),data=Convert.ToBase64String(b)};
        if(Directory.Exists(Path.GetDirectoryName(Local(g))))throw new Exception("early creation");
        await Merge(g,new Stamp(),null,remote);
        if(Path.GetFileName(Local(g))!="main"||Hash(Current(g))!=remote.sha||Load<Stamp>(Marker(g)).rev!=42)
            throw new Exception("restore");
        b[0]^=1;
        var newer=new Save{status="read",rev=43,sha=Hash(b),data=Convert.ToBase64String(b)};
        await Merge(g,remote,Current(g),newer);
        if(Hash(Current(g))!=newer.sha)throw new Exception("refresh");
        b[b.Length-0x1f0]=0;
        if(Valid(g,b))throw new Exception("validation");
        if(Directory.GetFiles(Path.Combine(home,"Backups",g.id.ToString())).Length!=2)throw new Exception("backups");
    }
}
