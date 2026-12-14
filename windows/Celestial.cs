using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Reflection;

static class Native {
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out Rectangle rect);
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref Point pt);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [StructLayout(LayoutKind.Sequential)]
    struct CursorInfo { public int size, flags; public IntPtr cursor; public Point point; }
    [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CursorInfo info);
    public static bool Captured() {
        var c=new CursorInfo { size=Marshal.SizeOf(typeof(CursorInfo)) };
        return GetCursorInfo(ref c) && (c.flags & 1)==0;
    }
    public static bool Down(Keys k) => GetAsyncKeyState((int)k)<0;
    public static bool IsGame(IntPtr h) {
        GetWindowThreadProcessId(h,out int pid);
        try {
            using(var p=Process.GetProcessById(pid)) {
                string name=p.ProcessName.ToLowerInvariant();
                return name=="minecraft.windows" || name=="minecraft.windows.gdk" ||
                    (name=="applicationframehost" && p.MainWindowHandle==h && p.MainWindowTitle=="Minecraft");
            }
        } catch(ArgumentException) {return false;} catch(InvalidOperationException) {return false;}
          catch(System.ComponentModel.Win32Exception) {return false;}
    }
}

class Hud:Form {
    public Tile[] Tiles={new Tile("Keystrokes",65),new Tile("Left & right CPS",225),
        new Tile("Peak left CPS",290),new Tile("Session timer",355),new Tile("FPS display",420),
        new Tile("Now Playing",975){X=985}};
    public Func<Track> Playing;
    public Func<float> SongProgress;
    public readonly FpsMeter Meter=new FpsMeter();
    public bool Editing;
    bool menuOnly, compactLogo;
    readonly Bitmap menuLogo=Logo(84),gameLogo=Logo(36);
    static Bitmap Logo(int size){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("watermark"))
        using(var image=Image.FromStream(stream)){
            var logo=new Bitmap(image,size,size);
            // WinForms uses a color key, so avoid blending edge pixels with magenta.
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                var c=logo.GetPixel(x,y);
                logo.SetPixel(x,y,c.A<128?Color.Transparent:Color.FromArgb(c.R,c.G,c.B));
            }
            return logo;
        }
    }
    protected override void Dispose(bool disposing){
        if(disposing){menuLogo.Dispose();gameLogo.Dispose();}
        base.Dispose(disposing);
    }
    public Action Finish;
    public Color Accent=Color.FromArgb(57,126,245);
    readonly Queue<long> left=new Queue<long>(),right=new Queue<long>();
    bool l,r;
    int peak,drag=-1;
    Point delta;
    readonly Stopwatch clock=new Stopwatch();
    public Hud(){
        FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; TopMost=true;
        StartPosition=FormStartPosition.Manual; DoubleBuffered=true;
        BackColor=TransparencyKey=Color.Magenta;
        KeyDown+=(s,e)=>{if(Editing && (e.KeyCode==Keys.Escape || e.KeyCode==Keys.K)) Finish();};
        MouseDown+=(s,e)=>{
            if(!Editing)return;
            if(e.Y<50 && Math.Abs(e.X-Width/2)<210){Finish();return;}
            drag=Hit(e.Location);
            if(drag>=0) {var b=Tiles[drag].Box(Size);delta=new Point(e.X-b.X,e.Y-b.Y);}
        };
        MouseMove+=(s,e)=>{
            if(drag<0 || !Editing)return;
            Tiles[drag].Move(new Point(e.X-delta.X,e.Y-delta.Y),Size);Invalidate();
        };
        MouseUp+=(s,e)=>drag=-1;
        MouseWheel+=(s,e)=>{
            int i=Hit(e.Location); if(i<0 || !Editing)return;
            var t=Tiles[i];t.Scale=Math.Max(50,Math.Min(200,t.Scale+10*Math.Sign(e.Delta)));Invalidate();
        };
    }
    int Hit(Point pt){
        for(int i=Tiles.Length-1;i>=0;i--)if(Tiles[i].Box(Size).Contains(pt))return i;
        return -1;
    }
    protected override bool ShowWithoutActivation=>!Editing;
    protected override CreateParams CreateParams {
        get {var cp=base.CreateParams;if(!Editing)cp.ExStyle|=0x08080020;return cp;}
    }
    public void Edit(Rectangle area) {
        Hide();Editing=true;BackColor=Color.FromArgb(19,25,35);RecreateHandle();
        Bounds=area;Show();Activate();Invalidate();
    }
    public void EndEdit(){
        Hide();Editing=false;drag=-1;BackColor=TransparencyKey;RecreateHandle();
    }
    public void Pause(){
        Hide();left.Clear();right.Clear();l=r=false;
    }
    public void ShowMenuLogo(Rectangle area,bool compact){
        if(menuOnly && Visible && Bounds==area && compactLogo==compact)return;
        compactLogo=compact;
        menuOnly=true;
        left.Clear();right.Clear();l=r=false;
        Bounds=area;
        if(!Visible)Show();
        Invalidate();
    }
    public void Sample(Rectangle area) {
        menuOnly=false;
        if(!clock.IsRunning)clock.Start();
        long now=clock.ElapsedMilliseconds;
        bool a=Native.Down(Keys.LButton),b=Native.Down(Keys.RButton);
        if(a&&!l)left.Enqueue(now);
        if(b&&!r)right.Enqueue(now);
        l=a;r=b;
        foreach(var q in new[]{left,right})while(q.Count>0 && now-q.Peek()>=1000)q.Dequeue();
        peak=Math.Max(peak,left.Count);
        if(Bounds!=area)Bounds=area;
        if(!Visible)Show();
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;
        if(!Editing && menuOnly){
            if(compactLogo)g.DrawImageUnscaled(gameLogo,Width-gameLogo.Width-16,16);
            else g.DrawImageUnscaled(menuLogo,22,22);
            return;
        }
        if(Editing)TextRenderer.DrawText(g,"Drag to move   •   Scroll to resize   •   Esc to save",Font,
            new Rectangle(0,0,Width,50),Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        for(int i=0;i<Tiles.Length;i++) {
            var t=Tiles[i];if(!Editing&&!t.Enabled)continue;
            var box=t.Box(Size);
            if(i==5){
                var track=Playing?.Invoke() ?? (Editing?Track.For("sweden.ogg"):null);
                track?.Draw(g,box,Accent,SongProgress?.Invoke()??0);
                continue;
            }
            using(var font=new Font("Segoe UI",Math.Max(7,9*t.Scale/100f),FontStyle.Bold))
            using(var pen=new Pen(Accent))
            using(var fill=new SolidBrush(Color.FromArgb(15,20,31)))
            using(var active=new SolidBrush(Accent)){
                void Draw(string text,Rectangle rect,bool on=false){
                    rect.Inflate(-2,-2);
                    if(rect.Width<2||rect.Height<2)return;
                    g.FillRectangle(on?active:fill,rect);g.DrawRectangle(pen,rect);
                    TextRenderer.DrawText(g,text,font,rect,t.Enabled?Color.White:Color.Gray,
                        TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
                }
                if(i==0){
                    int w=box.Width/3,h=box.Height/3;
                    var codes=new[]{Keys.W,Keys.A,Keys.S,Keys.D,Keys.Space};
                    for(int j=0;j<5;j++)Draw(codes[j].ToString(),new Rectangle(
                        box.X+(j==0?1:j==4?0:j-1)*w,box.Y+(j==0?0:j==4?2:1)*h,j==4?box.Width:w,h),
                        !Editing && Native.Down(codes[j]));
                } else Draw(i==1?$"{left.Count}   |   {right.Count} CPS":i==2?$"Peak   {peak} CPS":
                    i==4?Meter.Label:clock.Elapsed.ToString(@"hh\:mm\:ss"),box);
            }
        }
        if(!Editing)g.DrawImageUnscaled(gameLogo,Width-gameLogo.Width-16,16);
    }
}
class Launcher:Form {
    readonly Hud hud=new Hud();
    readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CelestialClient");
    readonly Timer timer=new Timer{Interval=16};
    readonly Label status=new Label();
    readonly Color blue=Color.FromArgb(56,123,235);
    readonly Color[] palette={Color.FromArgb(59,132,252),Color.FromArgb(43,181,203),Color.FromArgb(157,114,241)};
    int theme;
    IntPtr game,last;
    long since;
    bool k,menu,focusedGame;
    readonly Stopwatch watch=Stopwatch.StartNew();
    [STAThread] static void Main(){
        AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{
            var name=new AssemblyName(e.Name).Name;
            if(name!="NAudio" && name!="NVorbis")return null;
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using(var data=new MemoryStream()){stream.CopyTo(data);return Assembly.Load(data.ToArray());}
        };
        if(Updates.LaunchCached())return;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using(var single=new System.Threading.Mutex(true,"Local\\CelestialFriendLauncher",out bool first)){
            if(first)Application.Run(new Launcher());
            else MessageBox.Show("Celestial is already open. Look for its moon icon on the taskbar.");
        }
    }
    Label Caption(string text,int y,int size){
        var label=new Label{Text=text,Left=26,Top=y,Width=408,Height=size*2+8,
            Font=new Font("Segoe UI",size,FontStyle.Bold),ForeColor=Color.White};
        Controls.Add(label);return label;
    }
    Button Add(string text,int x,int y,int width,Action action,bool primary=false){
        var b=new Button{Text=text,Left=x,Top=y,Width=width,Height=40,
            ForeColor=Color.White,BackColor=primary?blue:Color.FromArgb(28,35,47),
            FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,TabStop=false};
        b.FlatAppearance.BorderColor=primary?blue:Color.FromArgb(52,73,104);
        b.FlatAppearance.MouseOverBackColor=blue;
        b.Click+=(s,e)=>action();Controls.Add(b);return b;
    }
    string Config=>Path.Combine(folder,"layout.txt");
    void Save(){
        try{
            Directory.CreateDirectory(folder);
            var lines=new List<string>{theme.ToString()};
            foreach(var t in hud.Tiles) lines.Add(t.ToString());
            File.WriteAllLines(Config,lines);
        }catch(Exception ex){status.Text="Could not save settings. "+ex.Message;}
    }
    void Open(string target){
        try{Process.Start(new ProcessStartInfo(target){UseShellExecute=true});}
        catch(System.ComponentModel.Win32Exception){status.Text="Install Minecraft for Windows from the Microsoft Store first.";}
    }
    int gamePid;
    void SelectGame(IntPtr h){
        Native.GetWindowThreadProcessId(h,out gamePid);
        try{
            using(var process=Process.GetProcessById(gamePid)){
                if(process.ProcessName.Equals("ApplicationFrameHost",StringComparison.OrdinalIgnoreCase)){
                    gamePid=0;
                    foreach(var gameProcess in Process.GetProcessesByName("Minecraft.Windows")){
                        using(gameProcess)gamePid=gameProcess.Id;
                    }
                }
            }
            if(gamePid!=0)using(var actual=Process.GetProcessById(gamePid))
                Capes.GamePath=Path.GetDirectoryName(actual.MainModule.FileName);
        }catch(Exception){ /* Some Windows installations restrict the game directory. */ }
    }
    void ImportCapes(){
        try{
            var file=Capes.Build(folder);
            if(file==null){
                using(var picker=new FolderBrowserDialog{Description="Launch Minecraft once first, or select its data or resource_packs folder.",ShowNewFolderButton=false}){
                    if(picker.ShowDialog()!=DialogResult.OK)return;
                    Capes.GamePath=picker.SelectedPath;
                    file=Capes.Build(folder);
                }
            }
            if(file==null){status.Text="No readable player definition found. Start Minecraft and try again.";return;}
            status.Text="Settings → Global Resources → activate Celestial Capes. Use its gear to choose Logo, Moon Banner or Happy Cat.";
            Open(file);
        }catch(Exception){status.Text="Could not read this Minecraft installation or create the cape pack.";}
    }
    void Badges(){
        try{
            Directory.CreateDirectory(folder);
            var file=Path.Combine(folder,"CelestialBadges.mcpack");
            using(var data=Assembly.GetExecutingAssembly().GetManifestResourceStream("badges"))
            using(var output=File.Create(file))data.CopyTo(output);
            status.Text="In Minecraft, activate Celestial Badges under Settings → Global Resources.";
            Open(file);
        }catch(Exception ex){status.Text=ex.Message;}
    }
    void Resume(){
        menu=false;WindowState=FormWindowState.Minimized;
        if(game!=IntPtr.Zero)Native.SetForegroundWindow(game);
    }
    Music music;
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(menu && music!=null && !music.IsDisposed && music.HandleArrow(key,msg))return true;
        return base.ProcessCmdKey(ref msg,key);
    }
    public Launcher(){
        Text="Celestial Client";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;ClientSize=new Size(570,641);BackColor=Color.FromArgb(13,16,22);
        Font=new Font("Segoe UI",10,FontStyle.Bold);KeyPreview=true;
        try{
            if(File.Exists(Config)){
                var lines=File.ReadAllLines(Config);
                if(lines.Length>0 && int.TryParse(lines[0],out int index) && index>=0 && index<palette.Length)theme=index;
                for(int i=0;i<hud.Tiles.Length && i+1<lines.Length;i++)hud.Tiles[i].Load(lines[i+1]);
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        hud.Accent=palette[theme];
        Caption("C E L E S T I A L     /     W I N D O W S",23,10).ForeColor=Color.LightSkyBlue;
        Caption("Minecraft Bedrock",53,23);
        var launch=Add("▶    Launch game",26,111,408,()=>{
            if(menu && Native.IsGame(game)){Resume();return;}
            menu=false;
            status.Text="Join a world, then press K to open Celestial.";
            Open("minecraft://");
        },true);
        int firstModule=Controls.Count;
        for(int i=0;i<hud.Tiles.Length;i++){
            var t=hud.Tiles[i];
            Func<string> title=()=>t.Title+(t.Enabled?"    ON":"    OFF");
            Button b=null;
            b=Add(title(),26+208*(i%2),207+48*(i/2),200,()=>{
                t.Enabled=!t.Enabled;if(t==hud.Tiles[4]&&!t.Enabled)hud.Meter.Dispose();b.Text=title();b.ForeColor=t.Enabled?Color.White:Color.Gray;Save();
            });
            if(!t.Enabled)b.ForeColor=Color.Gray;
        }
        Add("Custom capes",26,450,408,ImportCapes);
        Add("Edit layout",26,355,200,()=>{
            var area=Screen.FromControl(this).Bounds;
            if(menu && game!=IntPtr.Zero)area=Screen.FromHandle(game).Bounds;
            hud.Edit(area);
        });
        hud.Finish=()=>{hud.EndEdit();Save();Activate();};
        var colors=new[]{"Blue","Ice","Violet"};
        Button color=null;
        color=Add("HUD color   •   "+colors[theme],234,355,200,()=>{
            theme=(theme+1)%palette.Length;hud.Accent=palette[theme];color.Text="HUD color   •   "+colors[theme];Save();
        });
        Add("Import badge pack",26,404,200,Badges);
        Add("Reset layout",234,404,200,()=>{
            int[] ys={65,225,290,355,420,975};
            for(int i=0;i<ys.Length;i++){var t=hud.Tiles[i];t.X=16;t.Y=ys[i];t.Scale=100;}Save();
        });
        var moduleControls=new List<Control>();
        for(int i=firstModule;i<Controls.Count;i++)moduleControls.Add(Controls[i]);
        var packs=new TexturePacks(folder,Open){Visible=false};
        Controls.Add(packs);
        Button modulesTab=null,packsTab=null;
        void SelectTab(bool showPacks){
            foreach(var control in moduleControls)control.Visible=!showPacks;
            packs.Visible=showPacks;
            modulesTab.BackColor=showPacks?Color.FromArgb(28,35,47):blue;
            packsTab.BackColor=showPacks?blue:Color.FromArgb(28,35,47);
        }
        modulesTab=Add("HUD modules",26,159,200,()=>SelectTab(false),true);
        packsTab=Add("Texture Packs",234,159,200,()=>SelectTab(true));
        status.SetBounds(26,508,408,82);status.ForeColor=Color.LightSteelBlue;
        status.Font=new Font("Segoe UI",10);
        status.Text="Requires Minecraft for Windows. Keep Celestial open while playing. Press K in a world for modules and layout.";
        Controls.Add(status);
        var update=Caption("Checking for updates…",594,9);
        update.ForeColor=Color.LightSteelBlue;
        foreach(Control control in Controls)control.Left+=110;
        bool prevDown=true,nextDown=true,upHeld=true,downHeld=true;
        hud.Playing=()=>music?.Playing;
        hud.SongProgress=()=>music?.Progress??0;
        var musicButton=Add("Music",10,227,110,()=>{
            if(music==null || music.IsDisposed)music=new Music(folder);
            music.OpenLibrary(this);
        });
        musicButton.Height=118;
        musicButton.FlatAppearance.BorderSize=0;
        musicButton.BackColor=musicButton.FlatAppearance.MouseOverBackColor=
            musicButton.FlatAppearance.MouseDownBackColor=BackColor;
        musicButton.TextAlign=ContentAlignment.BottomCenter;
        musicButton.Font=new Font("Segoe UI",13,FontStyle.Bold);
        var note=new Label{Text="♫",Font=new Font("Segoe UI Symbol",45),Dock=DockStyle.Top,
            Height=84,TextAlign=ContentAlignment.MiddleCenter,ForeColor=Color.LightSteelBlue};
        musicButton.Controls.Add(note);
        note.Click+=(s,e)=>musicButton.PerformClick();
        note.MouseEnter+=(s,e)=>note.ForeColor=Color.DodgerBlue;
        note.MouseLeave+=(s,e)=>note.ForeColor=Color.LightSteelBlue;
        update.Width=306;
        update.AutoEllipsis=true;
        var checks=new Timer{Interval=60*60*1000};
        bool checking=false;
        Button updates=null;
        async void CheckUpdates(){
            if(checking || IsDisposed)return;
            checking=true;
            updates.Enabled=false;
            update.Text="Checking for updates…";
            var result=await Updates.Check();
            checking=false;
            if(IsDisposed)return;
            update.Text="v"+Release.Number+"   •   "+result;
            updates.Enabled=true;
            if(result.StartsWith("Update ready"))checks.Stop();
        }
        updates=Add("Updates",448,588,96,()=>{
            using(var dialog=new Form{Text="Automatic updates",ClientSize=new Size(490,202),
                BackColor=BackColor,ForeColor=ForeColor,StartPosition=FormStartPosition.CenterParent,
                FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,Font=Font}){
                var title=new Label{Text="Public GitHub repository or HTTPS release folder",ForeColor=Color.White,
                    Left=18,Top=14,Width=456,Height=25};
                var url=new TextBox{Text=Updates.Feed,Left=18,Top=44,Width=454,BackColor=Color.FromArgb(28,35,47),ForeColor=Color.White};
                var note=new Label{Text="Checks at launch and every hour. Signed updates take effect next time you open Celestial. Leave blank to turn off checks.",
                    Left=18,Top=80,Height=66,Width=454,ForeColor=Color.LightSteelBlue};
                var save=new Button{Text="Save and check",Left=300,Top=150,Width=172,Height=36,FlatStyle=FlatStyle.Flat,BackColor=blue,ForeColor=Color.White};
                save.Click+=(sender,args)=>{
                    try{Updates.Configure(url.Text);dialog.DialogResult=DialogResult.OK;}
                    catch(InvalidDataException ex){note.Text=ex.Message;}
                    catch(Exception){note.Text="Could not save the update source.";}
                };
                dialog.Controls.AddRange(new Control[]{title,url,note,save});
                dialog.AcceptButton=save;
                if(dialog.ShowDialog(this)==DialogResult.OK){checks.Start();CheckUpdates();}
            }
        });
        updates.Height=34;
        checks.Tick+=(s,e)=>CheckUpdates();
        Shown+=(s,e)=>{checks.Start();CheckUpdates();};
        FormClosed+=(s,e)=>checks.Dispose();
        KeyDown+=(s,e)=>{if(menu && !hud.Editing && (e.KeyCode==Keys.K||e.KeyCode==Keys.Escape)){
            e.SuppressKeyPress=true;if(!k || e.KeyCode==Keys.Escape)Resume();
        }};
        bool playing=false,worldPanel=false;
        long panelUntil=-1;
        timer.Tick+=(s,e)=>{
            launch.Text=menu?"Return to game":"▶    Launch game";
            if(hud.Editing)return;
            var h=Native.GetForegroundWindow();
            if(h!=last){
                last=h;focusedGame=h!=IntPtr.Zero && Native.IsGame(h);since=0;
                if(focusedGame){
                    if(game!=h)worldPanel=false;
                    game=h;menu=false;SelectGame(h);
                }
            }
            var pt=Point.Empty;
            Rectangle rect=Rectangle.Empty;
            bool hasArea=focusedGame && Native.GetClientRect(h,out rect) && Native.ClientToScreen(h,ref pt)
                && rect.Width>0 && rect.Height>0;
            if(hasArea && playing && (Native.Down(Keys.E) || Native.Down(Keys.T)
                || Native.Down(Keys.Enter) || Native.Down(Keys.OemQuestion) || Native.Down(Keys.Divide)))
                panelUntil=watch.ElapsedMilliseconds+600;
            if(!hasArea||!Native.Captured()){
                if(hasArea && playing)worldPanel=watch.ElapsedMilliseconds<=panelUntil;
                playing=false;panelUntil=-1;
                if(hasArea)hud.ShowMenuLogo(new Rectangle(pt,rect.Size),worldPanel);
                else hud.Pause();
                since=0;prevDown=nextDown=upHeld=downHeld=true;
                k=menu && h==Handle && Native.Down(Keys.K);return;
            }
            if(since==0)since=watch.ElapsedMilliseconds;
            bool pressed=Native.Down(Keys.K);
            bool open=pressed&&!k;k=pressed;
            bool prev=Native.Down(Keys.Left),next=Native.Down(Keys.Right);
            int step=prev==next?0:prev&&!prevDown?-1:next&&!nextDown?1:0;
            prevDown=prev;nextDown=next;
            bool up=Native.Down(Keys.Up),down=Native.Down(Keys.Down);
            int volumeStep=up==down?0:up&&!upHeld?1:down&&!downHeld?-1:0;
            upHeld=up;downHeld=down;
            if(watch.ElapsedMilliseconds-since<350)return;
            playing=true;worldPanel=false;
            if(!open && music!=null && !music.IsDisposed){
                if(step!=0)music.Skip(step);
                if(volumeStep!=0)music.AdjustVolume(volumeStep);
            }
            if(open){
                hud.Pause();menu=true;WindowState=FormWindowState.Normal;
                Activate();Native.SetForegroundWindow(Handle);return;
            }
            if(hud.Tiles[4].Enabled && gamePid>0)hud.Meter.Start(gamePid,folder);
            hud.Sample(new Rectangle(pt,rect.Size));
        };
        FormClosed+=(s,e)=>{timer.Dispose();music?.Dispose();hud.Meter.Dispose();hud.Dispose();};
        timer.Start();
    }
}
