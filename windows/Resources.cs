using System;
using System.IO;
using System.Windows.Forms;

partial class Launcher {
    void Resources(){
        if(BedrockPacks.Running())return;
        var packs=BedrockPacks.Locate();
        if(packs==null){
            status.Text="Open Minecraft once to initialize its resource folders.";
            return;
        }
        Directory.CreateDirectory(folder);
        if(!packs.Active(BedrockPacks.BadgeId)){
            var badges=Path.Combine(folder,"CelestialBadges.mcpack");
            using(var input=typeof(Launcher).Assembly.GetManifestResourceStream("badges"))
            using(var output=File.Create(badges))input.CopyTo(output);
            packs.Enable(badges,Array.Empty<string>(),BedrockPacks.BadgeId);
        }
        packs.UpgradeActiveBundle("Solar.mcpack");
        packs.UpgradeActiveBundle("Button.mcpack");
        if(!visuals.Options(packs.Settings))status.Text="Some visual settings are unavailable in this Bedrock profile.";
        // Keep a development pack active even with all effects off, so the
        // first toggle can be picked up without changing the active list.
        if(capePending || visuals.NeedsPack || packs.CrosshairHidden || !packs.Active(Capes.Id)){
            string file=Capes.Build(folder,cape,visuals);
            if(file==null){
                using(var picker=new FolderBrowserDialog{Description="Choose Minecraft for Windows' Content or data folder to load visual modules and capes.",ShowNewFolderButton=false}){
                    if(picker.ShowDialog()==DialogResult.OK){
                        Capes.GamePath=picker.SelectedPath;
                        file=Capes.Build(folder,cape,visuals);
                    }
                }
            }
            if(file==null){status.Text="Visual pack unavailable. Select a readable Minecraft folder next launch.";return;}
            packs.Enable(file,Array.Empty<string>(),Capes.Id);
        }
        capePending=false;
    }
    string GameFolder=>Path.Combine(folder,"game-folder.txt");
    void RememberGame(){
        if(string.IsNullOrEmpty(Capes.GamePath) || !Directory.Exists(Capes.GamePath))return;
        try{Directory.CreateDirectory(folder);File.WriteAllText(GameFolder,Capes.GamePath);}
        catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void RestoreResources(){
        try{
            if(File.Exists(Path.Combine(folder,"visuals.json")))capePending=true;
            if(File.Exists(GameFolder))Capes.GamePath=File.ReadAllText(GameFolder);
            if(File.Exists(CapeFile) && int.TryParse(File.ReadAllText(CapeFile),out int saved) && saved>=0 && saved<=6){
                cape=saved;capePending=true;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
}
