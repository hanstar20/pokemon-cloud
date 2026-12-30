using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Web.Script.Serialization;
using System.Threading;
using Playnite.SDK.Models;
using Playnite.Database;

class SetupLibrary {
    public class Entry {public int id {get;set;} public int gen {get;set;} public string title {get;set;}}
    [STAThread]
    static int Main(){
        try{Run();return 0;}catch(Exception ex){
            for(var e=ex;e!=null;e=e.InnerException){
                Console.WriteLine(e.GetType().Name);
                try{Console.WriteLine(e.Message);}catch{}
                try{Console.WriteLine(e.StackTrace);}catch{}
            }
            return 1;
        }
    }
    static void Run(){
        var pn=AppDomain.CurrentDomain.BaseDirectory;
        Directory.SetCurrentDirectory(pn);
        var n=Path.GetFullPath(Path.Combine(pn,".."));
        var project=Path.GetFullPath(Path.Combine(n,"..",".."));
        var dbPath=Path.Combine(pn,"library");
        var python=File.ReadAllText(Path.Combine(n,"pythonw.txt")).Trim();
        var script=Path.Combine(project,"native","pc_ds.py");
        if (!File.Exists(python)||!File.Exists(script)) throw new IOException("Launcher missing");
        var json=new JavaScriptSerializer();
        var entries=json.Deserialize<Entry[]>(File.ReadAllText(Path.Combine(n,"games.json")));
        using(var db=new GameDatabase(dbPath)){
            db.OpenDatabase();
            var platform=db.Platforms.FirstOrDefault(x=>x.Name=="Nintendo DS");
            if(platform==null){platform=new Platform{Name="Nintendo DS"};db.Platforms.Add(platform);}
            int index=0;
            foreach(var item in entries){
                string key="pokemon-cloud-"+item.id;
                var g=db.Games.FirstOrDefault(x=>x.GameId==key);
                string categoryName=item.gen+"\uC138\uB300";
                var cat=db.Categories.FirstOrDefault(x=>x.Name==categoryName);
                if(cat==null){cat=new Category{Name=categoryName};db.Categories.Add(cat);}
                if(g==null){
                    var action=new GameAction{
                        IsPlayAction=true, Type=GameActionType.File, Path=python, WorkingDir=n,
                        Name="Pokemon Cloud",Arguments="-B \""+script+"\" "+item.id,TrackingMode=TrackingMode.OriginalProcess
                    };
                    g=new Game(item.title){GameId=key, PlatformIds=new List<Guid>{platform.Id},CategoryIds=new List<Guid>{cat.Id},
                        GameActions=new ObservableCollection<GameAction>{action},IsInstalled=true,
                        InstallDirectory=n,SortingName=String.Format("{0}-{1:00}",item.gen,index)};
                    db.Games.Add(g);
                }
                if(String.IsNullOrEmpty(g.CoverImage)){
                    g.CoverImage=db.AddFile(Path.Combine(n,"art",item.id+".png"),g.Id,true,CancellationToken.None);
                    db.Games.Update(g);
                }
                if(!g.GameActions[0].IsPlayAction||!File.Exists(db.GetFullFilePath(g.CoverImage)))throw new Exception("Game not ready");
                Console.WriteLine(key+" "+g.Id);
                index++;
            }
        }
        if(!File.Exists("config.json"))File.WriteAllText("config.json",json.Serialize(new{
             DatabasePath=dbPath,Language="ko_KR",FirstTimeWizardComplete=true,CheckForLibraryUpdates=0,CheckForEmulatedLibraryUpdates=0}));
    }
}
