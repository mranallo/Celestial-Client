using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

partial class Capes {
    static void Json(ZipArchive zip,string path,object value){
        using(var text=new StreamWriter(zip.CreateEntry(path).Open(),new UTF8Encoding(false)))
            text.Write(new JavaScriptSerializer().Serialize(value));
    }
    public static string Build(string folder){
        var raw=FindPlayer();
        if(raw==null)return null;
        var root=new JavaScriptSerializer().Deserialize<Map>(raw);
        var desc=(Map)((Map)root["minecraft:client_entity"])["description"];
        if((string)desc["identifier"]!="minecraft:player" || !((Map)desc["geometry"]).ContainsKey("cape")
            || !((Map)desc["materials"]).ContainsKey("cape"))throw new InvalidDataException();
        ((Map)desc["textures"])["celestial"]="textures/entity/celestial";
        var controllers=new ArrayList((ICollection)desc["render_controllers"]);
        const string id="controller.render.celestial.cape";
        controllers.Add(new Map{{id,"query.is_local_player && !variable.is_first_person && !variable.map_face_icon && !query.is_spectator && !query.is_invisible && !query.has_cape && query.armor_texture_slot(1) != 5"}});
        desc["render_controllers"]=controllers;
        Directory.CreateDirectory(folder);
        var file=Path.Combine(folder,"CelestialCapes.mcpack");
        using(var output=File.Create(file))
        using(var zip=new ZipArchive(output,ZipArchiveMode.Create)){
            Json(zip,"entity/player.entity.json",root);
            Json(zip,"render_controllers/celestial.render_controllers.json",new {
                format_version="1.8.0",render_controllers=new Map{{id,new {rebuild_animation_matrices=true,
                geometry="Geometry.cape",materials=new[]{new Map{{"*","Material.cape"}}},textures=new[]{"Texture.celestial"}}}}});
            var packs=new List<object>();
            var names=new[]{"Celestial Logo","Moon Banner","Happy Cat"};
            for(int i=1;i<=3;i++){
                packs.Add(new {folder_name="cape"+i,name=names[i-1],memory_tier=1});
                using(var png=Assembly.GetExecutingAssembly().GetManifestResourceStream("cape"+i)){
                    foreach(var prefix in i==1?new[]{"","subpacks/cape1/"}:new[]{"subpacks/cape"+i+"/"}){
                        png.Position=0;
                        using(var dest=zip.CreateEntry(prefix+"textures/entity/celestial.png").Open())png.CopyTo(dest);
                    }
                }
            }
            var version=new[]{1,0,0};
            Json(zip,"manifest.json",new {format_version=2,header=new {name="Celestial Capes",
                description="Select a cape with the gear icon. Remove other capes first.",
                uuid="90110530-1825-402b-9ace-a8a688251c07",version,min_engine_version=new[]{1,21,90}},
                modules=new[]{new {type="resources",uuid="4c31b02d-6097-4abe-a7ea-07d02fac4c9a",version}},subpacks=packs});
        }
        return file;
    }
}
