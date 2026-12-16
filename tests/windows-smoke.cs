using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Collections.Generic;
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
        CheckVisuals(root,packs);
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
    static void CheckVisuals(string root,BedrockPacks packs){
        var visuals=new Visuals(root);
        Assert(!visuals.NeedsPack && Visuals.Modules.Length==13);
        void Cycle(string id)=>visuals.Cycle(Visuals.Modules.Single(m=>m.id==id));
        string options=Path.Combine(packs.Settings,"options.txt");
        const string old="gfx_damagebobbing:0.7\r\ngfx_viewbobbing:1\r\nglint_speed:0.5\r\nother:x:y\r\n";
        File.WriteAllText(options,old);
        foreach(var id in new[]{"damage","bob","speed","glint","fire"})Cycle(id);
        Assert(new Visuals(root)["bob"]==1 && visuals.NeedsPack);
        Assert(visuals.Options(packs.Settings) && visuals.Options(packs.Settings));
        Assert(File.ReadAllText(options)=="gfx_damagebobbing:0\r\ngfx_viewbobbing:0\r\nglint_speed:0.15\r\nother:x:y\r\n");
        Assert(!Directory.Exists(Path.Combine(root,"development_behavior_packs")));
        Assert(!Directory.Exists(Path.Combine(root,"behavior_packs")));
        using(var file=File.OpenRead(Capes.Build(root,0,visuals)))
        using(var zip=new ZipArchive(file,ZipArchiveMode.Read)){
            Assert(zip.GetEntry("entity/player.entity.json")==null);
            Assert(zip.GetEntry("textures/blocks/fire_0.png")!=null && zip.GetEntry("textures/misc/enchanted_actor_glint.png")!=null);
        }
        var renders=Directory.CreateDirectory(Path.Combine(root,"resource_packs","vanilla","render_controllers"));
        const string rc="render_controllers/player.render_controllers.json";
        File.WriteAllText(Path.Combine(renders.FullName,"player.render_controllers.json"),"{\"render_controllers\":{\"controller.render.player.first_person\":{}}}");
        Cycle("block");Cycle("hurt");
        visuals.CustomCrosshair=true;
        var installedAssets=Environment.GetEnvironmentVariable("CELESTIAL_TEST_GAME");
        if(!string.IsNullOrEmpty(installedAssets))Capes.GamePath=Path.Combine(installedAssets,"assets","assets");
        var path=Capes.Build(root,1,visuals);
        packs.Enable(path,new string[0],Capes.Id);
        var target=Path.Combine(root,"development_resource_packs","Celestial-"+Capes.Id);
        var config=Path.Combine(packs.Settings,"global_resource_packs.json");
        var snapshot=File.ReadAllText(config);
        var oldFolder=Path.Combine(root,"resource_packs","Celestial-"+Capes.Id);
        Directory.Move(target,oldFolder);
        Assert(!packs.RefreshVisuals(path));
        packs.Enable(path,new string[0],Capes.Id);
        Assert(!Directory.Exists(oldFolder));
        var player=File.ReadAllText(Path.Combine(target,"entity/player.entity.json"));
        Assert(player.Contains("query.is_sneaking") && player.Contains("query.is_using_item") && player.Contains("controller.render.celestial.cape"));
        Assert(File.ReadAllText(Path.Combine(target,rc)).Contains("is_hurt_color"));
        Assert(packs.CrosshairHidden);
        var crosshair=Path.Combine(target,"textures","ui","cross_hair.png");
        using(var blank=new Bitmap(crosshair))Assert(blank.Width==16 && blank.GetPixel(7,7).A==0);
        visuals.CustomCrosshair=false;
        foreach(var module in Visuals.Modules)while(visuals[module.id]>0)Cycle(module.id);
        Assert(!visuals.NeedsPack && visuals.Options(packs.Settings));
        Assert(File.ReadAllText(options)==old);
        Assert(packs.RefreshVisuals(Capes.Build(root,1,visuals)));
        Assert(!packs.CrosshairHidden && !File.Exists(crosshair));
        Assert(File.ReadAllText(config)==snapshot);
        Assert(!File.Exists(Path.Combine(target,"animations/celestial_guard.animation.json")));
        Assert(!File.Exists(Path.Combine(target,rc)) && !File.Exists(Path.Combine(target,"textures/blocks/fire_0.png")));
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
        // A layout from the six-module client has a theme after its final tile.
        File.WriteAllLines(Path.Combine(root,"layout.txt"),new[]{"0","1,100,75,110","1,-1,-1,100",
            "1,-1,-1,100","1,-1,-1,100","1,-1,-1,100","1,-1,-1,100","Solar"});
        using(var launcher=new Launcher(root)){
            launcher.Show();Application.DoEvents();
            var menu=(Form)Field(launcher,"gameMenu");
            var hud=(Hud)Field(launcher,"hud");
            Assert(hud.Theme.Name=="Solar" && hud.Tiles[0].X==100 && hud.Tiles[0].Scale==110);
            Assert(hud.Tiles.Length==12 && !hud.Tiles.Skip(6).Any(t=>t.Enabled));
            hud.Tiles[0].Reset();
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
            void Theme(string name){
                var bar=menu.Controls.OfType<Panel>().Single(p=>p.Name=="themePicker");
                bar.Controls.OfType<Button>().Single(b=>b.AccessibleName==name).PerformClick();
                Assert(hud.Theme.Name==name);
                Assert(File.ReadAllLines(Path.Combine(root,"layout.txt")).Last()==name);
            }
            Call(launcher,"Home");
            Assert(MenuTheme.All.Length==6);
            foreach(var theme in MenuTheme.All.Reverse()){
                Theme(theme.Name);
                var home=menu.Controls.OfType<Panel>().Single(p=>p.Name!="themePicker");
                var modules=home.Controls.OfType<Button>().Single(b=>b.Text=="Modules");
                Assert(home.BackColor==theme.Surface && modules.BackColor==theme.Button);
                Assert(modules.FlatAppearance.MouseOverBackColor==theme.Hover);
            }
            Theme("Nebula");Picture(menu,"home");
            Call(launcher,"Modules",2);Theme("Solar");
            Assert(menu.Controls.OfType<Panel>().Any(p=>p.Controls.OfType<Label>().Any(l=>l.Text=="Input")));
            Call(launcher,"Modules",0);Theme("Aurora");Picture(menu,"modules");
            Button Row(string label)=>menu.Controls.OfType<Panel>().SelectMany(p=>p.Controls.OfType<Button>()).Single(b=>b.Text.Contains(label));
            Row("Next").PerformClick();
            Picture(menu,"crosshairs");
            Assert(Hud.Crosshairs.Length==6);
            for(int style=0;style<Hud.Crosshairs.Length;style++){
                Row(Hud.Crosshairs[style].name+"  ›").PerformClick();
                Assert(hud.CrosshairStyle==(style+1)%6 && !hud.Tiles[6].Enabled);
            }
            foreach(var tile in hud.Tiles.Skip(6)){
                Row(tile.Title).PerformClick();
                Assert(tile.Enabled);
            }
            Row("Previous").PerformClick();
            Row("FPS Display").PerformClick();
            Assert(!hud.Tiles[4].Enabled && hud.NeedsFps);
            // Exercise sampling without calling native keyboard or frame capture APIs.
            Call(launcher,"Toggle",9);
            var clicks=(Queue<long>)Field(hud,"left");
            var cps=(Queue<int>)Field(hud,"cpsHistory");
            var fpsHistory=(Queue<int>)Field(hud,"fpsHistory");
            for(int i=0;i<40;i++){
                clicks.Enqueue(i);
                Call(hud,"SampleWidgets",250L*i);
                Call(hud,"SampleWidgets",250L*i+50);
            }
            Assert(cps.SequenceEqual(Enumerable.Range(9,32)));
            Assert(fpsHistory.Count==32 && fpsHistory.All(v=>v==-1));
            hud.Pause();
            Assert(cps.Count==0 && fpsHistory.Count==0);
            Call(launcher,"Toggle",9);
            Call(launcher,"Toggle",11);
            Assert(!hud.NeedsFps);
            Call(launcher,"Toggle",11);
            Call(launcher,"Toggle",4);
            Assert(hud.Theme.Name=="Aurora");
            Assert(menu.Controls.OfType<Panel>().All(p=>p.BackColor==hud.Theme.Surface));
            menu.Controls.OfType<Panel>().SelectMany(p=>p.Controls.OfType<Button>()).Single(b=>b.Text.Contains("Visuals")).PerformClick();
            Button Visual(string label)=>menu.Controls.OfType<Panel>().Single().Controls.OfType<Button>().Single(b=>b.Text.Trim()==label);
            Visual("Low Fire").PerformClick();
            Assert(new Visuals(root)["fire"]==1);
            Assert(menu.Controls.OfType<Panel>().Single().BackColor==hud.Theme.Surface);
            Picture(menu,"effects");
            Visual("Low Fire").PerformClick();
            Visual("Camera").PerformClick();
            Visual("No Hurt Cam").PerformClick();
            Assert(new Visuals(root)["damage"]==1);
            Visual("No Hurt Cam").PerformClick();
            Visual("Back").PerformClick();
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
            Assert(hud.BackColor==hud.Theme.Button);
            Assert(((Panel)Field(hud,"toolbar")).BackColor==hud.Theme.Surface);
            using(var snapshot=new Bitmap(hud.Width,hud.Height)){
                hud.SongProgress=()=>0.5f;
                hud.DrawToBitmap(snapshot,hud.ClientRectangle);
                var fps=hud.Tiles[4].Box(hud.Size);
                var song=hud.Tiles[5].Box(hud.Size);
                var center=hud.Tiles[6].Box(hud.Size);
                Assert(center.X+center.Width/2==hud.Width/2 && center.Y+center.Height/2==hud.Height/2);
                Assert(snapshot.GetPixel(hud.Width/2,hud.Height/2-11).ToArgb()==hud.Theme.Accent.ToArgb());
                Assert(snapshot.GetPixel(fps.X+2,fps.Y+10).ToArgb()==hud.Theme.Accent.ToArgb());
                Assert(snapshot.GetPixel(song.X+90,song.Y+70).ToArgb()==hud.Theme.Accent.ToArgb());
                Assert(snapshot.GetPixel(song.X+250,song.Y+70).ToArgb()==hud.Theme.Line.ToArgb());
            }
            Picture(hud,"layout");hud.EndEdit();
            ((Button)Field(launcher,"launcherStyle")).PerformClick();
            Assert(hud.CrosshairStyle==1);
            Call(launcher,"OpenMusic");
            var player=(Music)Field(launcher,"music");
            Assert(player.Visible);
            var libraryFolder=Path.Combine(root,"music");
            Directory.CreateDirectory(libraryFolder);
            File.WriteAllText(Path.Combine(libraryFolder,"calm3.ogg"),"");
            Assert((bool)Call(player,"Scan",libraryFolder));
            var tracks=(ListBox)Field(player,"tracks");
            Assert(tracks.Items.Count==1 && tracks.Items[0].ToString()=="Sweden");
            var tabs=(Button[])Field(player,"tabs");
            var rename=(Button)Field(player,"rename");
            Assert(tabs.Length==3);
            tabs[1].PerformClick();rename.PerformClick();
            ((TextBox)Field(player,"renameField")).Text="  Night mix  ";
            rename.PerformClick();
            Assert(tabs[1].Text=="Night mix");
            var songFile=Path.Combine(root,"Test Artist - calm3.wav");
            using(var writer=new NAudio.Wave.WaveFileWriter(songFile,new NAudio.Wave.WaveFormat(44100,16,1)))
                writer.Write(new byte[8820],0,8820);
            Call(player,"ImportFiles",(object)new[]{songFile,songFile});
            var playlist=(ListBox)Field(player,"list");
            Assert(playlist.Items.Count==1 && playlist.Items[0].ToString()=="1.  calm3");
            File.Delete(songFile);
            using(var source=new SongSource(Path.Combine(root,"Imported Music",Path.GetFileName(songFile))))
                Assert(source.Read(new float[100],0,100)==100);
            var imported=Track.For("@local/Test Artist - calm3.wav");
            Assert(imported.Artist=="Test Artist" && imported.Title=="calm3");
            var audio=Path.Combine(root,"Imported Music",Path.GetFileName(songFile));
            Assert(Track.LocalCover(audio)==null);
            var cover=Path.ChangeExtension(audio,".jpg");
            File.Copy("assets/covers/alpha.jpg",cover);
            using(var art=Track.LocalCover(audio)){
                File.Delete(cover);
                Assert(art!=null && Field(Track.For("@local/"+Path.GetFileName(audio),art),"cover")==art);
            }
            tabs[2].PerformClick();Assert(playlist.Items.Count==0);
            tabs[0].PerformClick();Assert(playlist.Items.Count==0);
            tabs[1].PerformClick();Assert(playlist.Items.Count==1);
            player.AdjustVolume(1);
            Assert(File.ReadAllText(Path.Combine(root,"volume.txt"))=="55");
            Picture(player,"music");player.Hide();Assert(menu.Visible);
            launcher.Close();
        }
        using(var reopened=new Music(root)){
            reopened.OpenLibrary(new Rectangle(0,0,1024,768));
            Assert(((ListBox)Field(reopened,"list")).Items.Count==1);
            Assert(((Button[])Field(reopened,"tabs"))[1].Text=="Night mix");
            Assert(((ListBox)Field(reopened,"tracks")).Items.Count==2);
        }
        using(var restored=new Launcher(root)){
            var hud=(Hud)Field(restored,"hud");
            Assert(hud.Theme.Name=="Aurora" && hud.Tiles.Skip(6).All(t=>t.Enabled));
            Assert(hud.CrosshairStyle==1);
        }
    }
    [STAThread] static void Main(){
        string root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        try{CheckPacks(root);CheckWindows(root);}finally{if(Directory.Exists(root))Directory.Delete(root,true);}

        Console.WriteLine("Pack activation, preservation and cape generation passed");
    }
}
