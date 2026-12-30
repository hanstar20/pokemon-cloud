using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Reflection;
using Path=System.IO.Path;
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly: AssemblyTitle("Pokemon Cloud")]
[assembly: AssemblyProduct("Pokemon Cloud")]
[assembly: AssemblyVersion("1.7.0.0")]

class Launcher {
    Window win;
    Cloud cloud;
    Game game;
    Game lastGba,lastDs,lastThree,lastFan;
    bool busy,editor,playing;
    int capture=-1;
    Prefs draft;
    const string Tip="게임 안에서 레포트를 쓴 뒤 Esc로 종료하면 자동으로 동기화돼.";
    string[] labels="위|아래|왼쪽|오른쪽|A|B|X|Y|L|R|START|SELECT|배속 전환|누르는 동안 배속|전체 화면".Split('|');
    string[] speeds="1.5 2 3 4 5 0".Split(' ');
    Button[] keybuttons=new Button[15];
    Dictionary<string,Button> rates=new Dictionary<string,Button>();
    Dictionary<Game,Button> tiles=new Dictionary<Game,Button>();
    Dictionary<Game,BitmapImage> art=new Dictionary<Game,BitmapImage>();
    Dictionary<Game,TextBlock> tags=new Dictionary<Game,TextBlock>();
    Dictionary<Key,string> mapping=new Dictionary<Key,string>{
        {Key.Up,"up"},{Key.Down,"down"},{Key.Left,"left"},{Key.Right,"right"},{Key.Return,"enter"},
        {Key.Space,"space"},{Key.Tab,"tab"},{Key.Back,"backspace"},{Key.LeftShift,"lshift"},{Key.RightShift,"rshift"},
        {Key.LeftCtrl,"lctrl"},{Key.RightCtrl,"rctrl"}
    };
    T Find<T>(string name)where T:FrameworkElement=>(T)win.FindName(name);
    TextBlock Txt(string name)=>Find<TextBlock>(name);
    Button Btn(string name)=>Find<Button>(name);
    static Brush Color(string value)=>new BrushConverter().ConvertFromString(value) as Brush;
    Brush mint=Color("#67E6C2"), subtle=Color("#A5B3CA"),normal=Color("#1B2539"),selected=Color("#1A383E");
    static string Display(string key){
        switch(key){
        case "up":return "↑";case "down":return "↓";case "left":return "←";case "right":return "→";
        case "lshift":return "L Shift";case "rshift":return "R Shift";case "lctrl":return "L Ctrl";case "rctrl":return "R Ctrl";
        case "enter":return "Enter";case "space":return "Space";case "tab":return "Tab";case "backspace":return "Backspace";
        default:return key.StartsWith("num")?key.Substring(3):key.ToUpperInvariant();
        }
    }
    void Online(bool b){
        Txt("Status").Text=b?"클라우드 연결됨":"오프라인 · 재연결";
        Find<Ellipse>("Dot").Fill=b?mint:Color("#FEC46E");
    }
    bool? Choose(string s){
        var result=MessageBox.Show(win,s,"Pokemon Cloud",MessageBoxButton.YesNoCancel,MessageBoxImage.Question,MessageBoxResult.Cancel);
        return result==MessageBoxResult.Cancel?(bool?)null:result==MessageBoxResult.Yes;
    }
    void ShowProgress(string text,int n){
        Txt("Message").Text=text;
        var bar=Find<ProgressBar>("Progress");
        bar.Visibility=n>=-1?Visibility.Visible:Visibility.Collapsed;
        Txt("Engine").Visibility=n>=-1?Visibility.Collapsed:Visibility.Visible;
        bar.IsIndeterminate=n==-1;
        bar.Value=Math.Max(0,n);
    }
    void SetBusy(bool value){
        busy=value;
        foreach(var n in new[]{"Connect","Play","OpenRom","OpenSave","OpenData","Settings","Cancel","Apply","Reset","GbaTab","DsTab","ThreeTab","FanTab"})Btn(n).IsEnabled=!busy;
        Btn("Remove").IsEnabled=!busy&&cloud.Downloads(game).Length>0;
        Find<Grid>("Editor").IsEnabled=!busy;
        foreach(var b in tiles.Values)b.IsHitTestVisible=b.Focusable=!busy;
    }
    async Task Run(Func<Task> work){
        if(busy)return;
        SetBusy(true);
        try{await work();}
        catch(Exception e){
            if(e is HttpRequestException || e is TaskCanceledException)Online(false);
            string error=e is HttpRequestException || e is TaskCanceledException?"Tailscale과 사무실 서버 연결을 확인해 줘.":e.Message;
            ShowProgress(error.Split('\n')[0],-2);
            if(!(e is OperationCanceledException))MessageBox.Show(win,error,"Pokemon Cloud",MessageBoxButton.OK,MessageBoxImage.Warning);
        }finally{SetBusy(false);Select(game);}
    }
    async Task Refresh(){
        ShowProgress("서버와 설정 확인 중",-1);
        bool ok=await cloud.Refresh();
        if(ok)await cloud.Catalog();
        ShowProgress(ok?Tip:"클라우드 연결과 설정을 확인해 줘. 연결 상태를 누르면 다시 시도해.",-2);
    }
    async Task Launch(){
        playing=true;
        try{
            bool checkingOnly=game.NeedsFile;
            bool online=await cloud.Refresh();
            if(game.Three&&online)await cloud.Catalog();
            Select(game);
            var g=game;
            if(g.NeedsFile){
                if(!online)throw new IOException("Tailscale에 연결한 뒤 RomM을 확인해 줘.");
                if(g.checking){ShowProgress("RomM 파일 검증 중   ·   완료되면 자동으로 목록을 갱신해.",-2);return;}
                ShowProgress("RomM의 Nintendo 3DS에 호환 파일을 올린 뒤 이 창으로 돌아와 줘.",-2);
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("http://"+Cloud.Read("server-ip.txt")+":18981/"){UseShellExecute=true});
                return;
            }
            if(checkingOnly){ShowProgress("RomM 확인 완료   ·   실행 버튼을 눌러 줘.",-2);return;}
            if(g.Three&&Cloud.PlusKeyIssue(cloud.profile.prefs)!=null){
                Edit(true);Txt("KeyHelp").Text=Cloud.PlusKeyIssue(cloud.profile.prefs);return;
            }
            string done=await Task.Run(()=>cloud.Play(g));
            ShowProgress(done,-2);
            if(win.WindowState==WindowState.Minimized)win.WindowState=WindowState.Normal;
            win.Activate();
        }finally{playing=false;}
    }
    static BitmapImage Media(string name){
        var b=new BitmapImage();
        using(var f=Cloud.Resource(name)){b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=f;b.EndInit();b.Freeze();}
        return b;
    }
    void MakeTile(Game g){
        var image=new BitmapImage();
        using(var input=Cloud.Resource(g.id+".png")){
            image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.StreamSource=input;image.EndInit();
            image.Freeze();
        }
        art[g]=Media("hero"+g.id+".png");
        var stack=new StackPanel{Width=g.IsFan?174:130};
        var pic=new Image{Source=image,Width=g.IsFan?169:124,Height=g.IsFan?161:116,Stretch=Stretch.Uniform};
        RenderOptions.SetBitmapScalingMode(pic,BitmapScalingMode.HighQuality);
        pic.Clip=new RectangleGeometry(new Rect(0,0,pic.Width,pic.Height),6,6);
        stack.Children.Add(pic);
        stack.Children.Add(new TextBlock{Text=g.Name,TextAlignment=TextAlignment.Center,FontSize=15,Margin=new Thickness(0,9,0,3)});
        var tag=new TextBlock{FontWeight=FontWeights.Normal,FontSize=12,TextAlignment=TextAlignment.Center};
        if(g.IsFan)stack.Children.Add(new TextBlock{Text="v"+g.version+"   ·   한글 패치",FontSize=12,Margin=new Thickness(0,1,0,7),Foreground=subtle,TextAlignment=TextAlignment.Center});
        stack.Children.Add(tag);tags[g]=tag;
        var tile=new Button{Content=stack,Margin=new Thickness(5,0,5,0),Padding=new Thickness(0),BorderThickness=new Thickness(2),ToolTip=g.title};
        tile.Click+=(s,e)=>{if(!busy)Select(g);};
        tiles[g]=tile;
    }
    void Select(Game g){
        if(game==null||game.Group!=g.Group){
            bool gba=g.Gba;
            Txt("Total").Text=Cloud.Games.Count(x=>x.Group==g.Group).ToString();
            Find<UniformGrid>("Gen4").Height=g.IsFan?278:195;
            foreach(var element in new[]{"Row2","Rule2","Gen5"})Find<FrameworkElement>(element).Visibility=g.IsFan?Visibility.Collapsed:Visibility.Visible;
            Find<Border>("FanNote").Visibility=g.IsFan?Visibility.Visible:Visibility.Collapsed;
            foreach(var id in new[]{1,2}){
                var row=Find<UniformGrid>("Gen"+(id+3));
                row.Children.Clear();
                row.Columns=g.Three?2:gba?3:4;
                var rule=Find<Border>("Rule"+id);
                rule.Margin=new Thickness(gba||g.Three?119:56,rule.Margin.Top,0,0);
            }
            foreach(var item in Cloud.Games.Where(x=>x.Group==g.Group)){
                bool second=g.IsFan?false:g.Three?(item.id==11||item.id==12):gba?(item.code=="BPRE"||item.code=="BPGE"):item.gen==5;
                Find<UniformGrid>(second?"Gen5":"Gen4").Children.Add(tiles[item]);
            }
            Txt("Row1").Text=g.IsFan?"GBA 기반 팬게임":g.Three?"6세대  ·  칼로스":gba?"3세대  ·  호연":"4세대";
            Txt("Row2").Text=g.Three?"6세대  ·  호연":gba?"3세대  ·  호연":"5세대";
            foreach(var n in new[]{"GbaTab","DsTab","ThreeTab","FanTab"}){
                bool active=n==(g.IsFan?"FanTab":g.Three?"ThreeTab":gba?"GbaTab":"DsTab");
                Btn(n).Background=active?selected:normal;
                Btn(n).Foreground=active?mint:subtle;
            }
        }
        if(g.IsFan){lastFan=g;Txt("FanPath").Text="Saves   /   FanGames   /   "+g.fan;}else if(g.Three)lastThree=g;else if(g.Gba)lastGba=g;else lastDs=g;
        game=g;
        foreach(var kv in tiles){
            bool chosen=kv.Key==g,local=cloud.Installed(kv.Key);
            kv.Value.Background=chosen?selected:normal;
            kv.Value.BorderBrush=chosen?mint:Color("#2D3A57");
            tags[kv.Key].Text=kv.Key.checking?"파일 확인 중":kv.Key.NeedsFile?"호환 파일 필요":local?"•  설치됨":"↓  "+kv.Key.size/1048576+" MB";
            tags[kv.Key].Foreground=chosen?mint:subtle;
        }
        var p=cloud.profile.prefs;
        Find<Image>("Hero").Source=art[g];
        Txt("Title").Text=g.title;
        Txt("Badge").Text=g.IsFan?"GBA   ·   팬게임":g.platform.ToUpperInvariant()+"   ·   "+g.gen+"세대";
        string engine=g.Three?"AzaharPlus":g.Gba?"mGBA":"melonDS DS";
        Txt("Engine").Text=engine+"   /   v1.7";
        Txt("Size").Text=g.NeedsFile?(cloud.PlusReady?"엔진 설치됨":"엔진 자동 설치"):(g.IsFan?"v"+g.version+"   ·   한글 패치":g.Gba?"한글판   ·   Game Boy Advance":g.Three?"한글판   ·   Nintendo 3DS":"한글판   ·   Nintendo DS")+"   ·   "+g.size/1048576+" MB";
        Txt("Fast").Text=Display(p.keys[12])+"    "+p.Rate;
        Txt("Hold").Text=Display(p.keys[13]);
        Btn("Remove").IsEnabled=!busy&&cloud.Downloads(g).Length>0;
        bool save=File.Exists(cloud.Local(g));
        Txt("SaveTitle").Text=g.NeedsFile?"RomM 라이브러리":save?"이 PC에 레포트가 있어":g.IsFan?"팬게임 전용 세이브":"클라우드 레포트";
        Txt("SaveInfo").Text=save?"PC 레포트   ·   "+File.GetLastWriteTime(cloud.Local(g)).ToString("yyyy.MM.dd  HH:mm"):"실행할 때 클라우드 레포트 확인";
        if(g.NeedsFile)Txt("SaveInfo").Text=g.checking?"RomM 파일 검증 중":"RomM  ·  .3ds / .cci";
        Txt("PlayLabel").Text=g.checking?"다시 확인":g.NeedsFile?"RomM 열기":!cloud.Installed(g)?"설치 후 실행":save?"이어서 하기":"게임 시작";
        Btn("Play").ToolTip=g.checking?"검증이 끝나면 자동으로 갱신돼.":g.NeedsFile?"RomM의 Nintendo 3DS에 호환 파일을 한 번만 올려 줘.":(g.Three?(cloud.PlusReady?"":"첫 실행 시 AzaharPlus 약 109 MB 설치\n"):(cloud.Ready?"":"첫 실행 시 엔진 약 67 MB 설치\n"))+"서버의 최신 저장본을 확인한 뒤 실행";
    }
    void MakeEditor(){
        for(int i=0;i<26;i++)mapping[(Key)((int)Key.A+i)]=((char)('a'+i)).ToString();
        for(int i=0;i<10;i++)mapping[(Key)((int)Key.D0+i)]="num"+i;
        for(int i=0;i<12;i++)mapping[(Key)((int)Key.F1+i)]="f"+(i+1);
        int[] order={0,4,10,1,5,11,2,6,12,3,7,13,8,9,14};
        foreach(int index in order){
            var row=new Grid{Margin=new Thickness(6,3,6,3),Background=normal};
            row.Children.Add(new TextBlock{Text=labels[index],VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(15,0,0,0),FontWeight=FontWeights.Bold});
            var b=new Button{Width=117,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,4,5,4),Padding=new Thickness(0),FontFamily=new FontFamily("Segoe UI, Malgun Gothic")};
            b.Click+=(s,e)=>{capture=capture==index?-1:index;DrawEditor();};
            keybuttons[index]=b;
            row.Children.Add(b);
            Find<UniformGrid>("Bindings").Children.Add(row);
        }
        foreach(var speed in speeds){
            var b=new Button{Width=89,Height=43,Padding=new Thickness(0),Margin=new Thickness(0,0,8,0),Content=speed=="0"?"무제한":speed+"×"};
            rates[speed]=b;
            b.Click+=(s,e)=>{capture=-1;draft.speed=speed;DrawEditor();};
            Find<StackPanel>("Rates").Children.Add(b);
        }
        win.PreviewKeyDown+=(s,e)=>{
            if(!editor||busy)return;
            if(capture<0){if(e.Key==Key.Escape){Edit(false);e.Handled=true;}return;}
            if(e.Key==Key.System)return;
            e.Handled=true;
            if(e.IsRepeat)return;
            if(e.Key!=Key.Escape){
                var pressed=e.Key==Key.ImeProcessed?e.ImeProcessedKey:e.Key;
                if(!mapping.TryGetValue(pressed,out var code)){Txt("KeyHelp").Text="영문, 숫자, 방향키, Shift, Ctrl, Enter, Space, Tab, Backspace, F1~F12를 사용할 수 있어.";return;}
                int other=Array.IndexOf(draft.keys,code);
                if(other>=0)draft.keys[other]=draft.keys[capture];
                draft.keys[capture]=code;
            }
            capture=-1;DrawEditor();
        };
    }
    void DrawEditor(){
        Txt("KeyHelp").Text=capture<0?"버튼을 선택한 뒤 새 키를 눌러 줘. 이미 쓰는 키는 서로 바뀌어. Esc는 게임 종료 키야.":labels[capture]+"에 사용할 키를 눌러 줘. Esc로 변경을 취소할 수 있어.";
        for(int i=0;i<keybuttons.Length;i++){
            keybuttons[i].Content=capture==i?"키 입력…":Display(draft.keys[i]);
            keybuttons[i].BorderBrush=capture==i?mint:Brushes.Transparent;
            keybuttons[i].Foreground=capture==i?mint:Brushes.White;
        }
        foreach(var kv in rates){
            kv.Value.Background=kv.Key==draft.speed?mint:Color("#28354B");
            kv.Value.Foreground=kv.Key==draft.speed?normal:Brushes.White;
        }
    }
    void Edit(bool show){
        editor=show;capture=-1;
        Find<Grid>("Library").Visibility=show?Visibility.Collapsed:Visibility.Visible;
        Find<Grid>("Editor").Visibility=show?Visibility.Visible:Visibility.Collapsed;
        Btn("Settings").Visibility=show?Visibility.Collapsed:Visibility.Visible;
        Btn("Connect").IsHitTestVisible=!show;Btn("Connect").Focusable=!show;
        if(show){
            draft=Cloud.Parse<Prefs>(Cloud.Json(cloud.profile.prefs));
            Find<CheckBox>("Mute").IsChecked=draft.mute;DrawEditor();
        }
        bool plus=game.Three;
        Find<CheckBox>("Mute").IsEnabled=!plus;
        ShowProgress(show?(plus?"AzaharPlus는 배속 중 자동 음소거를 지원하지 않아. Ctrl + M으로 소리를 켜고 끌 수 있어.":"배속은 목표 속도야. 실제 속도는 PC 성능에 따라 달라져."):Tip,-2);
    }
    void OpenFolder(string path){
        if(busy)return;
        try{
            Directory.CreateDirectory(path);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path){UseShellExecute=true});
        }catch(Exception ex){MessageBox.Show(win,"폴더를 열 수 없어.\n"+ex.Message,"Pokemon Cloud");}
    }
    async Task RemoveGame(){
        var g=game;
        var files=cloud.Downloads(g);
        if(files.Length==0)return;
        long mb=files.Sum(p=>new FileInfo(p).Length)/1048576;
        string question=g.title+"의 다운로드 파일 "+files.Length+"개 ("+mb+" MB)를 이 PC에서 영구 삭제할까?\n\n"
            +"레포트, 백업, 설정과 RomM 서버 원본은 유지돼.\n다시 플레이할 때 서버에서 다운로드할 수 있어.\n\n"+cloud.RomDir(g);
        if(MessageBox.Show(win,question,"다운로드한 게임 삭제",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        ShowProgress("다운로드한 ROM 확인 중",-1);
        await Task.Run(()=>cloud.RemoveDownloads(g,files));
        ShowProgress(g.Name+"   ·   이 PC의 ROM을 삭제했어. 레포트와 백업은 그대로야.",-2);
    }
    public Launcher(Cloud c){
        cloud=c;
        win=(Window)XamlReader.Parse(Cloud.Read("Main.xaml"));
        var area=SystemParameters.WorkArea;
        win.Width=Math.Min(win.Width,area.Width);win.Height=Math.Min(win.Height,area.Height);
        win.MinWidth=Math.Min(win.MinWidth,area.Width);win.MinHeight=Math.Min(win.MinHeight,area.Height);
        cloud.Report=(s,n)=>win.Dispatcher.Invoke(()=>ShowProgress(s,n));
        cloud.Decide=s=>win.Dispatcher.Invoke(()=>Choose(s));
        cloud.Connected=b=>win.Dispatcher.Invoke(()=>Online(b));
        var logo=Media("ball.png");win.Icon=logo;Find<Image>("Ball").Source=logo;
        Find<Image>("Pika").Source=Media("pixel25.png");
        Find<Image>("Sky").Source=new CroppedBitmap(Media("world.png"),new Int32Rect(603,512,742,512));
        foreach(var g in Cloud.Games)MakeTile(g);
        Txt("Total").Text=Cloud.Games.Length.ToString();
        lastFan=Cloud.Games.First(g=>g.IsFan);
        Btn("FanTab").Click+=(s,e)=>Select(lastFan);
        lastGba=Cloud.Games.First(g=>g.Gba&&!g.IsFan);
        lastDs=Cloud.Games.First(g=>!g.Gba);
        lastThree=Cloud.Games.First(g=>g.Three);
        Btn("ThreeTab").Click+=async(s,e)=>{Select(lastThree);if(win.IsActive)await Run(Refresh);};
        Btn("GbaTab").Click+=(s,e)=>Select(lastGba);
        Btn("DsTab").Click+=(s,e)=>Select(lastDs);
        Select(File.Exists(c.Recent)?c.Last:lastDs);MakeEditor();
        Btn("OpenData").Click+=(s,e)=>OpenFolder(cloud.home);
        Btn("OpenRom").Click+=(s,e)=>OpenFolder(cloud.RomDir(game));
        Btn("OpenSave").Click+=(s,e)=>OpenFolder(cloud.SaveDir(game));
        Btn("Remove").Click+=async(s,e)=>await Run(RemoveGame);
        Btn("Play").Click+=async(s,e)=>await Run(Launch);
        var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};
        Btn("Connect").Click+=async(s,e)=>{timer.Start();await Run(Refresh);};
        Btn("Settings").Click+=async(s,e)=>await Run(async()=>{await Refresh();Edit(true);});
        Btn("Cancel").Click+=(s,e)=>Edit(false);
        Btn("Reset").Click+=(s,e)=>{draft=new Prefs();capture=-1;Find<CheckBox>("Mute").IsChecked=draft.mute;DrawEditor();};
        Btn("Apply").Click+=async(s,e)=>await Run(async()=>{
            draft.mute=Find<CheckBox>("Mute").IsChecked==true;
            if(game.Three&&Cloud.PlusKeyIssue(draft)!=null){Txt("KeyHelp").Text=Cloud.PlusKeyIssue(draft);return;}
            try{await cloud.SetPrefs(draft);}
            catch(InvalidOperationException){Edit(false);throw;}
            Edit(false);ShowProgress(cloud.profile.pending?"이 PC에 설정 저장 완료   ·   재연결 시 동기화":"설정 저장 완료   ·   다음 실행부터 적용돼.",-2);
        });
        win.Closing+=(s,e)=>{if(busy&&playing){e.Cancel=true;MessageBox.Show(win,"게임 종료와 저장 동기화가 끝나면 런처를 닫을 수 있어.","Pokemon Cloud");}};
        bool loaded=false;
        DateTime until=DateTime.MinValue;
        Func<Task> update=async()=>{
            if(!game.Three||busy||editor||!win.IsActive)return;
            SetBusy(true);
            try{
                bool missing=game.NeedsFile;
                await cloud.Catalog();
                Select(game);
                if(missing&&!game.NeedsFile)ShowProgress("RomM 확인 완료   ·   설치 후 실행을 눌러 줘.",-2);
                else if(game.checking)ShowProgress("RomM 파일 검증 중   ·   완료되면 자동으로 목록을 갱신해.",-2);
            }catch(Exception){until=DateTime.MinValue;timer.Stop();ShowProgress("RomM 조회 실패   ·   상단 연결 상태를 눌러 다시 시도해 줘.",-2);}
            finally{SetBusy(false);}
        };
        timer.Tick+=async(s,e)=>{
            if(Cloud.Games.Any(x=>x.checking)||(DateTime.UtcNow<until&&game.NeedsFile))await update();
        };
        win.Activated+=async(s,e)=>{
            if(!loaded||!game.Three||busy||editor)return;
            until=DateTime.UtcNow.AddMinutes(2);
            timer.Start();
            await update();
        };
        win.Closed+=(s,e)=>timer.Stop();
        win.Loaded+=async(s,e)=>{await Run(Refresh);loaded=true;timer.Start();};
    }
#if TESTS
    void Preview(string name){
        var view=(FrameworkElement)win.Content;
        view.Measure(new Size(1000,692));view.Arrange(new Rect(0,0,1000,692));view.UpdateLayout();
        var bmp=new RenderTargetBitmap(1000,692,96,96,PixelFormats.Pbgra32);
        bmp.Render(view);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
        using(var f=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name)))encoder.Save(f);
    }
    public static void TestLayout(Cloud c){
        var app=new Application();
        var ui=new Launcher(c);
        ui.Online(true);
        ui.Btn("DsTab").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(!ui.Btn("Remove").IsEnabled||!ui.Btn("OpenSave").IsEnabled)throw new Exception("management buttons");
        ui.Preview("home.png");
        ui.Btn("GbaTab").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(!ui.game.Gba||ui.Find<UniformGrid>("Gen4").Children.Count!=3||ui.Find<UniformGrid>("Gen5").Children.Count!=2)throw new Exception("GBA layout");
        ui.Preview("gba.png");
        ui.Btn("ThreeTab").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(!ui.game.Three||ui.Find<UniformGrid>("Gen4").Children.Count!=2||ui.Find<UniformGrid>("Gen5").Children.Count!=2)throw new Exception("3DS layout");
        ui.Preview("three.png");
        ui.Btn("FanTab").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(ui.Find<UniformGrid>("Gen4").Children.Count!=3||ui.Find<UniformGrid>("Gen5").Children.Count!=0)throw new Exception("fan layout");
        ui.Select(Cloud.Games.Single(g=>g.fan=="Unbound"));
        ui.Preview("fans.png");ui.Select(ui.lastThree);
        ui.Edit(true);ui.Preview("keys.png");
        ui.rates["5"].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        ui.keybuttons[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        using(var src=new System.Windows.Interop.HwndSource(new System.Windows.Interop.HwndSourceParameters("key test"){WindowStyle=0,Width=1,Height=1})){
            ui.win.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,src,0,Key.Z){RoutedEvent=Keyboard.PreviewKeyDownEvent});
        }
        var cfg=c.Config(ui.draft);
        if(ui.draft.keys[4]!="z"||ui.draft.keys[5]!="x"||ui.draft.speed!="5"||!cfg.Contains("input_player1_a = \"z\"")||!cfg.Contains("fastforward_ratio = \"5.000000\""))throw new Exception("Binding or speed test failed");
        ui.Btn("Reset").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(ui.draft.keys[4]!="x"||ui.draft.speed!="3")throw new Exception("Default test failed");
    }
#endif
    [STAThread] static int Main(string[] args){
        EnablePaths();
        try{
            using(var mutex=new Mutex(true,@"Local\PokemonCloud.NDS.v1",out bool first)){
                if(!first){MessageBox.Show("이미 실행 중인 Pokemon Cloud 창을 확인해 줘.");return 0;}
                var app=new Application();
                var ui=new Launcher(new Cloud());
                return app.Run(ui.win);
            }
        }catch(Exception e){
            MessageBox.Show(e.Message,"Pokemon Cloud");
            return 1;
        }
    }
    public static void EnablePaths(){
        AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling",false);
        AppContext.SetSwitch("Switch.System.IO.BlockLongPaths",false);
    }
}
