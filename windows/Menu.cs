using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

static class Ui {
    sealed class ThemedPanel:Panel {
        public MenuTheme Theme;
    }
    internal static readonly Color Surface=Color.FromArgb(16,20,28),Blue=Color.FromArgb(52,126,242),Muted=Color.FromArgb(160,181,209);
    public static void Round(Control control,int radius,Color border){
        GraphicsPath Outline(){
            int d=radius*2,w=control.Width-1,h=control.Height-1;
            var path=new GraphicsPath();
            path.AddArc(0,0,d,d,180,90);path.AddArc(w-d,0,d,d,270,90);
            path.AddArc(w-d,h-d,d,d,0,90);path.AddArc(0,h-d,d,d,90,90);
            path.CloseFigure();return path;
        }
        void Shape(){
            using(var path=Outline()){
                var old=control.Region;control.Region=new Region(path);old?.Dispose();
            }
        }
        Shape();control.SizeChanged+=(s,e)=>Shape();
        control.Paint+=(s,e)=>{
            e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            using(var path=Outline())
            using(var pen=new Pen(border))e.Graphics.DrawPath(pen,path);
        };
    }
    public static Font Font(int size)=>new Font("Segoe UI",size,FontStyle.Bold,GraphicsUnit.Pixel);
    public static Label Text(Control parent,string text,int x,int y,int w,int h,int size=14,bool center=false){
        var label=new Label{Text=text,Font=Font(size),ForeColor=Color.White,BackColor=Color.Transparent,
            AutoEllipsis=true,TextAlign=center?ContentAlignment.MiddleCenter:ContentAlignment.MiddleLeft};
        label.SetBounds(x,y,w,h);parent.Controls.Add(label);return label;
    }
    public static void StyleButton(Button b,MenuTheme colors,bool primary=false){
        b.BackColor=primary?colors.Selected:colors.Button;
        b.ForeColor=primary?colors.Light:Color.White;
        b.FlatAppearance.BorderColor=primary?colors.Accent:colors.Line;
        b.FlatAppearance.MouseOverBackColor=colors.Hover;
        b.FlatAppearance.MouseDownBackColor=colors.Hover;
    }
    public static Button Button(Control parent,string text,int x,int y,int w,int h,Action click,bool primary=false){
        var b=new Button{Text=text,UseMnemonic=false,Font=Font(13),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,TabStop=false,
            BackColor=primary?Blue:Color.FromArgb(20,24,32),ForeColor=Color.White};
        b.FlatAppearance.BorderColor=primary?Color.FromArgb(117,173,255):Color.FromArgb(48,61,81);
        b.FlatAppearance.MouseOverBackColor=Color.FromArgb(36,94,176);
        if(parent is ThemedPanel panel && panel.Theme!=null)StyleButton(b,panel.Theme,primary);
        b.SetBounds(x,y,w,h);
        if(parent is TexturePacks || (parent.Width==464 && h>30) || (parent.Width==350 && h==48) || (parent is Launcher)){
            b.FlatAppearance.BorderSize=0;
            if(!primary && parent.Width!=350)b.BackColor=Color.FromArgb(27,37,52);
            Round(b,9,b.FlatAppearance.BorderColor);
        }
        b.Click+=(s,e)=>click();parent.Controls.Add(b);return b;
    }
    public static Panel Panel(Control parent,int x,int y,int w,int h,MenuTheme colors=null){
        var p=new ThemedPanel{Theme=colors,BackColor=colors?.Surface??Surface};p.SetBounds(x,y,w,h);parent.Controls.Add(p);
        Round(p,w>=350?14:6,colors?.Border??Color.FromArgb(54,84,128));
        return p;
    }
    public static Bitmap Art(string name){
        using(var stream=typeof(Ui).Assembly.GetManifestResourceStream(name))
        using(var image=Image.FromStream(stream))return new Bitmap(image);
    }
    public static void Logo(Control parent,int x,int y,int size){
        var image=Art("watermark");
        if(parent is ThemedPanel panel && panel.Theme!=null){
            // Keep the two tones of the moon and star, including the antialiased edges.
            var small=new Bitmap(image,size,size);
            image.Dispose();image=small;
            for(int row=0;row<size;row++)for(int column=0;column<size;column++){
                var pixel=image.GetPixel(column,row);
                if(pixel.A!=0)image.SetPixel(column,row,Color.FromArgb(pixel.A,pixel.R<122?panel.Theme.Accent:panel.Theme.Light));
            }
        }
        var mark=new PictureBox{Image=image,BackColor=Color.Transparent,SizeMode=PictureBoxSizeMode.Zoom};
        mark.SetBounds(x,y,size,size);mark.Disposed+=(s,e)=>image.Dispose();parent.Controls.Add(mark);
    }
    public static void Clear(Control parent){
        while(parent.Controls.Count>0)parent.Controls[0].Dispose();
    }
}

