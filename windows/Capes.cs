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
    // Sample the 30 fps GIF at 10 fps. Smaller atlases keep the animation's GPU footprint bounded.
    static string[] Cat(ZipArchive zip,Map textures){
        var frames=new List<string>();
        using(var stream=typeof(Capes).Assembly.GetManifestResourceStream("happy-cat.gif"))
        using(var gif=Image.FromStream(stream))
        using(var atlas=new Bitmap(512,256))
        using(var g=Graphics.FromImage(atlas)){
            for(int i=0;i<gif.GetFrameCount(FrameDimension.Time);i+=3){
                gif.SelectActiveFrame(FrameDimension.Time,i);
                g.Clear(Color.FromArgb(16,28,49));
                foreach(int x in new[]{8,96})g.DrawImage(gif,new Rectangle(x,8,80,128),2,0,160,256,GraphicsUnit.Pixel);
                string key="celestial_cat_"+i;
                textures[key]="textures/entity/"+key;frames.Add("Texture."+key);
                using(var dest=zip.CreateEntry("textures/entity/"+key+".png").Open())atlas.Save(dest,ImageFormat.Png);
            }
        }
        return frames.ToArray();
    }
    public static string Build(string folder,int design){
        if(design<1 || design>3)throw new ArgumentOutOfRangeException();
        var raw=FindPlayer();
        if(raw==null)return null;
        var root=new JavaScriptSerializer().Deserialize<Map>(raw);
        var desc=(Map)((Map)root["minecraft:client_entity"])["description"];
        if((string)desc["identifier"]!="minecraft:player" || !((Map)desc["geometry"]).ContainsKey("cape")
            || !((Map)desc["materials"]).ContainsKey("cape"))throw new InvalidDataException();
        var textures=(Map)desc["textures"];
        var controllers=new ArrayList((ICollection)desc["render_controllers"]);
        const string id="controller.render.celestial.cape";
        controllers.Add(new Map{{id,"query.is_local_player && !variable.is_first_person && !variable.map_face_icon && !query.is_spectator && !query.is_invisible && !query.has_cape && query.armor_texture_slot(1) != 5"}});
        desc["render_controllers"]=controllers;
        Directory.CreateDirectory(folder);
        var file=Path.Combine(folder,"CelestialCapes.mcpack");
        using(var output=File.Create(file))
        using(var zip=new ZipArchive(output,ZipArchiveMode.Create)){
            var controller=new Map{{"rebuild_animation_matrices",true},{"geometry","Geometry.cape"},
                {"materials",new[]{new Map{{"*","Material.cape"}}}}};
            if(design==3){
                var frames=Cat(zip,textures);
                controller["arrays"]=new {textures=new Map{{"Array.celestial_cat",frames}}};
                controller["textures"]=new[]{"Array.celestial_cat[math.mod(math.floor(query.life_time * 10), "+frames.Length+")]"};
            }else{
                textures["celestial"]="textures/entity/celestial";
                controller["textures"]=new[]{"Texture.celestial"};
                using(var png=typeof(Capes).Assembly.GetManifestResourceStream("cape"+design))
                using(var dest=zip.CreateEntry("textures/entity/celestial.png").Open())png.CopyTo(dest);
            }
            Json(zip,"entity/player.entity.json",root);
            Json(zip,"render_controllers/celestial.render_controllers.json",new {
                format_version="1.8.0",render_controllers=new Map{{id,controller}}});
            var version=new[]{2,0,design};
            Json(zip,"manifest.json",new {format_version=2,header=new {name="Celestial Capes",
                description="Local third-person cape",uuid=Id,version,min_engine_version=new[]{1,21,90}},
                modules=new[]{new {type="resources",uuid="4c31b02d-6097-4abe-a7ea-07d02fac4c9a",version}}});
        }
        return file;
    }
}
