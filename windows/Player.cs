using System;
using System.IO;
using System.Text;
partial class Capes {
    public static string GamePath;
    static string Player(string pack){
        string loose=Path.Combine(pack,"entity","player.entity.json");
        if(File.Exists(loose))return File.ReadAllText(loose);
        string archive=Path.Combine(pack,"__brarchive","entity.brarchive");
        if(!File.Exists(archive))return null;
        using(var stream=File.OpenRead(archive))
        using(var reader=new BinaryReader(stream)){
            if(stream.Length<16 || reader.ReadUInt64()!=0x267052a0b125277dUL)return null;
            long count=reader.ReadUInt32(),start=16+256*count;
            if(start>stream.Length)return null;
            for(int i=0;i<count;i++){
                stream.Position=16+256L*i;
                if(reader.ReadByte()!=18 || Encoding.ASCII.GetString(reader.ReadBytes(18))!="player.entity.json")continue;
                stream.Position=16+256L*i+248;
                long offset=start+reader.ReadUInt32(),size=reader.ReadUInt32();
                if(size>4194304 || offset+size>stream.Length)return null;
                stream.Position=offset;
                return Encoding.UTF8.GetString(reader.ReadBytes((int)size));
            }
        }
        return null;
    }
    internal static string FindPlayer(){
        foreach(var root in new[]{GamePath,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Minecraft for Windows","Content")}){
            if(string.IsNullOrEmpty(root))continue;
            foreach(string relative in new[]{@"data\resource_packs",@"Content\data\resource_packs","resource_packs",""}){
                string path=Path.Combine(root,relative);
                if(!Directory.Exists(Path.Combine(path,"vanilla")))continue;
                string best=Player(Path.Combine(path,"vanilla"));
                Version version=new Version(0,0);
                foreach(var dir in Directory.GetDirectories(path,"vanilla_*")){
                    if(!Version.TryParse(Path.GetFileName(dir).Substring(8),out var v)||v<=version)continue;
                    var json=Player(dir);
                    if(json!=null){best=json;version=v;}
                }
                if(best!=null)return best;
            }
        }
        return null;
    }
}
