using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Reflection;

static class Native {
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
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

partial class Hud:Form {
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
        if(disposing){gridFont.Dispose();Marshal.FreeCoTaskMem(gridData);gridData=IntPtr.Zero;chatShade.Dispose();menuLogo.Dispose();gameLogo.Dispose();}
        base.Dispose(disposing);
    }
    public Action<bool> Finish;
    public MenuTheme Theme=MenuTheme.All[0];
    readonly Queue<long> left=new Queue<long>(),right=new Queue<long>();
    bool l,r;
    readonly Keys[] codes={Keys.W,Keys.A,Keys.S,Keys.D,Keys.Space};
    readonly bool[] held=new bool[5];
    int peak,drag=-1;
    Point delta;
    readonly Stopwatch clock=new Stopwatch();
    public Hud(){
        FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; TopMost=true;
        StartPosition=FormStartPosition.Manual; DoubleBuffered=true;
        BackColor=TransparencyKey=Color.Magenta;
        VisibleChanged+=(s,e)=>{if(!Visible && !chatShade.IsDisposed)chatShade.Hide();};
        InitTools();
        MouseDown+=(s,e)=>{
            if(!Editing)return;
            drag=Hit(e.Location);
            if(drag>=0) {SelectTile(drag);var b=Tiles[drag].Box(Size);delta=new Point(e.X-b.X,e.Y-b.Y);}
        };
        MouseMove+=(s,e)=>{
            if(drag<0 || !Editing)return;
            Tiles[drag].Move(new Point(e.X-delta.X,e.Y-delta.Y),Size);Invalidate();
        };
        MouseUp+=(s,e)=>drag=-1;
        MouseWheel+=(s,e)=>{
            int i=Hit(e.Location); if(i<0 || !Editing)return;
            Tiles[i].Zoom(10*Math.Sign(e.Delta));SelectTile(i);
        };
    }
    int Hit(Point pt){
        if(Tiles[selected].Box(Size).Contains(pt))return selected;
        for(int i=Tiles.Length-1;i>=0;i--)if(Tiles[i].Box(Size).Contains(pt))return i;
        return -1;
    }
    protected override bool ShowWithoutActivation=>!Editing;
    protected override CreateParams CreateParams {
        get {var cp=base.CreateParams;if(!Editing)cp.ExStyle|=0x08080020;return cp;}
    }
    public void Edit(Rectangle area,int index=-1) {
        Hide();Editing=true;BackColor=Theme.Button;ApplyToolColors();RecreateHandle();
        ram=ReadRam();
        Bounds=area;SelectTile(index<0?selected:index);PlaceTools();toolbar.Visible=true;Show();Activate();Invalidate();
    }
    public void EndEdit(){
        Hide();toolbar.Visible=false;Editing=false;drag=-1;BackColor=TransparencyKey;RecreateHandle();
    }
    public void Pause(){
        Hide();left.Clear();right.Clear();l=r=false;ClearGraphs();
    }
    public void ShowMenuLogo(Rectangle area,bool compact){
        if(menuOnly && Visible && Bounds==area && compactLogo==compact)return;
        compactLogo=compact;
        menuOnly=true;
        left.Clear();right.Clear();l=r=false;ClearGraphs();
        Bounds=area;
        if(!Visible)Show();
        Invalidate();
    }
    public void Sample(Rectangle area) {
        menuOnly=false;
        for(int i=0;i<held.Length;i++)held[i]=Native.Down(codes[i]);
        if(!clock.IsRunning)clock.Start();
        long now=clock.ElapsedMilliseconds;
        bool a=Native.Down(Keys.LButton),b=Native.Down(Keys.RButton);
        if(a&&!l)left.Enqueue(now);
        if(b&&!r)right.Enqueue(now);
        l=a;r=b;
        foreach(var q in new[]{left,right})while(q.Count>0 && now-q.Peek()>=1000)q.Dequeue();
        peak=Math.Max(peak,left.Count);
        SampleWidgets(now);
        if(Bounds!=area)Bounds=area;
        if(!Visible)Show();
        Invalidate();
    }
    readonly Stopwatch prankLine=new Stopwatch();
    readonly Random prankRandom=new Random();
    const int ReplyDelay=1500, ReplyInterval=200;
    readonly string[] replies={
                "lol self report", "Reported!!!1", "bro WHAT", "caught in 4K", "nice confession",
                "LMAOOO", "did he just", "in public chat???", "no way", "clip that",
                "LOL", "wrong chat bro", "screenshotted", "why would u type that", "actually wild",
                "gg", "wait what happened", "scroll up", "I wike twurles", "timmy???",
                "same timmy", "back to the game pls", "im crying", "who gave him a keyboard", "bro hit send",
                "HAHA", "chat is moving so fast", "turtles are cool tho", "what a lobby", "anyway gg"};
    bool serverReplies,lowerChat;
    readonly System.Drawing.Text.PrivateFontCollection gridFont=new System.Drawing.Text.PrivateFontCollection();
    IntPtr gridData;
    Font ChatFont(int pixels){
        if(!lowerChat)return new Font("Consolas",pixels,FontStyle.Regular,GraphicsUnit.Pixel);
        if(gridData==IntPtr.Zero){
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("chat-grid.ttf"))
            using(var reader=new BinaryReader(stream)){
                var bytes=reader.ReadBytes((int)stream.Length);
                gridData=Marshal.AllocCoTaskMem(bytes.Length);
                Marshal.Copy(bytes,0,gridData,bytes.Length);
                gridFont.AddMemoryFont(gridData,bytes.Length);
            }
        }
        using(var family=gridFont.Families[0])return new Font(family,pixels,FontStyle.Regular,GraphicsUnit.Pixel);
    }
    int ChatDuration=>(serverReplies?ReplyDelay+(replies.Length-1)*ReplyInterval:0)+2400+400;
    string[] prankPlayers;
    public void ShowPrankLine(bool server,bool lower){
        lowerChat=server && lower;
        serverReplies=server;
        var pool=new List<string>{
                "VoidToast", "BirchBandit", "PearlPuff", "BedBug", "SneakySpud",
                "FrostByte", "MossFox", "BlockYak", "SkyPickle", "CreeperFan",
                "MoonMoth", "AquaDuck", "DirtHut", "RedPanda", "TinySlime",
                "CoralCat", "EchoBat", "LimeLlama", "QuartzKid", "StarWolf",
                "BlueAxolotl", "AshBee", "LeafHopper", "GoldGoat", "CloudCub",
                "EnderOwl", "StoneSeal", "SnowNoodle", "InkSquid", "BrickBunny"};
        prankPlayers=new string[server?replies.Length+1:1];
        prankPlayers[0]="lightwave076483";
        for(int i=1;i<prankPlayers.Length;i++){
            if(i==19){prankPlayers[i]="LittleTimmy36678";continue;}
            int pick=prankRandom.Next(pool.Count);
            prankPlayers[i]=pool[pick]+prankRandom.Next(100);
            pool.RemoveAt(pick);
        }
        prankLine.Restart();Invalidate();
    }
    // The HUD uses a color key. A separate click-through window lets only
    // the chat background blend with the game, leaving the text opaque.
    sealed class ChatShade:Form {
        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
        public ChatShade(){
            FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
            StartPosition=FormStartPosition.Manual;BackColor=Color.Black;Opacity=0.7;
        }
        protected override bool ShowWithoutActivation=>true;
        protected override CreateParams CreateParams {
            get{var cp=base.CreateParams;cp.ExStyle|=0x08080020;return cp;}
        }
        public void Behind(Form hud,Rectangle rect){
            if(Visible && Bounds==rect)return;
            Bounds=rect;
            if(!Visible)Show();
            SetWindowPos(Handle,hud.Handle,0,0,0,0,0x0013); // No move, resize or activation.
        }
    }
    readonly ChatShade chatShade=new ChatShade();
    static readonly int[] DemigodRows={1,2,10,18,29,30};
    void DrawMineville(Graphics g,Rectangle box,int pixels,int row,int shown,int intensity,Font font){
        using(var badgeFont=new Font(font.FontFamily,(float)Math.Round(pixels*.8),GraphicsUnit.Pixel))
        using(var format=StringFormat.GenericTypographic){
            format.FormatFlags|=StringFormatFlags.MeasureTrailingSpaces;
            g.SetClip(box);
            int depth=Math.Max(1,(int)Math.Round(pixels*.1));
            float left=box.Left+8,right=box.Right-8-depth,bottom=box.Bottom-4;
            Color Fade(int r,int green,int b)=>Color.FromArgb(r*intensity/255,green*intensity/255,b*intensity/255);
            void Print(string text,Font face,float x,float y,Color ink){
                using(var shade=new SolidBrush(Color.FromArgb(ink.R/4,ink.G/4,ink.B/4)))
                using(var brush=new SolidBrush(ink)){
                    g.DrawString(text,face,shade,x+depth,y+depth,format);
                    g.DrawString(text,face,brush,x,y,format);
                }
            }
            float Measure(string text)=>g.MeasureString(text,font,PointF.Empty,format).Width;
            float gap=Measure(" ");
            for(int i=shown;i>=0 && bottom>box.Top;i--){
                int rank=Array.IndexOf(DemigodRows,i);
                bool gold=rank>=0 && rank%2==1;
                var tint=gold?Fade(255,181,41):Fade(255,80,85);
                float start=left+(rank<0?0:4*pixels);
                float x=start+Measure(prankPlayers[i])+gap;
                var words=(i==0?"I tried to hack":replies[i-1]).Split(' ');
                var runs=new List<(string text,float x,int line)>();
                int line=0;
                foreach(var word in words){
                    float width=Measure(word);
                    if(x+width>right){line++;x=left;}
                    runs.Add((word,x,line));
                    x+=width+gap;
                }
                bottom-=row*(line+1);
                if(rank>=0){
                    using(var fill=new SolidBrush(gold?Fade(255,181,41):Fade(236,48,70)))
                        g.FillRectangle(fill,left,bottom+pixels*.08f,pixels*3.7f,pixels*.86f);
                    Print("DEMIGOD",badgeFont,left+pixels*.15f,bottom+pixels*.09f,Fade(255,255,255));
                }
                Print(prankPlayers[i],font,start,bottom,tint);
                foreach(var run in runs)Print(run.text,font,run.x,bottom+row*run.line,Fade(255,255,255));
            }
        }
    }
    void DrawPrankLine(Graphics g,Rectangle box,int pixels,int row,int ms){
        const string message="I tried to hack";
        int intensity=Math.Min(255,(ChatDuration-ms)*255/400);
        var state=g.Save();
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
        using(var font=ChatFont(pixels))
        using(var ink=new SolidBrush(Color.FromArgb(intensity,intensity,intensity)))
        using(var shadow=new SolidBrush(Color.FromArgb(intensity/5,intensity/5,intensity/5)))
        using(var format=new StringFormat{LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap}){
            int shown=!serverReplies || ms<ReplyDelay?0:Math.Min(replies.Length,1+(ms-ReplyDelay)/ReplyInterval);
            if(lowerChat){
                DrawMineville(g,box,pixels,row,shown,intensity,font);
                g.Restore(state);
                return;
            }
            int first=Math.Max(0,shown+1-Math.Max(1,(box.Height-8)/row));
            for(int i=first;i<=shown;i++){
                var text="<"+prankPlayers[i]+"> "+(i==0?message:replies[i-1]);
                var y=box.Y+4+row*(i-first);
                var bounds=new RectangleF(box.X+8,y,box.Width-16,row);
                var offset=bounds;offset.Offset(1,1);
                float width=g.MeasureString(text,font).Width;
                using(var fit=width>bounds.Width?new Font(font.FontFamily,font.Size*bounds.Width/width,FontStyle.Regular,GraphicsUnit.Pixel):null){
                    g.DrawString(text,fit??font,shadow,offset,format);
                    g.DrawString(text,fit??font,ink,bounds,format);
                }
            }
        }
        g.Restore(state);
    }
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;
        if(!Editing && menuOnly){
            chatShade.Hide();
            if(compactLogo)g.DrawImageUnscaled(gameLogo,Width-gameLogo.Width-16,16);
            else g.DrawImageUnscaled(menuLogo,22,22);
            return;
        }
        int ms=(int)prankLine.ElapsedMilliseconds;
        if(ms>=ChatDuration)prankLine.Reset();
        int chatWidth=Math.Min(Width,Math.Max(268,(int)Math.Ceiling(Width*0.4)));
        int pixels=Math.Max(12,Math.Min(28,Math.Min((Height+24)/48,(chatWidth-18)/20)));
        if(lowerChat)pixels=Math.Max(12,Math.Min(60,Math.Min((Height+13)/27,(chatWidth-20)/14)));
        int row=(int)Math.Ceiling(pixels*1.35);
        var chat=!Editing && prankLine.IsRunning
            ?new Rectangle(0,0,chatWidth,serverReplies?(Height+1)/2:row+8):Rectangle.Empty;
        if(lowerChat && !chat.IsEmpty){
            chat.Height=(int)Math.Ceiling(Height*0.30);
            chat.Y=Height-chat.Height-50*Math.Max(1,Math.Min(Width/320,Height/240));
        }
        for(int order=0;order<Tiles.Length;order++) {
            int i=!Editing?order:order==Tiles.Length-1?selected:order>=selected?order+1:order;
            var t=Tiles[i];if(!Editing&&!t.Enabled)continue;
            var box=t.Box(Size);
            if(chat.IntersectsWith(box))continue;
            if(i==5){
                var track=Playing?.Invoke() ?? (Editing?Track.For("sweden.ogg"):null);
                track?.Draw(g,box,Theme,SongProgress?.Invoke()??0);
                if(Editing)DrawFrame(g,i);
                continue;
            }
            using(var font=new Font("Segoe UI",Math.Max(7,9*t.Scale/100f),FontStyle.Bold))
            using(var pen=new Pen(Theme.Accent))
            using(var pressedPen=new Pen(Theme.Light))
            using(var fill=new SolidBrush(Theme.Surface))
            using(var active=new SolidBrush(Theme.Accent)){
                void Draw(string text,Rectangle rect,bool on=false){
                    rect.Inflate(-2,-2);
                    if(rect.Width<2||rect.Height<2)return;
                    g.FillRectangle(on?active:fill,rect);g.DrawRectangle(on?pressedPen:pen,rect);
                    TextRenderer.DrawText(g,text,font,rect,!t.Enabled?Theme.Muted:on?Theme.Surface:Theme.Light,
                        TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
                }
                if(i==0){
                    int w=box.Width/3,h=box.Height*39/101;
                    for(int j=0;j<5;j++)Draw(j==4?"──────":codes[j].ToString(),new Rectangle(
                        box.X+(j==0?1:j==4?0:j-1)*w,box.Y+(j==0?0:j==4?2:1)*h,j==4?box.Width:w,j==4?box.Height-2*h:h),
                        !Editing && held[j]);
                }else if(i==9){
                    int half=box.Width/2;
                    Draw("CTRL",new Rectangle(box.X,box.Y,half,box.Height),!Editing && ctrl);
                    Draw("SHIFT",new Rectangle(box.X+half,box.Y,half,box.Height),!Editing && shift);
                }else if(i==1){
                    int half=box.Width/2;
                    Draw($"L   {left.Count} CPS",new Rectangle(box.X,box.Y,half,box.Height),!Editing && l);
                    Draw($"R   {right.Count} CPS",new Rectangle(box.X+half,box.Y,half,box.Height),!Editing && r);
                }else if(i==6)DrawCrosshair(g,box);
                else if(i==7)Draw("LOCAL    "+DateTime.Now.ToString("HH:mm:ss"),box);
                else if(i==8){
                    Draw("SYSTEM RAM    "+(ram<0?"—":ram+"%"),box);
                    var bar=new Rectangle(box.X+box.Width*10/172,box.Y+box.Height*27/34,box.Width*152/172,Math.Max(1,box.Height*2/34));
                    using(var line=new SolidBrush(Theme.Line))g.FillRectangle(line,bar);
                    bar.Width=bar.Width*Math.Max(0,ram)/100;
                    g.FillRectangle(active,bar);
                }else if(i==10 || i==11){
                    Draw("",box);
                    DrawGraph(g,box,font,i==10?"LEFT CPS":"FPS",i==10?left.Count:Meter.Reading,i==10?cpsHistory:fpsHistory);
                }else Draw(i==2?$"PEAK    {peak} CPS":i==4?Meter.Label:
                    $"SESSION    {(int)clock.Elapsed.TotalMinutes}:{clock.Elapsed.Seconds:00}",box);
            }
            if(Editing)DrawFrame(g,i);
        }
        if(!chat.IsEmpty && Visible){
            if(lowerChat)chatShade.Hide();
            else chatShade.Behind(this,RectangleToScreen(chat));
            DrawPrankLine(g,chat,pixels,row,ms);
        }else if(chatShade.Visible)chatShade.Hide();
        if(!Editing)g.DrawImageUnscaled(gameLogo,Width-gameLogo.Width-16,16);
    }
}
partial class Launcher:Form {
    readonly Hud hud=new Hud();
    readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CelestialClient");
    readonly Timer timer=new Timer{Interval=16};
    readonly Label status=new Label();
    readonly Color blue=Color.FromArgb(56,123,235);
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
    string Config=>Path.Combine(folder,"layout.txt");
    void Save(){
        try{
            Directory.CreateDirectory(folder);
            // Reserve the legacy HUD color slot so saved tile positions keep their indices.
            var lines=new List<string>{"0"};
            foreach(var t in hud.Tiles) lines.Add(t.ToString());
            lines.Add(Hud.Crosshairs[hud.CrosshairStyle].name);
            lines.Add(menuTheme.Name);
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
    void Resume(){
        bool returnToGame=menu;
        menu=false;closingKey=false;k=true;
        gameMenu.Hide();music?.Hide();
        if(returnToGame && game!=IntPtr.Zero)Native.SetForegroundWindow(game);
        else Activate();
    }
    Music music;
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(menu && music!=null && !music.IsDisposed && music.HandleArrow(key,msg))return true;
        return base.ProcessCmdKey(ref msg,key);
    }
    readonly bool testProfile;
    public Launcher(string testFolder=null){
        testProfile=testFolder!=null;
        if(testFolder!=null)folder=testFolder;
        Text="Celestial Client";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;BackColor=Color.FromArgb(13,16,22);
        Font=new Font("Segoe UI",10,FontStyle.Bold);KeyPreview=true;
        try{
            if(File.Exists(Config)){
                var lines=File.ReadAllLines(Config);
                for(int i=0;i<hud.Tiles.Length && i+1<lines.Length;i++)hud.Tiles[i].Load(lines[i+1]);
                if(lines.Length==hud.Tiles.Length+3)
                    hud.CrosshairStyle=Math.Max(0,Array.FindIndex(Hud.Crosshairs,s=>s.name==lines[lines.Length-2]));
                // Older layouts have fewer tile rows, with the theme still on the last line.
                if(lines.Length>1)
                    hud.Theme=Array.Find(MenuTheme.All,t=>t.Name==lines[lines.Length-1])??MenuTheme.All[0];
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        BuildLauncher();
        bool prevDown=true,nextDown=true,upHeld=true,downHeld=true;
        var update=Caption("Checking for updates…",578,9);
        update.ForeColor=Color.LightSteelBlue;update.Font=status.Font;update.Width=360;update.AutoEllipsis=true;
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
        updates=Ui.Button(this,"Updates",396,571,96,34,()=>{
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
        checks.Tick+=(s,e)=>CheckUpdates();
        if(testFolder==null)Shown+=(s,e)=>{checks.Start();CheckUpdates();};
        FormClosed+=(s,e)=>checks.Dispose();
        KeyDown+=(s,e)=>{
            if(e.Control && e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Launch();}
            if(e.Control && e.KeyCode==Keys.Q)Close();
        };
        bool playing=false,worldPanel=false;
        long panelUntil=-1;
        timer.Tick+=(s,e)=>{
            if(!attached)return;
            if(game!=IntPtr.Zero && !Native.IsWindow(game)){
                game=IntPtr.Zero;
                if(hud.Editing){hud.EndEdit();Save();}
                if(menu)Resume();
                playing=worldPanel=false;hud.ResetSession();music?.Stop();
            }
            if(hud.Editing)return;
            var h=Native.GetForegroundWindow();
            if(h!=last){
                last=h;focusedGame=h!=IntPtr.Zero && Native.IsGame(h);since=0;
                if(focusedGame){
                    if(game!=h)worldPanel=false;
                    if(menu){menu=false;gameMenu.Hide();music?.Hide();}
                    game=h;SelectGame(h);RememberGame();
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
                k=menu;return;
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
                hud.Pause();menu=true;Home();return;
            }
            if(hud.NeedsFps && gamePid>0)hud.Meter.Start(gamePid,folder);
            hud.Sample(new Rectangle(pt,rect.Size));
        };
        FormClosed+=(s,e)=>{menu=false;timer.Dispose();gameMenu.Dispose();music?.Dispose();hud.Meter.Dispose();hud.Dispose();};
        timer.Start();
    }
}
