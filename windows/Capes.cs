using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

partial class Capes {
    public const string Id="90110530-1825-402b-9ace-a8a688251c07";
    static void Json(ZipArchive zip,string path,object value){
        using(var text=new StreamWriter(zip.CreateEntry(path).Open(),new UTF8Encoding(false)))
            text.Write(new JavaScriptSerializer().Serialize(value));
    }
    public static string Animation(int design)=>design==3?"happy-cat.gif":design==5?"pop-cat.gif":null;

    // The controller plays at 10 fps. Sample every third Happy Cat frame and every Pop Cat frame.
    static string[] Cat(ZipArchive zip,Map textures,int design){
        var frames=new List<string>();
        using(var stream=typeof(Capes).Assembly.GetManifestResourceStream(Animation(design)))
        using(var gif=Image.FromStream(stream))
        using(var atlas=new Bitmap(512,256))
        using(var g=Graphics.FromImage(atlas)){
            int width=gif.Height*5/8, left=(gif.Width-width)/2;
            int step=design==3?3:1;
            for(int i=0;i<gif.GetFrameCount(FrameDimension.Time);i+=step){
                gif.SelectActiveFrame(FrameDimension.Time,i);
                g.Clear(Color.FromArgb(16,28,49));
                foreach(int x in new[]{8,96})g.DrawImage(gif,new Rectangle(x,8,80,128),left,0,width,gif.Height,GraphicsUnit.Pixel);
                string key="celestial_cat_"+i;
                textures[key]="textures/entity/"+key;frames.Add("Texture."+key);
                using(var dest=zip.CreateEntry("textures/entity/"+key+".png").Open())atlas.Save(dest,ImageFormat.Png);
            }
        }
        return frames.ToArray();
    }
    static void WriteCape(ZipArchive zip,Map desc,int design){
        if((string)desc["identifier"]!="minecraft:player" || !((Map)desc["geometry"]).ContainsKey("cape")
            || !((Map)desc["materials"]).ContainsKey("cape"))throw new InvalidDataException();
        var textures=(Map)desc["textures"];
        var controllers=new ArrayList((ICollection)desc["render_controllers"]);
        const string id="controller.render.celestial.cape";
        controllers.Add(new Map{{id,"query.is_local_player && !variable.is_first_person && !variable.map_face_icon && !query.is_spectator && !query.is_invisible && !query.has_cape && query.armor_texture_slot(1) != 5"}});
        desc["render_controllers"]=controllers;
        var controller=new Map{{"rebuild_animation_matrices",true},{"geometry","Geometry.cape"},
            {"materials",new[]{new Map{{"*","Material.cape"}}}}};
        if(Animation(design)!=null){
            var frames=Cat(zip,textures,design);
            controller["arrays"]=new {textures=new Map{{"Array.celestial_cat",frames}}};
            controller["textures"]=new[]{"Array.celestial_cat[math.mod(math.floor(query.life_time * 10), "+frames.Length+")]"};
        }else{
            textures["celestial"]="textures/entity/celestial";
            controller["textures"]=new[]{"Texture.celestial"};
            using(var png=typeof(Capes).Assembly.GetManifestResourceStream("cape"+design))
            using(var dest=zip.CreateEntry("textures/entity/celestial.png").Open())png.CopyTo(dest);
        }
        Json(zip,"render_controllers/celestial.render_controllers.json",new {
            format_version="1.8.0",render_controllers=new Map{{id,controller}}});
    }
    public static string Build(string folder,int design,Visuals visuals=null){
        if(design<0 || design>6)throw new ArgumentOutOfRangeException();
        visuals=visuals??new Visuals(folder);
        Map root=null;
        if(design!=0 || visuals["block"]!=0){
            var raw=FindPlayer();
            if(raw==null)return null;
            root=new JavaScriptSerializer().Deserialize<Map>(raw);
        }
        var renders=new Dictionary<string,string>();
        if(visuals["hurt"]!=0){
            foreach(var name in new[]{"player.render_controllers.json","armor.player.render_controllers.json"}){
                var data=FindAsset("render_controllers",name);
                if(data!=null)renders.Add(name,data);
                else if(name.StartsWith("player."))return null;
            }
        }
        Directory.CreateDirectory(folder);
        var file=Path.Combine(folder,"CelestialCapes.mcpack");
        using(var output=File.Create(file))
        using(var zip=new ZipArchive(output,ZipArchiveMode.Create)){
            if(root!=null){
                var desc=(Map)((Map)root["minecraft:client_entity"])["description"];
                visuals.Guard(desc);
                if(design!=0)WriteCape(zip,desc,design);
                Json(zip,"entity/player.entity.json",root);
            }
            visuals.Pack(zip,renders);
            var version=new[]{2,0,0}; // Keep the same active pack across visual changes.
            Json(zip,"manifest.json",new {format_version=2,header=new {name="Celestial Visuals",
                description="Local visual modules and cape",uuid=Id,version,min_engine_version=new[]{1,21,90}},
                modules=new[]{new {type="resources",uuid="4c31b02d-6097-4abe-a7ea-07d02fac4c9a",version}}});
        }
        return file;
    }
}
