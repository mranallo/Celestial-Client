using System;
using System.Drawing;

class Tile {
    public string Title;
    public int X,Y,Scale=100;
    public bool Enabled=true;
    public Tile(string name,int y){Title=name; X=16; Y=y;}
    public Rectangle Box(Size s) {
        bool music=Title=="Now Playing";
        int w=Math.Min(s.Width,(music?278:174)*Scale/100);
        int h=Math.Min(s.Height,(music?80:Title=="Keystrokes"?100:34)*Scale/100);
        return new Rectangle(X*(s.Width-w)/1000,Y*(s.Height-h)/1000,w,h);
    }
    public void Move(Point pt, Size s) {
        var r=Box(s);
        X=Math.Max(0,Math.Min(1000,pt.X*1000/Math.Max(1,s.Width-r.Width)));
        Y=Math.Max(0,Math.Min(1000,pt.Y*1000/Math.Max(1,s.Height-r.Height)));
    }
    public override string ToString()=> string.Join(",",Enabled?1:0,X,Y,Scale);
    public void Load(string str){
        var parts=str.Split(',');
        var n=new int[4];
        if(parts.Length!=4)return;
        for(int i=0;i<4;i++) if(!int.TryParse(parts[i],out n[i]))return;
        if(n[1]<0||n[1]>1000||n[2]<0||n[2]>1000||n[3]<50||n[3]>200)return;
        Enabled=n[0]!=0;X=n[1];Y=n[2];Scale=n[3];
    }
}
