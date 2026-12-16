using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Hud {
    [StructLayout(LayoutKind.Sequential)]
    struct MemoryStatus {
        public uint Length, Load;
        public ulong TotalPhysical,AvailablePhysical,TotalPage,AvailablePage,TotalVirtual,AvailableVirtual,AvailableExtended;
    }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
    static int ReadRam(){
        if(Environment.OSVersion.Platform!=PlatformID.Win32NT)return -1;
        var memory=new MemoryStatus{Length=(uint)Marshal.SizeOf(typeof(MemoryStatus))};
        return GlobalMemoryStatusEx(ref memory)?(int)memory.Load:-1;
    }

    bool ctrl,shift;
    int ram=-1;
    long nextRam,nextGraph;
    readonly Queue<int> cpsHistory=new Queue<int>(),fpsHistory=new Queue<int>();
    void ClearGraphs(){
        cpsHistory.Clear();fpsHistory.Clear();
        nextGraph=nextRam=0;
    }
    void SampleWidgets(long now){
        ctrl=Tiles[9].Enabled && Native.Down(Keys.ControlKey);
        shift=Tiles[9].Enabled && Native.Down(Keys.ShiftKey);
        if(Tiles[8].Enabled && now>=nextRam){
            ram=ReadRam();nextRam=now+1000;
        }
        if(now<nextGraph)return;
        nextGraph=now+250;
        void Append(Queue<int> history,int value){
            if(history.Count==32)history.Dequeue();
            history.Enqueue(value);
        }
        if(Tiles[10].Enabled)Append(cpsHistory,left.Count);
        if(Tiles[11].Enabled)Append(fpsHistory,Meter.Reading);
    }
    public sealed class Shape {
        public string name {get;set;}
        public int[][] bars {get;set;}
    }
    public static readonly Shape[] Crosshairs=Visuals.Data<Shape[]>("crosshairs");
    public int CrosshairStyle;
    public void DrawCrosshair(Graphics g,Rectangle box,bool preview=false){
        using(var ink=new SolidBrush(!preview && !Editing && (l||r)?Theme.Light:Theme.Accent)){
            int border=Math.Max(1,box.Width/32);
            foreach(int pad in new[]{border,0}){
                foreach(var bar in Crosshairs[CrosshairStyle].bars){
                    int x=box.X+bar[0]*box.Width/32,y=box.Y+bar[1]*box.Height/32;
                    int w=Math.Max(1,bar[2]*box.Width/32),h=Math.Max(1,bar[3]*box.Height/32);
                    g.FillRectangle(pad==0?ink:Brushes.Black,x-pad,y-pad,w+2*pad,h+2*pad);
                }
            }
        }
    }
    void DrawGraph(Graphics g,Rectangle box,Font font,string title,int reading,Queue<int> samples){
        int w=box.Width,h=box.Height;
        var heading=new Rectangle(box.X+w*8/172,box.Y+h*3/62,w*156/172,h*21/62);
        const TextFormatFlags format=TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine;
        TextRenderer.DrawText(g,title,font,heading,Theme.Muted,format);
        TextRenderer.DrawText(g,reading<0?"—":reading.ToString(),font,heading,Theme.Light,format|TextFormatFlags.Right);
        int bottom=box.Y+h*55/62,maximum=1,index=32-samples.Count;
        foreach(int n in samples)maximum=Math.Max(maximum,n);
        using(var line=new SolidBrush(Theme.Line))
        using(var bar=new SolidBrush(Theme.Accent))
        using(var last=new SolidBrush(Theme.Light)){
            g.FillRectangle(line,box.X+w*7/172,bottom-1,w*158/172,1);
            foreach(int n in samples){
                if(n>=0){
                    int height=Math.Max(1,(int)Math.Round(30.0*h*n/(62.0*maximum)));
                    g.FillRectangle(index==31?last:bar,box.X+(7+index*5)*w/172,bottom-height,Math.Max(1,w*3/172),height);
                }
                index++;
            }
        }
    }
}
