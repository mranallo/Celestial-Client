using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

static class Decor {
    static readonly Dictionary<string,float[][]> glyphs=Visuals.Data<Dictionary<string,float[][]>>("glyphs");
    public static void Glyph(Graphics g,string name,int x,int y,Color color){
        var state=g.Save();
        g.TranslateTransform(x,y);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var pen=new Pen(color,1.55f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
            foreach(var path in glyphs[name]){
                var points=new PointF[path.Length/2];
                for(int i=0;i<points.Length;i++)points[i]=new PointF(path[i*2],path[i*2+1]);
                g.DrawLines(pen,points);
            }
        }
        g.Restore(state);
    }
    public static void Navigation(Button button,MenuTheme theme){
        button.TextAlign=ContentAlignment.MiddleLeft;
        button.Padding=new Padding(48,0,0,0);
        bool hot=false;
        button.MouseEnter+=(s,e)=>{hot=true;button.Invalidate();};
        button.MouseLeave+=(s,e)=>{hot=false;button.Invalidate();};
        button.Paint+=(s,e)=>{
            Glyph(e.Graphics,button.Text,17,14,hot?Color.White:theme.Accent);
            Glyph(e.Graphics,"Next",button.Width-(hot?31:36),14,hot?Color.White:theme.Muted);
        };
    }
    static readonly Point[][] stars={
        new[]{new Point(20,49),new Point(47,28),new Point(78,38),new Point(92,20),new Point(123,33)},
        new[]{new Point(230,42),new Point(251,29),new Point(278,38),new Point(307,16),new Point(333,33)}
    };
    public static void Sky(Graphics g,Color accent){
        var state=g.Save();
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var pen=new Pen(Color.FromArgb(80,accent)))
        using(var dot=new SolidBrush(accent)){
            foreach(var line in stars){
                g.DrawLines(pen,line);
                foreach(var point in line)g.FillEllipse(dot,point.X-2,point.Y-2,4,4);
            }
            g.TranslateTransform(175,38);
            g.RotateTransform(-16);
            pen.Color=Color.FromArgb(135,accent);
            g.DrawEllipse(pen,-39,-10,78,20);
            g.FillEllipse(dot,36,0,5,5);
        }
        g.Restore(state);
    }
}
