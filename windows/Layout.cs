using System;
using System.Drawing;
using System.Windows.Forms;

partial class Hud {
    // Keep the old storage order so existing user layouts survive upgrades.
    public readonly Tile[] Tiles={new Tile("Keystrokes",99),new Tile("Left & right CPS",205),
        new Tile("Peak left CPS",244),new Tile("Session timer",283),new Tile("FPS Display",60),
        new Tile("Now Playing",0),new Tile("Crosshair",0,false),new Tile("Local clock",64,false,true),
        new Tile("System RAM",103,false,true),new Tile("Ctrl / Shift",322,false),
        new Tile("Left CPS graph",142,false,true),new Tile("FPS graph",209,false,true)};
    public static readonly int[] Order={4,0,1,2,3,5,6,7,8,9,10,11};
    public bool NeedsFps=>Tiles[4].Enabled || Tiles[11].Enabled;
    readonly Panel toolbar=new Panel{Size=new Size(518,92),Visible=false};
    int selected=4;
    bool topEdge;
    Button selection,edge;
    Label scale;
    void SelectTile(int index){
        selected=index;
        selection.Text=Tiles[index].Title+"   ›";
        scale.Text=Tiles[index].Scale+"%";
        Invalidate();
    }
    void PlaceTools(){
        toolbar.Location=new Point((Width-toolbar.Width)/2,topEdge?14:Height-toolbar.Height-14);
        edge.Text=topEdge?"↓":"↑";
    }
    void ApplyToolColors(){
        toolbar.BackColor=Theme.Surface;
        foreach(Control control in toolbar.Controls){
            if(control is Button button)Ui.StyleButton(button,Theme);
            else control.ForeColor=control==scale?Theme.Light:Theme.Muted;
        }
    }
    void InitTools(){
        Controls.Add(toolbar);
        Ui.Text(toolbar,"Drag to move   •   Scroll to resize   •   Dimmed modules are off",0,7,518,24,12,true);
        Button Btn(string text,int x,int width,Action action)=>Ui.Button(toolbar,text,x,39,width,40,action);
        selection=Btn("",12,148,()=>SelectTile(Order[(Array.IndexOf(Order,selected)+1)%Order.Length]));
        Btn("−",166,36,()=>{Tiles[selected].Zoom(-10);SelectTile(selected);});
        scale=Ui.Text(toolbar,"",208,39,50,40,13,true);
        Btn("+",264,36,()=>{Tiles[selected].Zoom(10);SelectTile(selected);});
        Btn("Reset",306,62,()=>{Tiles[selected].Reset();SelectTile(selected);});
        edge=Btn("↑",374,40,()=>{topEdge=!topEdge;PlaceTools();});
        Btn("Done",420,80,()=>Finish(false));
        Resize+=(s,e)=>PlaceTools();
        KeyPreview=true;
        KeyDown+=(s,e)=>{
            if(!Editing)return;
            if(e.KeyCode==Keys.K || e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;Finish(e.KeyCode==Keys.K);}
        };
        FormClosing+=(s,e)=>{if(Editing && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Finish(false);}};
    }
    void DrawFrame(Graphics g,int index){
        var box=Tiles[index].Box(Size);
        using(var pen=new Pen(index==selected?Theme.Light:Theme.Muted,index==selected?2:1))
            g.DrawRectangle(pen,Rectangle.Inflate(box,1,1));
        if(!Tiles[index].Enabled)using(var dim=new SolidBrush(Color.FromArgb(125,Theme.Surface)))g.FillRectangle(dim,box);
    }
    public void ResetSession(){
        Pause();clock.Reset();peak=0;Meter.Dispose();
    }
}
