using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Diagnostics;
using System.Text;
using System.Collections.Generic;
using System.Threading.Tasks;
using static System.IO.Path;

public partial class Cloud {
    const string PlusHash="ab50c42526ec73f126d5ff434d3b257aa73f0457ee1a8e79231abb5cb95017fe";
    const string ExeHash="7049b212c5b6c743bacd7b57b108dbfbca67bbdb5a7f467994801407dc8b5539";
    const string PlusFolder="azaharplus-2127.1-A-windows";
    public string PlusDir=>Combine(home,"Emulators",PlusFolder);
    public string PlusExe=>Combine(PlusDir,"azahar.exe");
    public bool PlusReady=>File.Exists(PlusExe)&&File.Exists(Combine(PlusDir,".installed"));
    public string PlusIni=>Combine(PlusDir,"user","config","qt-config.ini");
    public async Task PreparePlus(){
        if(!PlusReady||Digest(PlusExe)!=ExeHash){
            string archive=Combine(home,"Emulators","plus-"+PlusHash.Substring(0,12)+".zip");
            if(!File.Exists(archive)||Digest(archive)!=PlusHash){
                if(File.Exists(archive))File.Delete(archive);
                await Download("runtime/"+PlusHash,archive,PlusHash,"AzaharPlus 다운로드");
            }
            Report("AzaharPlus 2127.1-A 설치 중",-1);
            string stage=Combine(home,"Emulators","plus-"+Guid.NewGuid().ToString("N").Substring(0,8));
            ZipFile.ExtractToDirectory(archive,stage);
            string folder=Combine(stage,PlusFolder);
            if(Digest(Combine(folder,"azahar.exe"))!=ExeHash)throw new IOException("AzaharPlus 실행 파일 검증 실패");
            Directory.CreateDirectory(Combine(folder,"user","config"));
            Write(Combine(folder,".installed"),PlusHash);
            if(Directory.Exists(PlusDir))Directory.Move(PlusDir,stage+"-previous");
            Directory.Move(folder,PlusDir);
            if(!Directory.EnumerateFileSystemEntries(stage).Any())Directory.Delete(stage);
            File.Delete(archive);
        }
        Directory.CreateDirectory(GetDirectoryName(PlusIni));
        Directory.CreateDirectory(Combine(AzRoot,"Azahar","sdmc"));
        Directory.CreateDirectory(Combine(PlusDir,"user","nand"));
    }

