using System;
using System.IO;
using System.IO.Compression;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Map=System.Collections.Generic.Dictionary<string,object>;

sealed class Visuals {
    public sealed class Module {
        public string id {get;set;}
        public string name {get;set;}
        public string hint {get;set;}
        public string key {get;set;}
        public int group {get;set;}
        public string[] choices {get;set;}
        public string[] values {get;set;}
    }
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
    static readonly Encoding Utf8=new UTF8Encoding(false);
    static byte[] Resource(string path){
        using(var input=typeof(Visuals).Assembly.GetManifestResourceStream("visuals/"+path))
        using(var data=new MemoryStream()){
            if(input==null)throw new FileNotFoundException(path);
            input.CopyTo(data);return data.ToArray();
        }
    }
    internal static T Data<T>(string name)=>Json.Deserialize<T>(Utf8.GetString(Resource(name+".json")));
    public static readonly Module[] Modules=Data<Module[]>("modules");
    readonly string file;
    readonly Dictionary<string,int> choices=new Dictionary<string,int>();
    public Visuals(string folder){
        file=Path.Combine(folder,"visuals.json");
        if(!File.Exists(file))return;
        try{
            var settings=Json.Deserialize<Dictionary<string,int>>(File.ReadAllText(file));
            foreach(var m in Modules)
                if(settings!=null && settings.TryGetValue(m.id,out int v) && v>0 && v<m.choices.Length)choices[m.id]=v;
        }catch(ArgumentException){}catch(IOException){}catch(InvalidOperationException){}
    }
    public int this[string id]=>choices.TryGetValue(id,out int value)?value:0;
    public bool CustomCrosshair;
    public bool NeedsPack=>CustomCrosshair || this["fire"]+this["block"]+this["hurt"]+this["glint"]>0;
    static void Write(string path,string content){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(temp,content,Utf8);
            if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public void Cycle(Module module){
        int old=this[module.id], next=(old+1)%module.choices.Length;
        if(next==0)choices.Remove(module.id);else choices[module.id]=next;
        try{Write(file,Json.Serialize(choices));}
        catch{choices[module.id]=old;throw;}
    }
    public bool Options(string settings){
        var wanted=new Dictionary<string,string>();
        foreach(var m in Modules)
            if(m.key!=null && this[m.id]>0)wanted[m.key]=m.values[this[m.id]-1];
        var record=Path.Combine(settings,"celestial-options.json");
        var previous=File.Exists(record)?Json.Deserialize<Dictionary<string,string[]>>(File.ReadAllText(record)):new Dictionary<string,string[]>();
        if(previous.Count==0 && wanted.Count==0)return true;
        var path=Path.Combine(settings,"options.txt");
        if(!File.Exists(path))return false;
        var raw=File.ReadAllText(path);
        var updated=Regex.Replace(raw,@"^([^:\r\n]+):([^\r\n]*)",match=>{
            var key=match.Groups[1].Value;
            var value=match.Groups[2].Value.Trim();
            bool owned=previous.TryGetValue(key,out var old) && old.Length==2 && old[1]==value;
            if(wanted.TryGetValue(key,out string next)){
                previous[key]=new[]{owned?old[0]:value,next};
                wanted.Remove(key);
                return key+":"+next;
            }
            previous.Remove(key);
            return owned?key+":"+old[0]:match.Value;
        },RegexOptions.Multiline);
        if(updated!=raw)Write(path,updated);
        try{Write(record,Json.Serialize(previous));}
        catch{if(updated!=raw)Write(path,raw);throw;}
        return wanted.Count==0;
    }
    public void Guard(Map desc){
        if(this["block"]==0)return;
        var animations=desc.ContainsKey("animations")?(Map)desc["animations"]:new Map();
        var scripts=desc.ContainsKey("scripts")?(Map)desc["scripts"]:new Map();
        var animate=scripts.ContainsKey("animate")?new ArrayList((ICollection)scripts["animate"]):new ArrayList();
        animations["celestial_guard"]="animation.celestial.guard";
        animate.Add(new Map{{"celestial_guard",Data<string[]>("guard-conditions")[this["block"]-1]}});
        scripts["animate"]=animate;desc["animations"]=animations;desc["scripts"]=scripts;
    }
    public void Pack(ZipArchive zip,Dictionary<string,string> controllers){
        void Add(string name,byte[] bytes){
            using(var output=zip.CreateEntry(name).Open())output.Write(bytes,0,bytes.Length);
        }
        if(CustomCrosshair){
            Add("ui/hud_crosshair_overlay.json",Resource("hud_crosshair_overlay.json"));
            Add("textures/ui/cross_hair.png",Resource("transparent.png"));
        }
        if(this["fire"]>0)
            foreach(var file in new[]{"fire_0","fire_1","fire_0_placeholder","fire_1_placeholder","soul_fire_0","soul_fire_1"})
                Add("textures/blocks/"+file+".png",Resource("blocks/"+file+".png"));
        if(this["glint"]>0)
            foreach(var type in new[]{"item","actor"})
                Add("textures/misc/enchanted_"+type+"_glint.png",Resource("glint-"+this["glint"]+".png"));
        if(this["block"]>0)Add("animations/celestial_guard.animation.json",Resource("guard.json"));
        if(this["hurt"]==0)return;
        var color=Data<Map[]>("hurt")[this["hurt"]-1];
        foreach(var pair in controllers){
            var root=Json.Deserialize<Map>(pair.Value);
            var renders=(Map)root["render_controllers"];
            foreach(var id in new[]{"controller.render.player.first_person","controller.render.player.third_person","controller.render.armor.player"})
                if(renders.ContainsKey(id))((Map)renders[id])["is_hurt_color"]=color;
            Add("render_controllers/"+pair.Key,Utf8.GetBytes(Json.Serialize(root)));
        }
    }
}

partial class Launcher {
    Visuals visuals;
    string UpdateVisual(Visuals.Module setting){
        if(!BedrockPacks.Running() || setting.key!=null)return "Saved for the next game launch.";
        var packs=BedrockPacks.Locate();
        if(packs==null || !packs.RefreshVisuals(Capes.Build(folder,cape,visuals)))
            return "Saved for the next game launch.";
        return "Saved for the next world entry.";
    }
    void VisualMenu(int group){
        Page("visuals",446,494);
        var panel=Ui.Panel(gameMenu,0,0,446,494,menuTheme);
        Ui.Text(panel,"Visual modules",18,10,310,38,18);
        Ui.Button(panel,"Back",349,13,79,34,()=>{if(menu)Modules(0);else Resume();});
        Ui.Button(panel,"Appearance",18,59,201,34,()=>VisualMenu(0),group==0);
        Ui.Button(panel,"Camera",227,59,201,34,()=>VisualMenu(1),group==1);
        var help=Ui.Text(panel,"Click a setting to cycle through its choices. Changes save automatically.",20,409,406,49,12);
        help.ForeColor=menuTheme.Muted;
        var feedback=Ui.Text(panel,"",20,455,410,34,12);
        feedback.ForeColor=menuTheme.Light;
        int y=104;
        foreach(var setting in Visuals.Modules){
            if(setting.group!=group)continue;
            Button row=null;
            void Display(){
                int index=visuals[setting.id];
                row.BackColor=index==0?menuTheme.Button:menuTheme.Selected;
                row.ForeColor=index==0?Color.Gainsboro:menuTheme.Light;
                row.Text="   "+setting.name;
                row.Invalidate();
            }
            row=Ui.Button(panel,"",18,y,410,39,()=>{
                try{visuals.Cycle(setting);}
                catch(Exception){feedback.Text="Could not save visual settings.";return;}
                Display();help.Text=setting.hint;
                try{feedback.Text=UpdateVisual(setting);}
                catch(Exception){feedback.Text="Saved. Could not refresh the active pack.";}
            });
            row.TextAlign=ContentAlignment.MiddleLeft;
            row.Paint+=(s,e)=>TextRenderer.DrawText(e.Graphics,setting.choices[visuals[setting.id]],row.Font,
                new Rectangle(280,0,116,row.Height),row.ForeColor,TextFormatFlags.Right|TextFormatFlags.VerticalCenter);
            row.MouseEnter+=(s,e)=>help.Text=setting.hint;
            Display();y+=43;
        }
        Present();
    }
}
