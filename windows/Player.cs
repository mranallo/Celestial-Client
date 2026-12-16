using System;
using System.IO;
using System.Text;
partial class Capes {
    public static string GamePath;
    static string ReadAsset(string pack,string section,string name){
        string loose=Path.Combine(pack,section,name);
        if(File.Exists(loose))return File.ReadAllText(loose);
        string archive=Path.Combine(pack,"__brarchive",section+".brarchive");
        if(!File.Exists(archive))return null;
        using(var stream=File.OpenRead(archive))
        using(var reader=new BinaryReader(stream)){
            if(stream.Length<16 || reader.ReadUInt64()!=0x267052a0b125277dUL)return null;
            long count=reader.ReadUInt32(),start=16+256*count;
            if(start>stream.Length)return null;
            for(int i=0;i<count;i++){
                stream.Position=16+256L*i;
                if(reader.ReadByte()!=name.Length || Encoding.ASCII.GetString(reader.ReadBytes(name.Length))!=name)continue;
                stream.Position=16+256L*i+248;
                long offset=start+reader.ReadUInt32(),size=reader.ReadUInt32();
                if(size>4194304 || offset+size>stream.Length)return null;
                stream.Position=offset;
                return Encoding.UTF8.GetString(reader.ReadBytes((int)size));
            }
        }
        return null;
    }
    internal static string FindPlayer()=>FindAsset("entity","player.entity.json");
    internal static string FindAsset(string section,string name){
        foreach(var root in new[]{GamePath,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Minecraft for Windows","Content")}){
            if(string.IsNullOrEmpty(root))continue;
            foreach(string relative in new[]{@"data\resource_packs",@"Content\data\resource_packs","resource_packs",""}){
                string path=Path.Combine(root,relative);
                if(!Directory.Exists(Path.Combine(path,"vanilla")))continue;
                string best=ReadAsset(Path.Combine(path,"vanilla"),section,name);
                Version version=new Version(0,0);
                foreach(var dir in Directory.GetDirectories(path,"vanilla_*")){
                    if(!Version.TryParse(Path.GetFileName(dir).Substring(8),out var v)||v<=version)continue;
                    var json=ReadAsset(dir,section,name);
                    if(json!=null){best=json;version=v;}
                }
                if(best!=null)return best;
            }
        }
        return null;
    }
}