    static int QtCode(string key){
        if(key.Length==1)return char.ToUpperInvariant(key[0]);
        if(key.StartsWith("num"))return key[3];
        if(key.StartsWith("f"))return 0x100002f+int.Parse(key.Substring(1));
        switch(key){
            case "up":return 0x1000013;
            case "down":return 0x1000015;
            case "left":return 0x1000012;
            case "right":return 0x1000014;
            case "lshift":case "rshift":return 0x1000020;
            case "lctrl":case "rctrl":return 0x1000021;
            case "enter":return 0x1000004;
            case "space":return 0x20;
            case "backspace":return 0x1000003;
            case "tab":return 0x1000001;
            default:throw new IOException("AzaharPlus에서 지원하지 않는 키야.");
        }
    }
    static string KeySeq(string key){
        if(key.StartsWith("num"))return key.Substring(3);
        if(key=="enter")return "Return";
        return char.ToUpperInvariant(key[0])+key.Substring(1);
    }
    public static string PlusKeyIssue(Prefs p){
        if(p.keys.Select(QtCode).Distinct().Count()!=p.keys.Length)
            return "AzaharPlus는 좌우 Shift 또는 Ctrl을 구분하지 않아. 중복된 키를 바꿔 줘.";
        if(p.keys.Skip(12).Any(k=>k.EndsWith("shift")||k.EndsWith("ctrl")))
            return "AzaharPlus 배속과 전체 화면에는 Shift 또는 Ctrl 단독 키를 지정할 수 없어.";
        return null;
    }
    public void WritePlusConfig(){
        var p=profile.prefs;
        var issue=PlusKeyIssue(p);
        if(issue!=null)throw new IOException(issue);
        var sections=new Dictionary<string,Dictionary<string,string>>();
        string section="";
        if(File.Exists(PlusIni))foreach(var line in File.ReadAllLines(PlusIni)){
            if(line.StartsWith("[")&&line.EndsWith("]")){
                section=line.Substring(1,line.Length-2);
                if(!sections.ContainsKey(section))sections[section]=new Dictionary<string,string>();
            }else if(section.Length>0&&line.IndexOf('=')>0){
                int ix=line.IndexOf('=');
                sections[section][line.Substring(0,ix)]=line.Substring(ix+1);
            }
        }
        void Set(string s,string name,string value){
            if(!sections.ContainsKey(s))sections[s]=new Dictionary<string,string>();
            var block=sections[s];
            block[name]=value;
            if(!name.EndsWith(@"\size"))block[name+@"\default"]="false";
        }
        void Shortcut(string name,string value){
            var id=name.Replace(" ","%20").Replace("(","%28").Replace(")","%29");
            Set("UI",@"Shortcuts\Main%20Window\"+id+@"\KeySeq",value);
        }
        Set("Data%20Storage","use_virtual_sd","true");
        Set("Data%20Storage","use_custom_storage","true");
        Set("Data%20Storage","sdmc_directory",Combine(AzRoot,"Azahar","sdmc").Replace('\\','/')+"/");
        Set("Data%20Storage","nand_directory",Combine(PlusDir,"user","nand").Replace('\\','/')+"/");
        Set("Miscellaneous","check_for_update_on_start","false");
        var roms=Combine(home,"ROMs","3DS").Replace('\\','/');
        string before;
        if(!sections.ContainsKey("UI")||!sections["UI"].TryGetValue(@"Paths\romsPath",out before)||before!=roms)
            Set("UI",@"Paths\recentFiles","");
        Set("UI",@"Paths\romsPath",roms);
        Set("UI","firstStart","false");
        Set("UI","confirmClose","false");
        Set("UI","singleWindowMode","true");
        Set("UI","fullscreen","false");
        Set("Renderer","frame_limit","100");
        Set("Renderer","turbo_limit",p.speed=="1.5"?"150":(int.Parse(p.speed)*100).ToString());
        if(test)Set("Audio","volume","0");
        Set("Controls","profile","0");
        Set("Controls",@"profiles\size","1");
        const string profileKey=@"profiles\1\";
        Set("Controls",profileKey+"name","Pokemon Cloud");
        var names="up down left right a b x y l r start select".Split(' ');
        var pad=new List<string>{"engine:analog_from_button","modifier_scale:0.500000"};
        for(int i=0;i<names.Length;i++){
            var key=QtCode(p.keys[i]).ToString();
            Set("Controls",profileKey+"button_"+names[i],"\"code:"+key+",engine:keyboard\"");
            if(i<4)pad.Add(names[i]+":code$0"+key+"$1engine$0keyboard");
        }
        Set("Controls",profileKey+"circle_pad","\""+string.Join(",",pad)+"\"");
        foreach(var name in new[]{"Exit Fullscreen","Stop Emulation","Continue/Pause Emulation","Restart Emulation",
            "Load Amiibo","Remove Amiibo","Rotate Screens Upright","Swap Screens","Toggle Custom Textures","Toggle Screen Layout"})
            Shortcut(name,"");
        Shortcut("Exit Azahar","Esc");
        Shortcut("Fullscreen",KeySeq(p.keys[14]));
        Shortcut("Toggle Turbo Mode",KeySeq(p.keys[12]));
        Shortcut("Turbo Mode (Hold)",KeySeq(p.keys[13]));
        var output=new StringBuilder();
        foreach(var kv in sections){
            output.AppendLine("["+kv.Key+"]");
            foreach(var item in kv.Value)output.AppendLine(item.Key+"="+item.Value);
            output.AppendLine();
        }
        Write(PlusIni,output.ToString());
    }
    public ProcessStartInfo StartPlus(string path){
        if(!PlusReady||Digest(PlusExe)!=ExeHash)throw new IOException("AzaharPlus 설치를 확인해 줘.");
        WritePlusConfig();
        return new ProcessStartInfo(PlusExe,"\""+path+"\""){
            WorkingDirectory=PlusDir,UseShellExecute=false,CreateNoWindow=true,
            WindowStyle=test?ProcessWindowStyle.Hidden:ProcessWindowStyle.Normal
        };
    }
}
