using System;
using System.IO;
using System.Linq;
using System.IO.Compression;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using Map=System.Collections.Generic.Dictionary<string,object>;

sealed class TexturePacks:Panel {
    const string eclipse="Celestial PvP - Eclipse 16x v1.2.1.mcpack";
    const string solar="Solar 16x v1.2.mcpack";
    readonly string directory;
    readonly Panel list=new Panel{AutoScroll=true};
    readonly Label hint;
    readonly Action<string> open;
    readonly HashSet<string> managed=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    const string instructions="Activate imported packs in Minecraft → Settings → Global Resources.";
    public TexturePacks(string folder,Action<string> launch){
        directory=Path.Combine(folder,"Texture Packs");open=launch;
        list.SetBounds(0,43,420,146);Controls.Add(list);
        hint=Ui.Text(this,"",0,190,420,36,12);hint.ForeColor=Color.LightSteelBlue;
        Ui.Button(this,"+ Import pack",0,0,162,34,()=>Try(Import));
        Ui.Button(this,"Open folder",169,0,136,34,()=>Try(()=>open(directory)));
        Ui.Button(this,"Refresh",312,0,108,34,()=>Try(Reload));
        VisibleChanged+=(s,e)=>{if(Visible)Try(Reload);};
    }
    void Try(Action action){
        try{Directory.CreateDirectory(directory);action();}
        catch(UnauthorizedAccessException){hint.Text="Could not access Minecraft's pack folder.";}
        catch(Exception){hint.Text="Couldn't read this pack or the game settings. Check the pack and refresh.";}
    }
    void Toggle(string file,string id){
        var packs=BedrockPacks.Locate();
        if(packs==null){hint.Text=instructions;open(file);return;}
        if(BedrockPacks.Running()){hint.Text="Close Minecraft before changing your active pack.";return;}
        if(packs.Active(id))packs.Disable(id);else packs.Enable(file,managed);
        int offset=-list.AutoScrollPosition.Y;
        Reload();list.AutoScrollPosition=new Point(0,offset);
    }
    int y;
    void Card(string file,BedrockPacks packs){
        string id=BedrockPacks.Id(file);
        if(id==Capes.Id || id==BedrockPacks.BadgeId || !managed.Add(id))return;
        string description=ReadPack(file);
        using(var f=File.OpenRead(file))
        using(var z=new ZipArchive(f,ZipArchiveMode.Read))
        using(var reader=new StreamReader(z.GetEntry("manifest.json").Open())){
            var header=(Map)new JavaScriptSerializer().Deserialize<Map>(reader.ReadToEnd())["header"];
            string name=System.Text.RegularExpressions.Regex.Replace(header["name"] as string??"","§.","");
            if(name=="" || name=="pack.name" || name=="pack_name")name=Path.GetFileNameWithoutExtension(file);
            bool enabled=packs!=null && packs.Active(id);
            string version=string.Join(".",((System.Collections.IEnumerable)header["version"]).Cast<object>());
            var card=Ui.Panel(list,0,y,397,104);card.BackColor=Color.FromArgb(29,37,50);
            var icon=z.GetEntry("pack_icon.png");
            if(icon!=null && icon.Length<4194304){
                try{
                    using(var input=icon.Open())
                    using(var img=Image.FromStream(input)){
                        var thumb=new Bitmap(img,38,38);
                        var picture=new PictureBox{Image=thumb};picture.SetBounds(8,8,38,38);
                        picture.Disposed+=(s,e)=>thumb.Dispose();card.Controls.Add(picture);
                    }
                }catch(ArgumentException){Ui.Logo(card,8,8,38);}
            }else Ui.Logo(card,8,8,38);
            Ui.Text(card,name,54,6,147,22).UseMnemonic=false;
            Ui.Text(card,"v"+version+(enabled?"   •   Active":""),54,26,146,21,12).ForeColor=Ui.Muted;
            Ui.Button(card,"Preview",204,10,82,34,()=>Try(()=>Preview(file,name)));
            Ui.Button(card,packs==null?"Open in game":enabled?"Disable":"Enable",291,10,100,34,
                ()=>Try(()=>Toggle(file,id)),!enabled);
            var info=Ui.Text(card,description,12,52,373,42,12);
            info.UseMnemonic=false;info.ForeColor=Color.LightSteelBlue;info.TextAlign=ContentAlignment.TopLeft;
            int h=Math.Min(180,TextRenderer.MeasureText(description,info.Font,new Size(365,500),TextFormatFlags.WordBreak).Height+6);
            info.Height=h;card.Height=62+h;y+=card.Height+6;
        }
    }
    void Reload(){
        list.SuspendLayout();
        try{
            list.AutoScrollPosition=Point.Empty;
            Ui.Clear(list);y=0;managed.Clear();
            var packs=BedrockPacks.Locate();
            hint.Text=packs==null?instructions:"One pack at a time. Changes apply on next launch.";
            foreach(var name in new[]{eclipse,solar}){
                var bundled=Path.Combine(directory,name);
                if(!File.Exists(bundled)){
                    string resource=name==solar?"Solar.mcpack":"Eclipse.mcpack";
                    using(var input=typeof(TexturePacks).Assembly.GetManifestResourceStream(resource))
                    using(var output=File.Open(bundled,FileMode.CreateNew,FileAccess.Write))input.CopyTo(output);
                }
                Try(()=>Card(bundled,packs));
            }
            foreach(var file in Directory.GetFiles(directory,"*.mcpack").OrderBy(x=>x))
                if(Path.GetFileName(file)!=eclipse && Path.GetFileName(file)!=solar)Try(()=>Card(file,packs));
            Community("BEST PVP PACK","45ced836-d935-4114-8862-d6f32a7a304d",
                "9051/732/BEST%20PVP%20PACK%20v1.4.0.mcpack","1c41c309a3efd34958767b08e47b5388f98cf4ce580fecbc084972121119c009");
            Community("MobileKnight249 Pack","9e4e4a81-d8b9-41e5-95a0-709f38337875",
                "7506/417/MobileKnight249_Pack.mcpack","7eef7b748245969a6ef7f7989077302b94ffc02787074a03d2032b6d7145c753");
        }finally{list.ResumeLayout();}
    }
    void Community(string name,string id,string url,string hash){
        if(managed.Contains(id))return;
        var row=Ui.Panel(list,0,y,397,60);y+=66;
        Ui.Text(row,name,12,5,242,24);
        Ui.Text(row,"Community pack  •  CurseForge",12,29,265,22,12).ForeColor=Ui.Muted;
        Ui.Button(row,"Download",277,12,110,34,async ()=>{
            list.Enabled=false;
            try{
                hint.Text="Downloading "+name+"…";
                var data=await System.Threading.Tasks.Task.Run(()=>Updates.Download("https://edge.forgecdn.net/files",url,32*1024*1024));
                if(IsDisposed)return;
                if(!Updates.Matches(data,hash))throw new InvalidDataException();
                using(var f=File.Open(Path.Combine(directory,name+".mcpack"),FileMode.CreateNew,FileAccess.Write))
                    f.Write(data,0,data.Length);
                Reload();hint.Text=name+" is ready to preview.";
            }catch(Exception){hint.Text="Download failed. You can still import a local .mcpack.";}
            finally{if(!IsDisposed)list.Enabled=true;}
        });
    }
    void Preview(string file,string name){
        using(var stream=File.OpenRead(file))
        using(var zip=new ZipArchive(stream,ZipArchiveMode.Read))
        using(var dialog=new Form{Text="Preview • "+name,StartPosition=FormStartPosition.CenterParent,
            ClientSize=new Size(468,360),BackColor=Color.FromArgb(18,23,31),MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
            var grid=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(6)};
            dialog.Controls.Add(grid);
            var samples=new List<ZipArchiveEntry>();
            foreach(var key in new[]{"environment/overworld_cubemap/cubemap_0","items/diamond_sword","items/apple_golden","items/ender_pearl",
                    "items/bow_standby","items/diamond_chestplate","items/mace","items/totem","items/end_crystal",
                    "blocks/wool_colored_blue","blocks/tnt_side","blocks/obsidian","blocks/diamond_ore"}){
                var item=zip.GetEntry("textures/"+key+".png");
                if(item!=null)samples.Add(item);
            }
            var sky=zip.Entries.FirstOrDefault(e=>e.FullName.StartsWith("subpacks/") && e.FullName.EndsWith("/overworld_cubemap/cubemap_0.png"));
            if(sky!=null)samples.Insert(0,sky);
            foreach(var item in zip.Entries){
                if(samples.Count>=12)break;
                if(item.FullName.StartsWith("textures/") && item.Name.EndsWith(".png",StringComparison.OrdinalIgnoreCase)
                    && !samples.Contains(item))samples.Add(item);
            }
            if(samples.Count==0 && zip.GetEntry("pack_icon.png")!=null)samples.Add(zip.GetEntry("pack_icon.png"));
            using(var sheet=new Bitmap(456,348)){
                using(var g=Graphics.FromImage(sheet)){
                    g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
                    int index=0;
                    foreach(var sample in samples){
                        if(index==12)break;
                        if(sample.Length>8388608)continue;
                        using(var input=sample.Open())
                        using(var image=Image.FromStream(input)){
                            int x=index%4*114,y=index/4*116;
                            int side=Math.Min(image.Width,image.Height);
                            g.DrawImage(image,new Rectangle(x+19,y+8,76,76),0,0,side,side,GraphicsUnit.Pixel);
                            var label=Path.GetFileNameWithoutExtension(sample.Name).Replace('_',' ');
                            TextRenderer.DrawText(g,label=="cubemap 0"?"Sky":label,Font,new Rectangle(x,y+89,114,22),
                                Color.LightSteelBlue,TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
                            index++;
                        }
                    }
                    if(index==0){hint.Text="No PNG preview available.";return;}
                }
                grid.Controls.Add(new PictureBox{Image=sheet,Size=sheet.Size,Margin=Padding.Empty});
                dialog.ShowDialog(FindForm());
            }
        }
    }
    static string ReadPack(string path){
        using(var stream=File.OpenRead(path))
        using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
            var manifest=zip.GetEntry("manifest.json");
            if(manifest==null || manifest.Length>1048576)throw new InvalidDataException();
            using(var reader=new StreamReader(manifest.Open())){
                var doc=new JavaScriptSerializer().Deserialize<Map>(reader.ReadToEnd());
                var modules=(System.Collections.IEnumerable)doc["modules"];
                bool resource=false;
                foreach(Map module in modules){
                    if((string)module["type"]!="resources")throw new InvalidDataException();
                    resource=true;
                }
                var header=(Map)doc["header"];
                if(!resource || !Guid.TryParse((string)header["uuid"],out _))throw new InvalidDataException();
                string text=header.TryGetValue("description",out var raw)?(raw as string ?? "").Trim():"";
                var lang=zip.GetEntry("texts/en_US.lang");
                if(text.Length>0 && !text.Contains(" ") && lang!=null && lang.Length<=1048576){
                    using(var translations=new StreamReader(lang.Open())){
                        string line;
                        while((line=translations.ReadLine())!=null){
                            if(!line.StartsWith(text+"=",StringComparison.Ordinal))continue;
                            text=line.Substring(text.Length+1).Split(new[]{"##"},StringSplitOptions.None)[0];
                            break;
                        }
                    }
                }
                text=System.Text.RegularExpressions.Regex.Replace(text,"§[a-zA-Z0-9]","").Replace("\n"," ").Trim();
                if((string)header["uuid"]=="9e4e4a81-d8b9-41e5-95a0-709f38337875")return "Bedwars [16x] by RixyUpTheSky on CurseForge. Short swords, custom particles and three sky options.";
                return text=="" || text=="pack.description" || text=="pack_description"?"No description provided.":text;
            }
        }
    }
    void Import(){
        using(var dialog=new OpenFileDialog{Filter="Bedrock resource packs|*.mcpack;*.zip"}){
            if(dialog.ShowDialog()!=DialogResult.OK)return;
            ReadPack(dialog.FileName);
            var incoming=BedrockPacks.Id(dialog.FileName);
            if(managed.Contains(incoming)){hint.Text="That pack is already installed.";return;}
            string dest=Path.Combine(directory,Path.GetFileNameWithoutExtension(dialog.FileName)+".mcpack");
            if(!string.Equals(dialog.FileName,dest,StringComparison.OrdinalIgnoreCase)){
                if(File.Exists(dest)){hint.Text="This filename already exists. Select it and click Open in game.";return;}
                File.Copy(dialog.FileName,dest);
            }
            Reload();hint.Text="Select Preview to see the textures before enabling.";
        }
    }
}
