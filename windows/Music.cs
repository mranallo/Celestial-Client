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
    readonly AudioFileReader audio;
    public WaveFormat WaveFormat {get;}
    public SongSource(string path){
        if(!Path.GetExtension(path).Equals(".ogg",StringComparison.OrdinalIgnoreCase)){
            audio=new AudioFileReader(path);
            WaveFormat=audio.WaveFormat;
            return;
        }
        reader=new VorbisReader(path);
        WaveFormat=WaveFormat.CreateIeeeFloatWaveFormat(reader.SampleRate,reader.Channels);
    }
    public TimeSpan Duration=>audio?.TotalTime??reader.TotalTime;
    public int Read(float[] buffer,int offset,int count)=>audio?.Read(buffer,offset,count)??reader.ReadSamples(buffer,offset,count);
    public void Dispose(){audio?.Dispose();reader?.Dispose();}
}
partial class Music:Form {
    readonly string folder;
    readonly List<string> library=new List<string>(),queue=new List<string>();
    readonly ListBox tracks=new ListBox(),list=new ListBox();
    readonly TextBox search=new TextBox();
    readonly Label now=new Label(),playlistLabel;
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
        if(!renameField.Focused && !search.Focused && HandleArrow(key,msg))return true;
        return base.ProcessCmdKey(ref msg,key);
    }
    void Next()=>Play(looping && current+1==queue.Count?0:current+1);
    readonly Dictionary<string,string> paths=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    string Title(string path)=>Track.For(path).Title;
    Track selectedTrack;
    Bitmap localCover;
    public Track Playing=>output?.PlaybackState==PlaybackState.Playing?selectedTrack:null;
    void ShowTracks(){
        tracks.Items.Clear();
        foreach(var id in library){
            var track=Track.For(id);
            if((track.Title+" "+track.Artist+" "+id).IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)<0)continue;
            tracks.Items.Add(new Entry(id,track.Title+(id.StartsWith("@local/")?"  ·  "+track.Artist:"")));
        }
    }
    class Entry {
        public readonly string Id;
        readonly string text;
        public Entry(string id,string title){Id=id;text=title;}
        public override string ToString()=>text;
    }
    void RefreshList(int selected){
        playlistLabel.Text=names[slot]+"   ·   "+queue.Count;
        list.Items.Clear();
        for(int i=0;i<queue.Count;i++)list.Items.Add((i+1)+".  "+Title(queue[i])+(paths.ContainsKey(queue[i])?"":"  (missing)"));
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
    public Action CloseMenu;
    public void Stop(){
        var old=output;output=null;current=-1;
        if(old!=null){old.Stop();old.Dispose();}
        source?.Dispose();source=null;clock.Stop();UpdateProgress();
        selectedTrack=null;localCover?.Dispose();localCover=null;
        toggle.Text="Play";now.Text="Select a song to add it to your playlist.";
        RefreshList(list.SelectedIndex);
    }
    void Play(int i){
        Stop();
        if(i<0||i>=queue.Count)return;
        try{
            current=i;
            source=new SongSource(paths[queue[i]]);
            if(queue[i].StartsWith("@local/"))localCover=Track.LocalCover(paths[queue[i]]);
            selectedTrack=Track.For(queue[i],localCover);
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
            string root=path.TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            var roots=new List<string>{root};
            var packDir=Directory.GetParent(path.TrimEnd(Path.DirectorySeparatorChar))?.Parent;
            if(packDir!=null && (packDir.Name=="vanilla_music" || packDir.Name=="vanilla") && packDir.Parent!=null){
                roots.Clear();
                foreach(var pack in new[]{"vanilla","vanilla_music"})
                    roots.Add(Path.Combine(packDir.Parent.FullName,pack,"sounds","music")+Path.DirectorySeparatorChar);
            }
            var found=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach(var dir in roots)if(Directory.Exists(dir))
                foreach(var file in Directory.GetFiles(dir,"*.ogg",SearchOption.AllDirectories))
                    found[file.Substring(dir.Length)]=file;
            if(found.Count==0)return false;
            paths.Clear();foreach(var item in found)paths.Add(item.Key,item.Value);
            ReloadLibrary();
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder,"music-folder.txt"),root);
            return true;
        }catch(Exception){return false;}
    }
    bool HasGameTracks=>paths.Keys.Any(id=>!id.StartsWith("@local/"));
    public void OpenLibrary(Rectangle area){
        if(!HasGameTracks){
            var config=Path.Combine(folder,"music-folder.txt");
            try{if(File.Exists(config))Scan(File.ReadAllText(config));}catch(IOException){}
            if(!HasGameTracks && Capes.GamePath!=null){
                foreach(string prefix in new[]{@"data\resource_packs","resource_packs",""}){
                    foreach(var pack in new[]{"vanilla_music","vanilla"})
                        if(Scan(Path.Combine(Capes.GamePath,prefix,pack,"sounds","music")))break;
                    if(HasGameTracks)break;
                }
            }
            if(!HasGameTracks)ReloadLibrary();
            if(library.Count==0)now.Text="Import audio files or choose your Minecraft music folder.";
        }
        if(current<0)LoadQueue();
        StartPosition=FormStartPosition.Manual;
        Location=new Point(area.Left+(area.Width-Width)/2,area.Top+(area.Height-Height)/2);
        Show();Activate();tracks.Focus();
    }
    Button Btn(string text,int x,int y,int w,Action click){
        var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(28,38,55),ForeColor=Color.White};
        b.FlatAppearance.MouseOverBackColor=Color.FromArgb(36,94,176);
        b.FlatAppearance.BorderColor=Color.FromArgb(50,72,100);
        b.SetBounds(x,y,w,38);b.Click+=(s,e)=>click();Controls.Add(b);return b;
    }
    public Music(string data){
        folder=data;Text="Celestial Music";ClientSize=new Size(830,550);StartPosition=FormStartPosition.CenterParent;
        BackColor=Color.FromArgb(14,18,26);ForeColor=Color.White;Font=new Font("Segoe UI",10);
        FormBorderStyle=FormBorderStyle.None;TopMost=true;ShowInTaskbar=false;MaximizeBox=false;MinimizeBox=false;KeyPreview=true;
        FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
        KeyDown+=(s,e)=>{
            if(renameField.Focused){
                if(e.KeyCode==Keys.Enter || e.KeyCode==Keys.Escape){FinishRename(e.KeyCode==Keys.Enter);e.SuppressKeyPress=true;}
                return;
            }
            if(e.KeyCode==Keys.Escape){if(search.Focused){search.Clear();tracks.Focus();}else Hide();e.SuppressKeyPress=true;}
            else if(!search.Focused && e.KeyCode==Keys.K){e.SuppressKeyPress=true;CloseMenu?.Invoke();}};
        Btn("‹  Back",18,16,74,Hide);
        Ui.Text(this,"♫   Music",108,16,147,34,22);
        search.SetBounds(26,74,370,28);
        search.BackColor=Color.FromArgb(11,16,24);search.ForeColor=Color.White;
        search.BorderStyle=BorderStyle.None;
        var searchBox=new Panel{BackColor=search.BackColor};searchBox.SetBounds(18,66,389,39);
        search.Location=new Point(10,10);
        search.TextChanged+=(s,e)=>ShowTracks();
        searchBox.Controls.Add(search);Controls.Add(searchBox);
        var placeholder=Ui.Text(searchBox,"Search music or artist",10,4,355,31);
        placeholder.ForeColor=Ui.Muted;placeholder.BringToFront();
        placeholder.Click+=(s,e)=>search.Focus();
        search.GotFocus+=(s,e)=>placeholder.Visible=false;
        search.LostFocus+=(s,e)=>placeholder.Visible=search.TextLength==0;
        playlistLabel=Ui.Text(this,"",425,66,192,39);
        playlistLabel.UseMnemonic=false;
        InitPlaylists();
        tracks.SetBounds(18,116,389,306);list.SetBounds(423,116,389,306);
        foreach(var box in new[]{tracks,list}){
            box.BackColor=Ui.Surface;box.ForeColor=Color.White;
            box.DrawMode=DrawMode.OwnerDrawFixed;box.ItemHeight=43;
            box.BorderStyle=BorderStyle.None;box.IntegralHeight=false;Controls.Add(box);
            box.DrawItem+=(s,e)=>{
                if(e.Index<0 || e.Index>=box.Items.Count)return;
                bool libraryRow=box==tracks;
                var bounds=e.Bounds;bounds.Height-=3;
                using(var fillColor=new SolidBrush(!libraryRow && current==e.Index?Color.FromArgb(33,71,122):Color.FromArgb(22,30,42)))
                    e.Graphics.FillRectangle(fillColor,bounds);
                TextRenderer.DrawText(e.Graphics,box.Items[e.Index].ToString(),Font,
                    new Rectangle(10,bounds.Y,box.ClientSize.Width-(libraryRow?58:132),40),Color.White,
                    TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
                string[] actions=libraryRow?new[]{"+"}:new[]{"×","↓","↑"};
                for(int i=0;i<actions.Length;i++){
                    var rect=new Rectangle(box.ClientSize.Width-38*(i+1),bounds.Y+4,32,32);
                    using(var bg=new SolidBrush(Color.FromArgb(26,34,48)))e.Graphics.FillRectangle(bg,rect);
                    TextRenderer.DrawText(e.Graphics,actions[i],Font,rect,Color.LightSkyBlue,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
                }
            };
        }
        void Append(int i){
            if(i<0 || i>=tracks.Items.Count)return;
            queue.Add(((Entry)tracks.Items[i]).Id);Save(queue.Count-1);list.Focus();
        }
        search.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){Append(0);e.SuppressKeyPress=true;}};
        tracks.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Append(tracks.IndexFromPoint(e.Location));};
        list.MouseClick+=(s,e)=>{
            int i=list.IndexFromPoint(e.Location);
            if(e.Button!=MouseButtons.Left || i<0 || i>=queue.Count)return;
            list.SelectedIndex=i;
            int distance=list.ClientSize.Width-e.X;
            if(distance>114){Play(i);return;}
            if(distance>38){MoveSong(distance>76?-1:1);return;}
            bool resume=i==current && output?.PlaybackState==PlaybackState.Playing;
            if(i==current)Stop();else if(i<current)current--;
            queue.RemoveAt(i);Save(Math.Min(i,queue.Count-1));if(resume && i<queue.Count)Play(i);
        };
        string loopFile=Path.Combine(folder,"loop.enabled");
        looping=File.Exists(loopFile);
        Button loopButton=null;
        void UpdateLoop(){
            loopButton.Text=looping?"↻ Loop on":"↻ Loop off";
            loopButton.BackColor=looping?Color.FromArgb(36,94,176):Color.FromArgb(28,38,55);
        }
        loopButton=Btn("",706,66,106,()=>{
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
        rail.SetBounds(18,469,794,5);rail.Controls.Add(fill);Controls.Add(rail);
        elapsed.SetBounds(690,431,122,30);Controls.Add(elapsed);
        clock.Tick+=(s,e)=>UpdateProgress();
        now.AutoEllipsis=true;now.SetBounds(18,431,662,30);now.Text="Turn down Minecraft’s Music slider to avoid overlapping songs.";
        Controls.Add(now);
        Btn("◀",18,492,36,()=>Skip(-1));
        toggle=Btn("Play",60,492,78,()=>{
            if(output==null)Play(0);
            else if(output.PlaybackState==PlaybackState.Playing){output.Pause();toggle.Text="Play";}
            else{output.Play();toggle.Text="Pause";}
        });
        Btn("▶",144,492,36,()=>Skip(1));Btn("Stop",186,492,62,Stop);
        string volumeFile=Path.Combine(folder,"volume.txt");
        try{if(File.Exists(volumeFile) && int.TryParse(File.ReadAllText(volumeFile),out var saved))
            volume.Value=Math.Max(0,Math.Min(100,saved));}catch(IOException){}catch(UnauthorizedAccessException){}
        var level=new Label{Text=volume.Value+"%",Left=576,Top=500,Width=60,ForeColor=Color.LightSkyBlue};
        Controls.Add(level);
        volume.SetBounds(632,492,180,40);
        volume.ValueChanged+=(s,e)=>{
            level.Text=volume.Value+"%";
            try{Directory.CreateDirectory(folder);File.WriteAllText(volumeFile,volume.Value.ToString());}
            catch(IOException){}catch(UnauthorizedAccessException){}
            if(output!=null)output.Volume=volume.Value/100f;
        };
        Controls.Add(volume);
        Btn("Choose folder",260,492,142,()=>{
            using(var picker=new FolderBrowserDialog{ShowNewFolderButton=false}){
                if(picker.ShowDialog()!=DialogResult.OK)return;
                Stop();if(!Scan(picker.SelectedPath))now.Text="No playable OGG tracks found.";else LoadQueue();
            }
        });
    }
    protected override void Dispose(bool disposing){if(disposing){if(output!=null)Stop();clock.Dispose();}base.Dispose(disposing);}
}
