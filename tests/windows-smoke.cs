using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using System.Linq;
using System.IO.Compression;

class Smoke {
    static void Assert(bool condition){if(!condition)throw new Exception("Parity check failed");}
    static void CheckPacks(string root){
        Directory.CreateDirectory(Path.Combine(root,"minecraftpe"));
        var cfg=Path.Combine(root,"minecraftpe","global_resource_packs.json");
        File.WriteAllText(cfg,"[{\"pack_id\":\"other\",\"version\":[1,0,0]}]");
        var packs=new BedrockPacks(root,root);
        string eclipse="assets/Celestial-Eclipse.mcpack",solar="assets/Celestial-Solar.mcpack";
        string button="assets/Celestial-Button.mcpack";
        var ids=new[]{BedrockPacks.Id(eclipse),BedrockPacks.Id(solar),BedrockPacks.Id(button)};
        packs.Enable(eclipse,ids);
        Assert(packs.Active(ids[0]));
        packs.Enable(solar,ids);
        Assert(packs.Active(ids[1]) && !packs.Active(ids[0]) && packs.Active("other"));
        var installed=Path.Combine(root,"resource_packs","Celestial-"+ids[1]);
        var manifest=Path.Combine(installed,"manifest.json");
        File.WriteAllText(manifest,File.ReadAllText(manifest).Replace("[1, 2, 1]","[1, 2, 0]"));
        var fire=Path.Combine(installed,"textures","blocks","fire_0.png");
        File.WriteAllText(fire,"old fire");
        packs.UpgradeActiveBundle("Solar.mcpack");
        Assert(!File.Exists(fire) && packs.Active(ids[1]) && packs.Active("other"));
        Assert(File.ReadAllText(manifest).Contains("Celestial PvP · Solar"));
        packs.Enable(button,ids);
        Assert(packs.Active(ids[2]) && !packs.Active(ids[1]) && packs.Active("other"));
        installed=Path.Combine(root,"resource_packs","Celestial-"+ids[2]);
        manifest=Path.Combine(installed,"manifest.json");
        File.WriteAllText(manifest,File.ReadAllText(manifest).Replace("[1, 1, 2]","[1, 1, 1]"));
        fire=Path.Combine(installed,"textures","blocks","soul_fire_0.png");
        File.WriteAllText(fire,"old fire");
        packs.UpgradeActiveBundle("Button.mcpack");
        Assert(!File.Exists(fire) && packs.Active(ids[2]) && packs.Active("other"));
        packs.Disable(ids[2]);
        Assert(!packs.Active(ids[2]) && packs.Active("other"));
        var player=Path.Combine(root,"resource_packs","vanilla","entity");
        Directory.CreateDirectory(player);
        File.WriteAllText(Path.Combine(player,"player.entity.json"),"{\"minecraft:client_entity\":{\"description\":{\"identifier\":\"minecraft:player\",\"textures\":{},\"geometry\":{\"cape\":\"cape\"},\"materials\":{\"cape\":\"cape\"},\"render_controllers\":[]}}}");
        Capes.GamePath=root;
        for(int i=1;i<=6;i++){
            var path=Capes.Build(root,i);
            packs.Enable(path,new string[0],Capes.Id);
            using(var file=File.OpenRead(path))
            using(var zip=new ZipArchive(file,ZipArchiveMode.Read))
                Assert(zip.Entries.Count(e=>e.FullName.EndsWith(".png"))==(i==3?53:i==5?42:1));
        }
        string invalid=Path.Combine(root,"invalid.mcpack");
        using(var dest=File.Create(invalid))
        using(var zip=new ZipArchive(dest,ZipArchiveMode.Create)){
            using(var entry=zip.CreateEntry("manifest.json").Open()){
                var json=File.ReadAllBytes("artwork/solar.json");
                entry.Write(json,0,json.Length);
            }
            zip.CreateEntry("../escape");
        }
        try{packs.Enable(invalid,ids);throw new Exception("Invalid path accepted");}catch(InvalidDataException){}
        Assert(packs.Active(Capes.Id) && !packs.Active(ids[1]) && !File.Exists(Path.Combine(root,"escape")));
        packs.Disable(Capes.Id);
        Assert(packs.Active("other") && !packs.Active(Capes.Id));
    }
    static object Call(object obj,string method,params object[] args)=>obj.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(obj,args);
    static object Field(object obj,string name)=>obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(obj);
    static void Picture(Form form,string name){
        using(var b=new Bitmap(form.Width,form.Height)){
            Application.DoEvents();
            if(Environment.GetEnvironmentVariable("CELESTIAL_TEST_SHOTS")!="1")return;
            using(var g=Graphics.FromImage(b))g.CopyFromScreen(form.Location,Point.Empty,b.Size);
            b.Save("build/"+name+".png");
        }
    }
    static void CheckWindows(string root){
        Application.EnableVisualStyles();
        using(var launcher=new Launcher(root)){
            launcher.Show();Application.DoEvents();
            var menu=(Form)Field(launcher,"gameMenu");
            var hud=(Hud)Field(launcher,"hud");
            Picture(launcher,"launcher");
            var library=launcher.Controls.OfType<Panel>().Single(p=>p.Controls.OfType<TexturePacks>().Any());
            var packs=library.Controls.OfType<TexturePacks>().Single();
            Assert(!packs.Visible);
            library.Controls.OfType<Button>().First(b=>b.Text=="Texture Packs").PerformClick();
            Application.DoEvents();
            var list=packs.Controls.OfType<Panel>().Single().Controls.OfType<Panel>().OrderBy(c=>c.Top).ToList();
            Assert(packs.Visible && list.Count==3);
            var names=new[]{"Celestial PvP · Eclipse","Celestial PvP · Solar","Celestial PvP · Button"};
            for(int i=0;i<names.Length;i++)
                Assert(list[i].Controls.OfType<Label>().Any(l=>l.Text==names[i]));
            Assert(list[2].Controls.OfType<Label>().Any(l=>l.Text.Contains("16×")));
            Picture(launcher,"textures");
            library.Controls.OfType<Button>().First(b=>b.Text=="HUD modules").PerformClick();
            Assert(!packs.Visible);
            launcher.GetType().GetField("menu",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(launcher,true);
            Call(launcher,"Home");Picture(menu,"home");
            Call(launcher,"Modules",0);Picture(menu,"modules");
            Call(launcher,"Toggle",4);Assert(!hud.Tiles[4].Enabled);Call(launcher,"Toggle",4);
            Call(launcher,"Wardrobe");Picture(menu,"cosmetics");
            var cards=menu.Controls.OfType<Panel>().Single().Controls.OfType<Button>();
            foreach(var name in new[]{"Solar","Pop Cat","Button"}){
                var card=cards.Single(b=>b.Text.StartsWith(name+Environment.NewLine));
                card.PerformClick();
                Assert(card.Text.Contains("SELECTED"));
                Assert(File.ReadAllText(Path.Combine(root,"cape.txt"))==(name=="Solar"?"4":name=="Pop Cat"?"5":"6"));
            }
            Call(launcher,"Home");
            hud.Edit(new Rectangle(0,0,1024,768),5);
            Picture(hud,"layout");hud.EndEdit();
            Call(launcher,"OpenMusic");
            var player=(Music)Field(launcher,"music");
            Assert(player.Visible);
            var libraryFolder=Path.Combine(root,"music");
            Directory.CreateDirectory(libraryFolder);
            File.WriteAllText(Path.Combine(libraryFolder,"calm3.ogg"),"");
            Assert((bool)Call(player,"Scan",libraryFolder));
            var tracks=(ListBox)Field(player,"tracks");
            Assert(tracks.Items.Count==1 && tracks.Items[0].ToString()=="Sweden");
            player.AdjustVolume(1);
            Assert(File.ReadAllText(Path.Combine(root,"volume.txt"))=="55");
            Picture(player,"music");player.Hide();Assert(menu.Visible);
            launcher.Close();
        }
    }
    [STAThread] static void Main(){
        string root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        try{CheckPacks(root);CheckWindows(root);}finally{if(Directory.Exists(root))Directory.Delete(root,true);}

        Console.WriteLine("Pack activation, preservation and cape generation passed");
    }
}
