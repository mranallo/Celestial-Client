using System;
using System.Drawing;
using System.IO;
class WindowsLayoutTest {
    static void Main(){
        var meter=new FrameRate();
        meter.Line("Application,ProcessID,MsBetweenPresents");
        meter.Line("Minecraft,12,N/A");
        for(int n=0;n<50;n++)meter.Line("Minecraft,12,10.000");
        if(meter.Value!=100)throw new Exception("FPS");
        var sig=File.ReadAllBytes("build/win/Celestial.release");
        var exe=File.ReadAllBytes("build/win/Celestial.exe");
        var parts=Updates.Verify(sig);
        if(!Updates.Matches(exe,parts[1]))throw new Exception("Signature");
        if(Updates.Normalize("https://github.com/example/client/")!="https://github.com/example/client/releases/latest/download")
            throw new Exception("GitHub release URL");
        foreach(string url in new[]{"http://example.com","https://user@example.com/path","https://example.com/?token=secret"}){
            try{Updates.Normalize(url);throw new Exception("Invalid URL accepted");}catch(InvalidDataException){}
        }
        string cache=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        Directory.CreateDirectory(cache);
        try{
            var older=new Version("0.0.0");
            Func<byte[]> unexpected=()=>throw new Exception("Unexpected download");
            if(Updates.Stage(cache,new Version(parts[0]),sig,unexpected)!="Up to date")throw new Exception("Current version");
            if(Updates.Stage(cache,older,sig,()=>new byte[1])!="Update rejected" || File.Exists(Path.Combine(cache,"current.release")))
                throw new Exception("Bad update staged");
            if(!Updates.Stage(cache,older,sig,()=>exe).StartsWith("Update ready"))throw new Exception("Missing upgrade");
            Updates.Stage(cache,older,sig,unexpected);
            var file=Path.Combine(cache,parts[0]+".exe");
            File.WriteAllText(file,"damaged");
            Updates.Stage(cache,older,sig,()=>exe);
            if(!Updates.Matches(File.ReadAllBytes(file),parts[1]))throw new Exception("Cache repair");
        }finally{Directory.Delete(cache,true);}
        exe[0]^=1;
        if(Updates.Matches(exe,parts[1]))throw new Exception("Modified program");
        sig[0]=(byte)'9';
        try{Updates.Verify(sig);throw new Exception("Modified manifest");}catch(InvalidDataException){}
        Capes.GamePath=Environment.GetEnvironmentVariable("TEST_BEDROCK_ASSETS");
        if(!string.IsNullOrEmpty(Capes.GamePath) && !(Capes.FindPlayer()??"").Contains("minecraft:player"))
            throw new Exception("Player definition");
        Console.WriteLine("FPS and update checks passed");
        var tile=new Tile("Keystrokes",65);
        foreach(int scale in new[]{50,100,200,250}){
            tile.Scale=scale;
            foreach(var s in new[]{new Size(168,92),new Size(1920,1080),new Size(3840,2160)}){
                foreach(var p in new[]{new Point(-100,-100),new Point(600,320),new Point(5000,5000)}){
                    tile.Move(p,s);
                    if(!new Rectangle(Point.Empty,s).Contains(tile.Box(s)))throw new Exception("Bounds");
                    var copy=new Tile("Keystrokes",0);
                    copy.Load(tile.ToString());
                    if(copy.Box(s)!=tile.Box(s))throw new Exception("Settings");
                    copy.Load("0,0,0,99999");
                    if(copy.Box(s)!=tile.Box(s))throw new Exception("Malformed scale");
                }
            }
        }
        var music=new Tile("Now Playing",0);
        var screen=new Size(1920,1080);
        if(music.Box(screen).Right!=1896 || music.Box(screen).Bottom!=1056)throw new Exception("Music margins");
        music.Zoom(180);
        if(music.Scale!=250)throw new Exception("Maximum scale");
        music.Move(Point.Empty,screen);music.Reset();
        if(music.Scale!=100 || music.Box(screen).Right!=1896)throw new Exception("Reset layout");
        Console.WriteLine("Layout checks passed");
    }
}
