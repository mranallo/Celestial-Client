using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Globalization;
using System.Security.Cryptography;

class FrameRate {
    int column=-1,count;
    double duration;
    public int Value {get;private set;}
    public bool Line(string line){
        if(string.IsNullOrEmpty(line))return false;
        var cells=line.Split(',');
        if(column<0){
            column=Array.FindIndex(cells,x=>x.Trim().Equals("MsBetweenPresents",StringComparison.OrdinalIgnoreCase));
            return false;
        }
        if(column>=cells.Length || !double.TryParse(cells[column],NumberStyles.Float,CultureInfo.InvariantCulture,out double ms)
            || !(ms>0) || ms>10000)return false;
        duration+=ms;count++;
        if(duration<500)return false;
        Value=(int)Math.Round(1000*count/duration);
        duration=0;count=0;return true;
    }
}

class FpsMeter:IDisposable {
    Process capture;
    int target;
    volatile int value,stamp;
    public int Reading=>target!=0 && value>0 && unchecked((uint)(Environment.TickCount-stamp))<=4000?value:-1;
    public string Label => target==0?"FPS":value<0?"FPS unavailable":
        Reading<0?"FPS  …":value+" FPS";
    public void Start(int pid,string folder) {
        if(target==pid)return;
        Dispose();target=pid;
        try{
            Directory.CreateDirectory(folder);
            var exe=Path.Combine(folder,"PresentMon-2.6.1.exe");
            using(var license=Assembly.GetExecutingAssembly().GetManifestResourceStream("pm-license"))
            using(var output=File.Create(Path.Combine(folder,"PresentMon-LICENSE.txt")))license.CopyTo(output);
            using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("pm"))
            using(var output=File.Create(exe))input.CopyTo(output);
            using(var sha=SHA256.Create())
            using(var input=File.OpenRead(exe))
                if(BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant()!=
                   "809c339627136cb618b1c702a330045614d90bed42a9a4c74f0d817d8142845a")throw new InvalidDataException();
            var p=new Process{StartInfo=new ProcessStartInfo(exe,
                "--process_id "+pid+" --session_name Celestial"+pid+" --output_stdout --no_console_stats "+
                "--v1_metrics --no_track_input --no_track_gpu --no_track_display --terminate_on_proc_exit"){
                CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true}};
            var meter=new FrameRate();
            p.OutputDataReceived+=(s,e)=>{
                if(p!=capture)return;
                if(e.Data==null){value=-1;return;}
                if(meter.Line(e.Data)){value=meter.Value;stamp=Environment.TickCount;}
            };
            capture=p;p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();
        }catch(Exception){value=-1;}
    }
    public void Dispose(){
        var pid=target;var p=capture;capture=null;target=0;value=0;
        if(p==null)return;
        try{
            if(!p.HasExited){
                using(var stop=Process.Start(new ProcessStartInfo(p.StartInfo.FileName,
                    "--session_name Celestial"+pid+" --terminate_existing_session"){
                    UseShellExecute=false, CreateNoWindow=true}))stop.WaitForExit(900);
                if(!p.WaitForExit(900))p.Kill();
            }
        }catch(InvalidOperationException){}
        catch(System.ComponentModel.Win32Exception){}finally{p.Dispose();}
    }
}
