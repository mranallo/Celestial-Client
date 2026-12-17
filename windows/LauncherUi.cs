using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Launcher {
    void BuildLauncher(){
        ClientSize=new Size(520,624);
        Ui.Logo(this,28,22,33);
        Ui.Text(this,"Celestial Client",74,22,174,34,19);
        visuals=new Visuals(folder){CustomCrosshair=hud.Tiles[6].Enabled};
        Ui.Button(this,"Visuals",264,22,88,34,()=>VisualMenu(0));
        Ui.Button(this,"Cosmetics",360,22,132,34,Wardrobe);
        var banner=Ui.Panel(this,28,76,464,155);
        var art=Ui.Art("banner");banner.BackgroundImage=art;
        banner.Disposed+=(s,e)=>art.Dispose();
        Ui.Text(banner,"P V P    /    L A U N C H E R",26,16,255,24,12).ForeColor=Color.FromArgb(129,180,255);
        Ui.Text(banner,"Minecraft Bedrock",25,39,345,42,28);
        launch=Ui.Button(banner,"▶   Launch game",26,93,145,42,Launch,true);
        attach=Ui.Button(banner,"Attach HUD",182,93,120,42,()=>SetAttached(!attached));
        var library=Ui.Panel(this,28,251,464,290);
        library.BackColor=Color.FromArgb(18,22,30);
        var rows=new Panel{BackColor=library.BackColor,AutoScroll=true};
        rows.SetBounds(22,54,420,228);library.Controls.Add(rows);
        int y=0;
        foreach(int i in Hud.Order){
            var tile=hud.Tiles[i];
            var b=Ui.Button(rows,tile.Title,0,y,rows.Width-SystemInformation.VerticalScrollBarWidth-4,38,()=>Toggle(i));y+=38;
            if(i==6)launcherStyle=StylePicker(b,b.Width-164,4);
            switches[i]=b;b.TextAlign=ContentAlignment.MiddleLeft;
            b.Padding=new Padding(34,0,0,0);
            b.FlatAppearance.BorderSize=0;b.BackColor=library.BackColor;
            b.Font=new Font("Segoe UI",14,FontStyle.Regular,GraphicsUnit.Pixel);
            b.FlatAppearance.MouseOverBackColor=Color.FromArgb(29,37,50);
            b.Paint+=(s,e)=>{
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                Decor.Glyph(g,tile.Title,6,9,tile.Enabled?Color.FromArgb(122,186,255):Color.FromArgb(114,129,155));
                using(var divider=new Pen(Color.FromArgb(37,42,52)))g.DrawLine(divider,0,0,b.Width,0);
                using(var fill=new SolidBrush(tile.Enabled?Ui.Blue:Color.FromArgb(57,65,79))){
                    g.FillRectangle(fill,b.Width-28,9,17,21);
                    g.FillEllipse(fill,b.Width-38,9,21,21);g.FillEllipse(fill,b.Width-21,9,21,21);
                    g.FillEllipse(Brushes.White,b.Width-(tile.Enabled?18:35),12,15,15);
                }
            };
        }
        var packs=new TexturePacks(folder,Open){Visible=false,BackColor=Ui.Surface};
        packs.SetBounds(22,54,420,230);library.Controls.Add(packs);
        Button modulesTab=null,packsTab=null;
        void Tab(bool textures){
            rows.Visible=!textures;packs.Visible=textures;
            modulesTab.BackColor=textures?Ui.Surface:blue;packsTab.BackColor=textures?blue:Ui.Surface;
        }
        modulesTab=Ui.Button(library,"HUD modules",22,10,206,35,()=>Tab(false),true);
        packsTab=Ui.Button(library,"Texture Packs",236,10,206,35,()=>Tab(true));
        status.SetBounds(28,544,464,26);status.AutoEllipsis=true;status.ForeColor=Color.LightSteelBlue;
        status.Font=new Font("Segoe UI",12,FontStyle.Regular,GraphicsUnit.Pixel);status.Text="Ready to launch Minecraft for Windows";Controls.Add(status);
        RestoreResources();InitMenu();
        hud.Playing=()=>music?.Playing;hud.SongProgress=()=>music?.Progress??0;
    }
    void Launch(){
        SetAttached(true);
        try{Resources();RememberGame();}
        catch(Exception ex){status.Text="Resource setup failed. "+ex.Message;}
        Open("minecraft://");
    }
}
