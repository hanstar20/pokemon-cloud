using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.IO.Path;

public sealed class Cartridge { public int id,rommId;public long size;public string sha,extension;public bool pending; }
public partial class Cloud {
    string AzRoot=>Combine(home,"Saves","3DS");
    string CatalogFile=>Combine(home,"Settings","romm-3ds-v1.json");
    string MainSave(Game g){
        var zero=new string('0',32);
        return Combine(AzRoot,"Azahar","sdmc","Nintendo 3DS",zero,zero,"title",
                       g.titleId.Substring(0,8),g.titleId.Substring(8),"data","00000001","main");
    }
    static void ReadCatalog(Cartridge[] entries){
        if(entries==null||entries.Any(item=>item==null||item.rommId<1||!Games.Any(g=>g.Three&&g.id==item.id)
            ||(item.extension!=".3ds"&&item.extension!=".cci")||item.size<=0x4200||item.size>4294967296L
            ||(item.pending?item.sha!=null:item.sha==null||item.sha.Length!=64||!item.sha.All(Uri.IsHexDigit)))
            ||entries.GroupBy(x=>x.id).Any(x=>x.Count()>1))throw new IOException("RomM 파일 정보 오류");
        foreach(var g in Games.Where(x=>x.Three)){
            var item=entries.SingleOrDefault(x=>x.id==g.id);
            g.checking=item?.pending??false;
            g.extension=item?.extension;
            g.sha=item?.sha;g.size=item?.size??0;
        }
    }
    public async Task Catalog(){
        var entries=await Call<Cartridge[]>("romm/3ds");
        ReadCatalog(entries);
        Write(CatalogFile,Json(entries));
    }
    public static void ValidateCard(Game g,Stream stream){
        if(!g.Three||stream.Length<=0x4200||stream.Length>4294967296L)throw new IOException("3DS 게임 파일 크기를 확인해 줘.");
        var header=new byte[0x4200];
        stream.Position=0;
        int n=0;
        while(n<header.Length){
            int count=stream.Read(header,n,header.Length-n);
            if(count==0)throw new IOException("파일을 읽을 수 없어.");
            n+=count;
        }
        stream.Position=0;
        var ascii=Encoding.ASCII;
        if(ascii.GetString(header,0x100,4)!="NCSD"||ascii.GetString(header,0x4100,4)!="NCCH")throw new IOException("RomM의 3DS 파일 형식을 확인해 줘.");
        if(BitConverter.ToUInt64(header,0x4118).ToString("x16")!=g.titleId||ascii.GetString(header,0x4150,16).TrimEnd('\0')!=g.code)
            throw new IOException(g.Name+"의 타이틀 ID 또는 게임 코드가 달라. RomM에서 파일을 확인해 줘.");
    }
}
