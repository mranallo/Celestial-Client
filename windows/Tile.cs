using System;
using System.Drawing;

class Tile {
    public readonly string Title;
    public int X=-1,Y=-1,Scale=100;
    public bool Enabled;
    readonly int defaultY;
    readonly bool right;
    public Tile(string name,int y,bool enabled=true,bool right=false){Title=name;defaultY=y;Enabled=enabled;this.right=right;}
    public void Reset(){X=Y=-1;Scale=100;}
    public void Zoom(int delta){Scale=Math.Max(50,Math.Min(250,Scale+delta));}
    public Rectangle Box(Size s) {
        bool music=Title=="Now Playing",center=Title=="Crosshair";
        int w=Math.Min(s.Width,(center?32:music?278:172)*Scale/100);
        int h=Math.Min(s.Height,(center?32:music?80:Title=="Keystrokes"?101:Title.EndsWith(" graph")?62:34)*Scale/100);
        int dx=s.Width-w,dy=s.Height-h;
        return new Rectangle(X>=0?X*dx/1000:center?dx/2:music||right?Math.Max(0,dx-24):Math.Min(24,dx),
            Y>=0?Y*dy/1000:center?dy/2:music?Math.Max(0,dy-24):Math.Min(defaultY,dy),w,h);
    }
    public void Move(Point pt,Size s){
        var r=Box(s);
        X=Math.Max(0,Math.Min(1000,pt.X*1000/Math.Max(1,s.Width-r.Width)));
        Y=Math.Max(0,Math.Min(1000,pt.Y*1000/Math.Max(1,s.Height-r.Height)));
    }
    public override string ToString()=>string.Join(",",Enabled?1:0,X,Y,Scale);
    public void Load(string str){
        var parts=str.Split(',');
        var n=new int[4];
        if(parts.Length!=4)return;
        for(int i=0;i<4;i++)if(!int.TryParse(parts[i],out n[i]))return;
        if(n[1]<-1||n[1]>1000||n[2]<-1||n[2]>1000||n[3]<50||n[3]>250)return;
        Enabled=n[0]!=0;X=n[1];Y=n[2];Scale=n[3];
    }
}
