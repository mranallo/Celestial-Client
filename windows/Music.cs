using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using NAudio.Wave;
using NVorbis;

class SongSource:ISampleProvider,IDisposable {
    readonly VorbisReader reader;
    public WaveFormat WaveFormat {get;}
    public SongSource(string path){
        reader=new VorbisReader(path);
        WaveFormat=WaveFormat.CreateIeeeFloatWaveFormat(reader.SampleRate,reader.Channels);
    }
    public TimeSpan Duration=>reader.TotalTime;
    public int Read(float[] buffer,int offset,int count)=>reader.ReadSamples(buffer,offset,count);
    public void Dispose()=>reader.Dispose();
}
class Music:Form {
    readonly string folder;
    readonly List<string> library=new List<string>(),queue=new List<string>();
    readonly ListBox tracks=new ListBox(),list=new ListBox();
    readonly TextBox search=new TextBox();
    readonly Label now=new Label();
    readonly Button toggle;
    readonly TrackBar volume=new TrackBar{Minimum=0,Maximum=100,Value=50,TickStyle=TickStyle.None};
    WaveOutEvent output;
    SongSource source;
    int current=-1;
    bool looping;
    readonly Timer clock=new Timer{Interval=200};
    readonly Label elapsed=new Label{ForeColor=Color.LightSteelBlue,TextAlign=ContentAlignment.MiddleRight};
    readonly Panel fill=new Panel{BackColor=Color.FromArgb(96,167,255),Width=0,Height=5};
    TimeSpan Position=>output==null?TimeSpan.Zero:TimeSpan.FromSeconds((double)output.GetPosition()/source.WaveFormat.AverageBytesPerSecond);
    public float Progress{get;private set;}
    void UpdateProgress(){
        var duration=source?.Duration??TimeSpan.Zero;
        var position=Position;
        Progress=duration.Ticks>0?Math.Min(1f,(float)position.Ticks/duration.Ticks):0;
        fill.Width=(int)(fill.Parent.Width*Progress);
        elapsed.Text=source==null?"":position.ToString(@"m\:ss")+" / "+duration.ToString(@"m\:ss");
    }
    public void Skip(int direction){
        if(current<0 || queue.Count==0)return;
        if(direction<0 && (Position.TotalSeconds>=10 || (current==0 && !looping))){
            bool paused=output.PlaybackState==PlaybackState.Paused;
            Play(current);
            if(paused && output!=null){output.Pause();toggle.Text="Play";}
            return;
        }
        int index=current+direction;
        if(looping)index=(index+queue.Count)%queue.Count;
        if(index>=0 && index<queue.Count)Play(index);
    }
    public void AdjustVolume(int direction){
        if(current>=0 || Visible)volume.Value=Math.Max(0,Math.Min(100,volume.Value+direction*5));
    }
    public bool HandleArrow(Keys key,Message message){
        if(key==Keys.Up || key==Keys.Down){
            AdjustVolume(key==Keys.Up?1:-1);
            return true;
        }
        if(current<0 || (key!=Keys.Left && key!=Keys.Right))return false;
        // Bit 30 is set on repeated keydown messages.
        if((message.LParam.ToInt64() & (1L<<30))==0)Skip(key==Keys.Left?-1:1);
        return true;
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys key){
        if(!search.Focused && (!volume.Focused || key==Keys.Up || key==Keys.Down) && HandleArrow(key,msg))return true;
        return base.ProcessCmdKey(ref msg,key);
    }
    void Next()=>Play(looping && current+1==queue.Count?0:current+1);
    string root;
    string Playlist=>Path.Combine(folder,"playlist.txt");
    string Title(string path)=>Track.For(path).Title;
    Track selectedTrack;
    public Track Playing=>output?.PlaybackState==PlaybackState.Playing?selectedTrack:null;
    void ShowTracks(){
        tracks.Items.Clear();
        foreach(var id in library.Where(id=>Title(id).IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0))tracks.Items.Add(new Entry(id,Title(id)));
    }
    class Entry {
        public readonly string Id;
        readonly string text;
        public Entry(string id,string title){Id=id;text=title;}
        public override string ToString()=>text;
    }
    void RefreshList(int selected){
        list.Items.Clear();
        for(int i=0;i<queue.Count;i++)list.Items.Add((i==current?"♫  ":"")+(i+1)+".  "+Title(queue[i]));
        if(selected>=0 && selected<queue.Count)list.SelectedIndex=selected;
    }
    void Save(int selected){
        RefreshList(selected);
        try{Directory.CreateDirectory(folder);File.WriteAllLines(Playlist,queue);}
        catch(Exception){now.Text="Playlist could not be saved.";}
    }
    void MoveSong(int step){
        int i=list.SelectedIndex,j=i+step;
        if(i<0||j<0||j>=queue.Count)return;
        string song=queue[i];queue.RemoveAt(i);queue.Insert(j,song);
        if(current==i)current=j;else if(current==j)current=i;
        Save(j);
    }
    void Stop(){
        var old=output;output=null;current=-1;
        if(old!=null){old.Stop();old.Dispose();}
        source?.Dispose();source=null;clock.Stop();UpdateProgress();
        toggle.Text="Play";now.Text="Select a song and click Add to playlist.";
        RefreshList(list.SelectedIndex);
    }
    void Play(int i){
        Stop();
        if(i<0||i>=queue.Count)return;
        try{
            current=i;
            selectedTrack=Track.For(queue[i]);
            source=new SongSource(Path.Combine(root,queue[i]));
            var device=new WaveOutEvent();
            output=device;
            device.Init(new NAudio.Wave.SampleProviders.SampleToWaveProvider(source));
            device.Volume=volume.Value/100f;
            device.PlaybackStopped+=(s,e)=>{
                if(output!=device || IsDisposed)return;
                if(e.Exception==null)Next();
                else{Stop();now.Text="Audio playback failed.";}
            };
            device.Play();clock.Start();toggle.Text="Pause";now.Text=Title(queue[i]);RefreshList(i);
        }catch(Exception){Stop();now.Text="Cannot play this song. Check the music folder and sound output.";}
    }
    bool Scan(string path){
        if(string.IsNullOrEmpty(path)||!Directory.Exists(path))return false;
        try{
            var files=Directory.GetFiles(path,"*.ogg",SearchOption.AllDirectories);
            if(files.Length==0)return false;
            root=path.TrimEnd('\\')+"\\";
            library.Clear();library.AddRange(files.Select(f=>f.Substring(root.Length)).OrderBy(Title));
            ShowTracks();queue.Clear();
            if(File.Exists(Playlist))queue.AddRange(File.ReadAllLines(Playlist).Where(library.Contains));
            RefreshList(-1);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder,"music-folder.txt"),root);
            return true;
        }catch(Exception){return false;}
    }
    public void OpenLibrary(Form owner){
        if(library.Count==0){
            var config=Path.Combine(folder,"music-folder.txt");
            try{if(File.Exists(config))Scan(File.ReadAllText(config));}catch(IOException){}
            if(library.Count==0 && Capes.GamePath!=null){
                foreach(var pack in new[]{"vanilla_music","vanilla"})
                    if(Scan(Path.Combine(Capes.GamePath,"data","resource_packs",pack,"sounds","music")))break;
            }
            if(library.Count==0)now.Text="Choose the Minecraft sounds\\music folder to find local OGG tracks.";
        }
        Show(owner);Activate();
    }
    Button Btn(string text,int x,int y,int w,Action click){
        var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(28,38,55),ForeColor=Color.White};
        b.FlatAppearance.MouseOverBackColor=Color.FromArgb(36,94,176);
        b.FlatAppearance.BorderColor=Color.FromArgb(50,72,100);
        b.SetBounds(x,y,w,38);b.Click+=(s,e)=>click();Controls.Add(b);return b;
    }
    public Music(string data){
        folder=data;Text="Celestial Music";ClientSize=new Size(730,492);StartPosition=FormStartPosition.CenterParent;
        BackColor=Color.FromArgb(14,18,26);ForeColor=Color.White;Font=new Font("Segoe UI",10);
        FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;KeyPreview=true;
        FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
        KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape||(!search.Focused&&e.KeyCode==Keys.K)){Hide();e.SuppressKeyPress=true;}};
        Controls.Add(new Label{Text="Search Minecraft music",Left=18,Top=14,Width=310});
        Controls.Add(new Label{Text="My playlist",Left=376,Top=14,Width=310});
        search.SetBounds(18,42,334,30);search.TextChanged+=(s,e)=>ShowTracks();Controls.Add(search);
        tracks.SetBounds(18,80,334,248);list.SetBounds(376,42,336,286);
        foreach(var box in new[]{tracks,list}){
            box.BackColor=Color.FromArgb(22,30,42);box.ForeColor=Color.White;
            box.BorderStyle=BorderStyle.None;box.IntegralHeight=false;Controls.Add(box);
        }
        Action add=()=>{if(tracks.SelectedItem is Entry t){queue.Add(t.Id);Save(queue.Count-1);}};
        tracks.DoubleClick+=(s,e)=>add();list.DoubleClick+=(s,e)=>Play(list.SelectedIndex);
        Btn("Add to playlist",18,340,164,add);
        Btn("Choose folder",190,340,162,()=>{
            using(var picker=new FolderBrowserDialog{ShowNewFolderButton=false}){
                if(picker.ShowDialog()!=DialogResult.OK)return;
                Stop();if(!Scan(picker.SelectedPath))now.Text="No playable OGG tracks found.";
            }
        });
        Btn("↑",376,340,54,()=>MoveSong(-1));Btn("↓",436,340,54,()=>MoveSong(1));
        Btn("Remove",496,340,110,()=>{
            int i=list.SelectedIndex;if(i<0)return;
            if(i==current)Stop();else if(i<current)current--;
            queue.RemoveAt(i);Save(Math.Min(i,queue.Count-1));
        });
        Btn("Play here",612,340,100,()=>Play(list.SelectedIndex));
        string loopFile=Path.Combine(folder,"loop.enabled");
        looping=File.Exists(loopFile);
        Button loopButton=null;
        void UpdateLoop(){
            loopButton.Text=looping?"↻ Loop on":"↻ Loop off";
            loopButton.BackColor=looping?Color.FromArgb(36,94,176):Color.FromArgb(28,38,55);
        }
        loopButton=Btn("",596,385,116,()=>{
            looping=!looping;
            UpdateLoop();
            try{
                Directory.CreateDirectory(folder);
                if(looping)File.WriteAllText(loopFile,"on");
                else File.Delete(loopFile);
            }catch(IOException){now.Text="Loop setting could not be saved.";}
             catch(UnauthorizedAccessException){now.Text="Loop setting could not be saved.";}
        });
        UpdateLoop();
        var rail=new Panel{BackColor=Color.FromArgb(41,56,77)};
        rail.SetBounds(18,418,568,5);rail.Controls.Add(fill);Controls.Add(rail);
        elapsed.SetBounds(472,389,114,25);Controls.Add(elapsed);
        clock.Tick+=(s,e)=>UpdateProgress();
        now.AutoEllipsis=true;now.SetBounds(18,389,450,25);now.Text="Double-click a song to add it. Close this window to keep listening.";
        Controls.Add(now);
        Btn("Previous",18,430,94,()=>Skip(-1));
        toggle=Btn("Play",120,430,92,()=>{
            if(output==null)Play(0);
            else if(output.PlaybackState==PlaybackState.Playing){output.Pause();toggle.Text="Play";}
            else{output.Play();toggle.Text="Pause";}
        });
        Btn("Next",220,430,84,()=>Skip(1));Btn("Stop",312,430,80,Stop);
        var level=new Label{Text=volume.Value+"%",Left=530,Top=437,Width=60,ForeColor=Color.LightSkyBlue};
        Controls.Add(level);
        volume.SetBounds(402,430,125,40);
        volume.ValueChanged+=(s,e)=>{
            level.Text=volume.Value+"%";
            if(output!=null)output.Volume=volume.Value/100f;
        };
        Controls.Add(volume);
        Btn("Back",596,430,116,Hide);
    }
    protected override void Dispose(bool disposing){if(disposing){if(output!=null)Stop();clock.Dispose();}base.Dispose(disposing);}
}