partial class Launcher {
    readonly Button[] switches=new Button[Hud.Order.Length];
    readonly Form gameMenu=new Form{FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,
        ShowInTaskbar=false,TopMost=true,KeyPreview=true,BackColor=Color.Magenta,TransparencyKey=Color.Magenta};
    bool attached,closingKey;
    string page;
    Button attach,launch;
    Button launcherStyle;
    Button StylePicker(Control parent,int x,int y){
        Button picker=null;
        void Refresh(Button b){
            b.Text=Hud.Crosshairs[hud.CrosshairStyle].name+"  › ";
            b.Invalidate();
        }
        picker=Ui.Button(parent,"",x,y,100,30,()=>{
            hud.CrosshairStyle=(hud.CrosshairStyle+1)%Hud.Crosshairs.Length;
            Refresh(picker);Refresh(launcherStyle);Save();hud.Invalidate();
        });
        picker.TextAlign=ContentAlignment.MiddleRight;
        picker.Paint+=(s,e)=>hud.DrawCrosshair(e.Graphics,new Rectangle(4,3,24,24),true);
        Refresh(picker);
        return picker;
    }
    void Toggle(int i){
        var tile=hud.Tiles[i];tile.Enabled=!tile.Enabled;
        if(!hud.NeedsFps)hud.Meter.Dispose();
        switches[i].Invalidate();Save();
        if(i==6){
            visuals.CustomCrosshair=tile.Enabled;
            if(testProfile)return;
            try{
                var packs=BedrockPacks.Locate();
                if(packs==null || !packs.Active(Capes.Id) || !packs.RefreshVisuals(Capes.Build(folder,cape,visuals)))
                    status.Text="Crosshair saved for the next game launch.";
                else if(BedrockPacks.Running())status.Text="Rejoin if Bedrock’s crosshair hasn't changed.";
            }catch(Exception){status.Text="Crosshair saved for the next game launch.";}
        }
    }
    void SetAttached(bool on){
        attached=on;
        attach.Text=on?"Stop HUD":"Attach HUD";
        if(on)status.Text="HUD ready • Join a world to see your modules";
        else{
            hud.ResetSession();music?.Stop();status.Text="HUD stopped";
        }
        last=IntPtr.Zero;focusedGame=false;since=0;
    }
    void InitMenu(){
        gameMenu.FormClosing+=(s,e)=>{
            if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Resume();}
        };
        gameMenu.KeyDown+=(s,e)=>{
            if(e.KeyCode==Keys.K){e.SuppressKeyPress=true;closingKey=true;}
            else if(e.KeyCode==Keys.Escape){
                e.SuppressKeyPress=true;
                if(page=="prank")Resume();else if(page=="visuals" && menu)Modules(0);else if(page=="home" || !menu)Resume();else Home();
            }
            else if(music!=null && music.HandleArrow(e.KeyCode,new Message()))e.SuppressKeyPress=true;
        };
        gameMenu.KeyUp+=(s,e)=>{if(e.KeyCode==Keys.K && closingKey)Resume();};
        hud.Finish=close=>{
            hud.EndEdit();Save();
            if(close)Resume();else Home();
        };
    }
    void Page(string name,int width,int height){
        page=name;closingKey=false;
        gameMenu.Hide();Ui.Clear(gameMenu);
        var screen=menu?Screen.FromHandle(game).Bounds:Screen.FromControl(this).WorkingArea;
        gameMenu.ClientSize=new Size(width,height);
        gameMenu.Location=new Point(screen.Left+(screen.Width-width)/2-(name=="home"?62:0),screen.Top+(screen.Height-height)/2);
    }
    void Present(){
        gameMenu.Show();gameMenu.Activate();
        if(Environment.OSVersion.Platform==PlatformID.Win32NT)Native.SetForegroundWindow(gameMenu.Handle);
    }
    void Home(){
        if(!menu){Resume();return;}
        Page("home",474,410);
        ThemePicker(124,354,Home);
        var p=Ui.Panel(gameMenu,124,0,350,344,menuTheme);
        p.Paint+=(s,e)=>Decor.Sky(e.Graphics,menuTheme.Accent);
        Ui.Logo(p,158,21,34);
        Ui.Text(p,"Celestial Menu",0,58,350,38,23,true);
        Decor.Navigation(Ui.Button(p,"Modules",26,111,298,48,()=>Modules(0)),menuTheme);
        Decor.Navigation(Ui.Button(p,"Layout",26,169,298,48,()=>Edit(-1)),menuTheme);
        Decor.Navigation(Ui.Button(p,"Cosmetics",26,227,298,48,Wardrobe),menuTheme);
        Ui.Text(p,"K or Esc to close",0,300,350,26,12,true).ForeColor=menuTheme.Muted;
        var note=Ui.Button(gameMenu,"♫",0,112,104,120,OpenMusic);
        note.FlatAppearance.BorderSize=0;note.BackColor=note.FlatAppearance.MouseOverBackColor=Color.Magenta;
        note.ForeColor=menuTheme.Light;note.Font=Ui.Font(64);note.TextAlign=ContentAlignment.TopCenter;
        var title=Ui.Text(note,"Music",0,86,104,28,17,true);
        title.Click+=(s,e)=>OpenMusic();
        note.MouseEnter+=(s,e)=>note.ForeColor=menuTheme.Accent;
        note.MouseLeave+=(s,e)=>note.ForeColor=menuTheme.Light;
        Present();
    }
    void Edit(int index){
        gameMenu.Hide();
        hud.Edit(Screen.FromHandle(game).Bounds,index);
    }
    void OpenMusic(){
        if(music==null || music.IsDisposed){
            music=new Music(folder);
            music.CloseMenu=Resume;
            music.VisibleChanged+=(s,e)=>{if(!music.Visible && menu && page=="music" && !IsDisposed)Home();};
        }
        page="music";
        gameMenu.Hide();
        music.OpenLibrary(Screen.FromHandle(game).Bounds);
    }
    void HackPrompt(Action cancel){
        Page("hackPrompt",440,208);
        var panel=Ui.Panel(gameMenu,0,0,440,208,menuTheme);
        Ui.Text(panel,"Hack Mode",20,12,400,38,21,true);
        Ui.Text(panel,"This enables the hack modules section,\nAre you sure you want to continue",16,52,408,64,16,true);
        Ui.Button(panel,"No do not continue",20,138,194,46,cancel);
        Ui.Button(panel,"yes continue",226,138,194,46,Prank);
        Present();
    }
    void Prank(){
        Page("prank",440,244);
        var panel=Ui.Panel(gameMenu,0,0,440,244,menuTheme);
        Ui.Text(panel,"Bro Really Thought",0,12,440,56,32,true);
        var faces=Ui.Text(panel,"🤣  🤣  🤣",0,88,440,64,46,true);
        var emoji=new Font("Segoe UI Emoji",46,FontStyle.Regular,GraphicsUnit.Pixel);
        faces.Font=emoji;
        Ui.Button(panel,"Dismiss",130,176,180,44,()=>{Resume();bool server=BedrockPacks.ServerSession(gamePid,out bool lower);hud.ShowPrankLine(server,lower);});
        var timer=new Timer{Interval=16};
        var clock=System.Diagnostics.Stopwatch.StartNew();
        panel.Disposed+=(s,e)=>{timer.Dispose();emoji.Dispose();};
        panel.VisibleChanged+=(s,e)=>{if(!panel.Visible)timer.Stop();};
        timer.Tick+=(s,e)=>{
            double t=clock.Elapsed.TotalSeconds;
            faces.Top=78+(int)Math.Round(10*Math.Cos(2*Math.PI*t));
        };
        Present();
        timer.Start();
    }
    void Modules(int category)=>ModulePage(category,0);
    void ModulePage(int category,int first){
        Page("modules",498,410);
        ThemePicker(74,354,()=>ModulePage(category,first));
        var groups=new[]{"HUD modules","Performance","Input","Session"};
        int[] categories={2,2,2,3,1,3,2,3,1,2,2,1};
        var left=Ui.Panel(gameMenu,0,0,224,344,menuTheme);
        Ui.Logo(left,16,13,23);
        Ui.Text(left,"CELESTIAL",47,0,170,48);
        for(int j=0;j<4;j++){
            int filter=j;
            Ui.Button(left,groups[j],1,48+j*42,222,42,()=>Modules(filter),category==j);
        }
        Ui.Button(left,"Edit layout",1,216,118,42,()=>Edit(-1));
        Ui.Button(left,"Reset all",119,216,104,42,()=>{foreach(var t in hud.Tiles)t.Reset();Save();});
        Ui.Button(left,"Visuals  /  Camera",1,258,222,42,()=>VisualMenu(0));
        Ui.Button(left,"Back",1,300,92,42,Home);
        Ui.Button(left,"Hack Mode",93,300,130,42,()=>HackPrompt(()=>ModulePage(category,first)));
        var indices=Hud.Order.Where(i=>category==0 || category==categories[i]).Skip(first).Take(6).ToArray();
        var right=Ui.Panel(gameMenu,238,0,260,86+42*indices.Length,menuTheme);
        Ui.Text(right,groups[category],16,0,230,48);
        var count=Ui.Text(right,"",16,right.Height-38,category==0?126:236,38,12);
        if(category==0)Ui.Button(right,first==0?"Next  ›":"‹  Previous",146,right.Height-34,108,30,
            ()=>ModulePage(0,first==0?6:0),true);
        void RefreshCount(){count.Text=hud.Tiles.Count(t=>t.Enabled)+" of "+hud.Tiles.Length+" active"+(category==0?"":"     •     Auto-saved");}
        RefreshCount();count.ForeColor=menuTheme.Muted;
        int y=48;
        foreach(int i in indices){
            var tile=hud.Tiles[i];
            Button toggle=null;
            void Display(){
                toggle.ForeColor=tile.Enabled?menuTheme.Light:Color.LightGray;
                toggle.BackColor=tile.Enabled?menuTheme.Selected:menuTheme.Button;
                toggle.Text="   "+(tile.Enabled?"●   ":"○   ")+tile.Title;
            }
            if(i==6)StylePicker(right,116,y+6);
            toggle=Ui.Button(right,"",1,y,i==6?115:215,42,()=>{Toggle(i);Display();RefreshCount();});
            toggle.TextAlign=ContentAlignment.MiddleLeft;Display();
            Ui.Button(right,"⋮",216,y,43,42,()=>Edit(i));y+=42;
        }
        Present();
    }
}
