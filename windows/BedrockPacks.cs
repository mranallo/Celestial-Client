using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

// Only Celestial-owned pack directories may be replaced. Leave worlds and unrelated packs alone.
sealed class BedrockPacks {
    public const string BadgeId="f4432374-7d1f-42f3-ae43-b1cbfa9bbe62";
    readonly string packs,config;
    static readonly JavaScriptSerializer json=new JavaScriptSerializer();
    public BedrockPacks(string root,string settings){
        packs=Path.Combine(root,"resource_packs");
        config=Path.Combine(settings,"minecraftpe","global_resource_packs.json");
    }
    public string GameData=>Path.GetDirectoryName(packs);
    public string Settings {
        get {
            var profile=Path.GetDirectoryName(config);
            var shared=Path.Combine(GameData,"minecraftpe");
            return File.Exists(Path.Combine(profile,"options.txt")) || !File.Exists(Path.Combine(shared,"options.txt"))?profile:shared;
        }
    }
    public static bool ServerSession(int pid,out bool lower){
        lower=false;
        try{
            if(pid<=0)return false;
            long since;
            using(var game=Process.GetProcessById(pid))
                since=new DateTimeOffset(game.StartTime).ToUnixTimeSeconds();
            var packs=Locate();
            if(packs==null)return false;
            var folder=Path.Combine(packs.Settings,"recentlyPlayed");
            if(!Directory.Exists(folder))folder=Path.Combine(packs.GameData,"minecraftpe","recentlyPlayed");
            long latest=0;
            bool server=false;
            foreach(var file in Directory.GetFiles(folder,"*.json")){
                if(new FileInfo(file).Length>1048576)return false;
                var root=json.Deserialize<Map>(File.ReadAllText(file));
                foreach(Map entry in (System.Collections.IEnumerable)root["entries"]){
                    long time=Convert.ToInt64(entry["lastSuccessfulJoinTimeEpochSeconds"]);
                    if(time<since || time<latest)continue;
                    var type=(string)((Map)entry["target"])["type"];
                    server=time>latest && (type=="Experience" || type=="Server" || type=="ExternalServer" || type=="FeaturedServer");
                    var name=entry.ContainsKey("displayName")?Convert.ToString(entry["displayName"]).ToLowerInvariant():"";
                    var target=(Map)entry["target"];
                    lower=server && (name.Contains("mineville") || name.Contains("zeqa") ||
                        (target.ContainsKey("experienceId") && Convert.ToString(target["experienceId"])=="99ba16bb-2576-44b9-b9d6-50a85f43e6ad"));
                    latest=time;
                }
            }
            return server && latest<=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }catch(Exception){return false;} // Missing or ambiguous profile: no simulated replies.
    }
    public static bool Running(){
        foreach(string name in new[]{"Minecraft.Windows","Minecraft.Windows.GDK"}){
            var processes=Process.GetProcessesByName(name);
            foreach(var process in processes)process.Dispose();
            if(processes.Length>0)return true;
        }
        return false;
    }
    public static BedrockPacks Locate(){
        string users=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Minecraft Bedrock","Users");
        if(Directory.Exists(users)){
            string shared=Path.Combine(users,"Shared","games","com.mojang");
            var roots=Directory.GetDirectories(users).Select(d=>Path.Combine(d,"games","com.mojang"))
                .Where(d=>File.Exists(Path.Combine(d,"minecraftpe","global_resource_packs.json"))).ToArray();
            if(roots.Length==1 && Directory.Exists(shared))return new BedrockPacks(shared,roots[0]);
            if(roots.Length==0 && Directory.Exists(Path.Combine(shared,"minecraftpe")))return new BedrockPacks(shared,shared);
            return null;
        }
        var uwp=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"Packages\Microsoft.MinecraftUWP_8wekyb3d8bbwe\LocalState\games\com.mojang");
        return Directory.Exists(Path.Combine(uwp,"minecraftpe"))?new BedrockPacks(uwp,uwp):null;
    }
    static Map Header(string text){
        var pack=json.Deserialize<Map>(text);
        var modules=((System.Collections.IEnumerable)pack["modules"]).Cast<Map>().ToArray();
        if(modules.Length==0 || modules.Any(m=>m["type"] as string!="resources"))throw new InvalidDataException();
        var header=(Map)pack["header"];
        if(!Guid.TryParse((string)header["uuid"],out var id) || id==Guid.Empty ||
           !(header["version"] is System.Collections.IList version) || version.Count!=3 || version.Cast<object>().Any(v=>!(v is int) || (int)v<0))
            throw new InvalidDataException();
        return new Map{{"pack_id",id.ToString()},{"version",version}};
    }
    static Map Metadata(ZipArchive zip){
        var entry=zip.GetEntry("manifest.json");
        if(entry==null || entry.Length>1048576)throw new InvalidDataException();
        using(var r=new StreamReader(entry.Open()))return Header(r.ReadToEnd());
    }
    public static string Id(string file){
        using(var f=File.OpenRead(file))
        using(var z=new ZipArchive(f,ZipArchiveMode.Read))return (string)Metadata(z)["pack_id"];
    }
    List<Map> Entries(){
        if(!File.Exists(config))return new List<Map>();
        var entries=json.Deserialize<List<Map>>(File.ReadAllText(config));
        if(entries==null || entries.Any(p=>p==null || !p.ContainsKey("pack_id")))throw new InvalidDataException();
        return entries;
    }
    public bool Active(string id)=>Entries().Any(p=>string.Equals((string)p["pack_id"],id,StringComparison.OrdinalIgnoreCase));
    void Store(List<Map> entries){
        string temp=config+"."+Guid.NewGuid().ToString("N");
        try{
            File.WriteAllText(temp,json.Serialize(entries),new UTF8Encoding(false));
            if(File.Exists(config))File.Replace(temp,config,config+".celestial-backup");
            else File.Move(temp,config);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public void Disable(string id){
        var entries=Entries();
        if(entries.RemoveAll(p=>string.Equals((string)p["pack_id"],id,StringComparison.OrdinalIgnoreCase))>0)Store(entries);
    }
    static void Extract(ZipArchive zip,string folder){
        if(zip.Entries.Count>50000)throw new InvalidDataException();
        long limit=1024L*1024*1024;
        var buffer=new byte[65536];
        foreach(var entry in zip.Entries){
            string name=entry.FullName.Replace('\\','/');
            if(name.EndsWith("/"))continue;
            if(name.Contains(":") || name.Split('/').Any(s=>s=="" || s=="." || s==".." || s.EndsWith(" ") || s.EndsWith(".")))
                throw new InvalidDataException();
            var target=Path.GetFullPath(Path.Combine(folder,name));
            if(!target.StartsWith(folder+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            using(var src=entry.Open())
            using(var dest=File.Open(target,FileMode.CreateNew,FileAccess.Write)){
                int n;
                while((n=src.Read(buffer,0,buffer.Length))>0){
                    if((limit-=n)<0)throw new InvalidDataException();
                    dest.Write(buffer,0,n);
                }
            }
        }
    }
    string VisualFolder=>Path.Combine(GameData,"development_resource_packs","Celestial-"+Capes.Id);
    public bool CrosshairHidden=>File.Exists(Path.Combine(VisualFolder,"ui","hud_crosshair_overlay.json"));
    public bool RefreshVisuals(string file){
        if(file==null || !Directory.Exists(VisualFolder) || !Active(Capes.Id))return false;
        using(var f=File.OpenRead(file))
        using(var zip=new ZipArchive(f,ZipArchiveMode.Read)){
            if((string)Metadata(zip)["pack_id"]!=Capes.Id)throw new InvalidDataException();
            // Only swap the contents. Bedrock owns the active list during play.
            Install(zip,Capes.Id,VisualFolder,null,false);
        }
        return true;
    }
    public void Enable(string file,IEnumerable<string> replace,string requiredId=null){
        var entries=Entries();
        using(var f=File.OpenRead(file))
        using(var zip=new ZipArchive(f,ZipArchiveMode.Read)){
            var metadata=Metadata(zip);
            string id=(string)metadata["pack_id"];
            if(requiredId!=null?id!=requiredId:id==BadgeId || id==Capes.Id)throw new InvalidDataException();
            var ids=new HashSet<string>(replace,StringComparer.OrdinalIgnoreCase){id};
            entries.RemoveAll(p=>ids.Contains((string)p["pack_id"]));
            entries.Insert(0,metadata);
            Directory.CreateDirectory(packs);
            string dest=Path.Combine(packs,"Celestial-"+id);
            foreach(var other in Directory.GetDirectories(packs)){
                string manifest=Path.Combine(other,"manifest.json");
                if(other==dest || !File.Exists(manifest))continue;
                string existing;
                try{existing=(string)Header(File.ReadAllText(manifest))["pack_id"];}catch(Exception){continue;}
                if(existing==id){
                    if(requiredId==null || id==BadgeId){Store(entries);return;}
                    throw new IOException("Remove the older imported Celestial Capes pack first.");
                }
            }
            if(id==Capes.Id){
                Directory.CreateDirectory(Path.GetDirectoryName(VisualFolder));
                if(Directory.Exists(dest)){
                    if((File.GetAttributes(dest)&FileAttributes.ReparsePoint)!=0 ||
                        (string)Header(File.ReadAllText(Path.Combine(dest,"manifest.json")))["pack_id"]!=id)
                        throw new InvalidDataException();
                    Directory.Move(dest,VisualFolder);
                }
                dest=VisualFolder;
            }
            Install(zip,id,dest,entries,false);
        }
    }

    // Refresh an already enabled, launcher-managed pack without changing its priority.
    public void UpgradeActiveBundle(string resource){
        using(var stream=typeof(BedrockPacks).Assembly.GetManifestResourceStream(resource))
        using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
            var next=Metadata(zip);
            string id=(string)next["pack_id"];
            var dest=Path.Combine(packs,"Celestial-"+id);
            var manifest=Path.Combine(dest,"manifest.json");
            if(!File.Exists(manifest))return;
            var entries=Entries();
            var current=entries.Find(p=>string.Equals((string)p["pack_id"],id,StringComparison.OrdinalIgnoreCase));
            if(current==null)return;
            var installed=Header(File.ReadAllText(manifest));
            Version Number(Map m)=>new Version(string.Join(".",((System.Collections.IEnumerable)m["version"]).Cast<object>()));
            if((string)installed["pack_id"]!=id || Number(installed)>=Number(next))return;
            current["version"]=next["version"];
            Install(zip,id,dest,entries,true);
        }
    }
    void Install(ZipArchive zip,string id,string dest,List<Map> entries,bool keepBackup){
        var parent=Path.GetDirectoryName(packs);
        var staging=Path.Combine(parent,".celestial-"+Guid.NewGuid().ToString("N"));
        var old=staging+".old";
        try{
            Directory.CreateDirectory(staging);
            Extract(zip,staging);
            if(Directory.Exists(dest)){
                if((File.GetAttributes(dest)&FileAttributes.ReparsePoint)!=0 ||
                   (string)Header(File.ReadAllText(Path.Combine(dest,"manifest.json")))["pack_id"]!=id)
                    throw new InvalidDataException();
                Directory.Move(dest,old);
            }
            try{
                Directory.Move(staging,dest);
                try{if(entries!=null)Store(entries);}catch{Directory.Move(dest,staging);throw;}
            }catch{if(Directory.Exists(old))Directory.Move(old,dest);throw;}
            if(!keepBackup && Directory.Exists(old))Directory.Delete(old,true);
        }finally{if(Directory.Exists(staging))Directory.Delete(staging,true);}
    }
}
