using System;
using System.IO;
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
    readonly ListBox list=new ListBox();
    readonly Label hint=new Label();
    readonly Action<string> open;
    const string instructions="In Minecraft, open Settings → Global Resources → My Packs to activate your pack.";
    public TexturePacks(string folder,Action<string> launch){
        directory=Path.Combine(folder,"Texture Packs");
        open=launch;
        SetBounds(26,207,408,283);
        ForeColor=Color.White;
        list.SetBounds(0,50,408,70);
        list.BackColor=Color.FromArgb(22,30,42);list.ForeColor=Color.White;
        list.IntegralHeight=false;list.BorderStyle=BorderStyle.None;
        Controls.Add(list);
        var heading=new Label{Text="DESCRIPTION",ForeColor=Color.LightSkyBlue,Font=new Font("Segoe UI",8,FontStyle.Bold)};
        heading.SetBounds(0,126,408,18);Controls.Add(heading);
        var description=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,
            ForeColor=Color.White,BackColor=list.BackColor,BorderStyle=BorderStyle.None,
            Font=new Font("Segoe UI",10),TabStop=false};
        description.SetBounds(0,145,408,60);Controls.Add(description);
        list.SelectedIndexChanged+=(s,e)=>{
            if(list.SelectedItem==null){description.Clear();return;}
            try{description.Text=ReadPack(Path.Combine(directory,list.SelectedItem.ToString()));}
            catch(Exception){description.Text="Could not read this pack’s description.";}
        };
        hint.SetBounds(0,211,408,70);hint.ForeColor=Color.LightSteelBlue;
        hint.Text=instructions;Controls.Add(hint);
        void Button(string label,int x,int width,Action click){
            var b=new Button{Text=label,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(28,38,55)};
            b.FlatAppearance.MouseOverBackColor=Color.FromArgb(36,94,176);
            b.FlatAppearance.BorderColor=Color.FromArgb(50,72,100);
            b.SetBounds(x,0,width,38);
            b.Click+=(s,e)=>{
                try{Directory.CreateDirectory(directory);click();}
                catch(Exception){hint.Text="Could not open the pack. Choose a Bedrock resource pack with a manifest.json at the top level.";}
            };
            Controls.Add(b);
        }
        Button("+ Import pack",0,90,Import);
        Button("Open folder",96,96,()=>open(directory));
        Button("Preview",198,84,Preview);
        Button("Open in game",288,120,()=>{
            if(list.SelectedItem==null){hint.Text="Select a pack from the list first.";return;}
            Send(Path.Combine(directory,list.SelectedItem.ToString()));
        });
        VisibleChanged+=(s,e)=>{if(Visible)Reload();};
    }
    void Reload(){
        list.Items.Clear();
        try{
            Directory.CreateDirectory(directory);
            foreach(var name in new[]{eclipse,solar}){
                var bundled=Path.Combine(directory,name);
                if(File.Exists(bundled))continue;
                string resource=name==solar?"Solar.mcpack":"Eclipse.mcpack";
                using(var input=typeof(TexturePacks).Assembly.GetManifestResourceStream(resource))
                using(var output=File.Open(bundled,FileMode.CreateNew,FileAccess.Write))input.CopyTo(output);
            }
            if(Directory.Exists(directory))
                foreach(var file in Directory.GetFiles(directory,"*.mcpack"))
                    if(Path.GetFileName(file)!="Solar 16x v1.1.mcpack" && Path.GetFileName(file)!="Solar 16x v1.0.mcpack" && Path.GetFileName(file)!="Celestial PvP - Eclipse.mcpack" && Path.GetFileName(file)!="Celestial PvP - Eclipse 16x v1.1.mcpack" && Path.GetFileName(file)!="Celestial PvP - Eclipse 16x v1.2.mcpack")list.Items.Add(Path.GetFileName(file));
            list.Items.Remove(eclipse);list.Items.Remove(solar);
            list.Items.Insert(0,eclipse);list.Items.Insert(1,solar);
            list.SelectedItem=eclipse;
            hint.Text=list.Items.Count==0?"Import a .mcpack or .zip file to open it in Minecraft.":instructions;
        }catch(IOException){hint.Text="Could not read the packs folder.";}
        catch(UnauthorizedAccessException){hint.Text="Could not access the packs folder.";}
    }
    void Preview(){
        if(list.SelectedItem==null)return;
        string file=Path.Combine(directory,list.SelectedItem.ToString());
        using(var stream=File.OpenRead(file))
        using(var zip=new ZipArchive(stream,ZipArchiveMode.Read))
        using(var dialog=new Form{Text="Preview • "+list.SelectedItem,StartPosition=FormStartPosition.CenterParent,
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
                            var name=Path.GetFileNameWithoutExtension(sample.Name).Replace('_',' ');
                            TextRenderer.DrawText(g,name=="cubemap 0"?"Sky":name,Font,new Rectangle(x,y+89,114,22),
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
                return text=="" || text=="pack.description" || text=="pack_description"?"No description provided.":text;
            }
        }
    }
    void Send(string path){
        if(!Path.GetExtension(path).Equals(".mcpack",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
        ReadPack(path);hint.Text=instructions;open(path);
    }
    void Import(){
        using(var dialog=new OpenFileDialog{Filter="Bedrock resource packs|*.mcpack;*.zip"}){
            if(dialog.ShowDialog()!=DialogResult.OK)return;
            ReadPack(dialog.FileName);
            string dest=Path.Combine(directory,Path.GetFileNameWithoutExtension(dialog.FileName)+".mcpack");
            if(!string.Equals(dialog.FileName,dest,StringComparison.OrdinalIgnoreCase)){
                if(File.Exists(dest)){hint.Text="This filename already exists. Select it and click Open in game.";return;}
                File.Copy(dialog.FileName,dest);
            }
            Reload();list.SelectedItem=Path.GetFileName(dest);hint.Text="Preview the pack or choose Open in game.";
        }
    }
}
