using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

partial class Launcher {
    void BuildLauncher(){
        ClientSize=new Size(520,624);
        Ui.Logo(this,28,22,33);
        Ui.Text(this,"Celestial Client",74,22,174,34,19);
        Ui.Button(this,"Cosmetics",360,22,132,34,Wardrobe);
        var banner=Ui.Panel(this,28,76,464,155);
        var art=Ui.Art("banner");banner.BackgroundImage=art;
        banner.Disposed+=(s,e)=>art.Dispose();
        Ui.Text(banner,"P V P    /    L A U N C H E R",26,16,255,24,12).ForeColor=Color.FromArgb(129,180,255);
        Ui.Text(banner,"Minecraft Bedrock",25,39,345,42,28);
        launch=Ui.Button(banner,"▶   Launch game",26,93,145,42,Launch,true);
        attach=Ui.Button(banner,"Attach HUD",182,93,120,42,()=>SetAttached(!attached));
        var library=Ui.Panel(this,28,251,464,290);
        library.BackColor=Color.FromArgb(21,24,30);
        var rows=new Panel{BackColor=library.BackColor};
        rows.SetBounds(22,54,420,228);library.Controls.Add(rows);
        int y=0;
        foreach(int i in Hud.Order){
            var tile=hud.Tiles[i];
            var b=Ui.Button(rows,tile.Title,0,y,420,38,()=>Toggle(i));y+=38;
            switches[i]=b;b.TextAlign=ContentAlignment.MiddleLeft;
            b.FlatAppearance.BorderSize=0;b.BackColor=library.BackColor;
            b.Font=new Font("Segoe UI",14,FontStyle.Regular,GraphicsUnit.Pixel);
            b.FlatAppearance.MouseOverBackColor=Color.FromArgb(29,37,50);
            b.Paint+=(s,e)=>{
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var divider=new Pen(Color.FromArgb(37,42,52)))g.DrawLine(divider,0,0,420,0);
                using(var fill=new SolidBrush(tile.Enabled?Ui.Blue:Color.FromArgb(57,65,79))){
                    g.FillRectangle(fill,392,9,17,21);
                    g.FillEllipse(fill,382,9,21,21);g.FillEllipse(fill,399,9,21,21);
                    g.FillEllipse(Brushes.White,tile.Enabled?402:385,12,15,15);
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
        Ui.Button(this,"Combos",292,571,94,34,()=>{
            try{
                Directory.CreateDirectory(folder);
                var file=Path.Combine(folder,"Celestial-Combos.mcpack");
                using(var input=typeof(Launcher).Assembly.GetManifestResourceStream("combos"))
                using(var output=File.Create(file))input.CopyTo(output);
                status.Text="Activate Celestial Combos in your world’s Behavior Packs.";
                Open(file);
            }catch(Exception){status.Text="Could not open the combo behavior pack.";}
        });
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
