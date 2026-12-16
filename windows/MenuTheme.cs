using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

sealed class MenuTheme {
    public readonly string Name;
    public readonly Color Surface,Button,Line,Border,Selected,Hover,Accent,Light,Muted;
    MenuTheme(Dictionary<string,string> fields){
        Color Read(string key)=>ColorTranslator.FromHtml(fields[key]);
        Name=fields["name"];
        Surface=Read("surface");Button=Read("button");Line=Read("line");Border=Read("border");
        Selected=Read("selected");Hover=Read("hover");Accent=Read("accent");Light=Read("light");Muted=Read("muted");
    }
    public static readonly MenuTheme[] All=Visuals.Data<Dictionary<string,string>[]>("themes").Select(t=>new MenuTheme(t)).ToArray();
}

partial class Launcher {
    MenuTheme menuTheme=MenuTheme.All[0];

    void ThemePicker(int x,int y,Action refresh){
        var bar=Ui.Panel(gameMenu,x,y,350,56,menuTheme);
        bar.Name="themePicker";
        Ui.Text(bar,"MENU THEME",18,7,100,17,10).ForeColor=menuTheme.Muted;
        var name=Ui.Text(bar,menuTheme.Name,18,23,100,22);
        name.ForeColor=menuTheme.Light;
        int left=122;
        foreach(var choice in MenuTheme.All){
            var swatch=new Button{FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,BackColor=menuTheme.Surface,
                AccessibleName=choice.Name,TabStop=false};
            swatch.FlatAppearance.BorderSize=0;
            swatch.FlatAppearance.MouseOverBackColor=menuTheme.Surface;
            swatch.FlatAppearance.MouseDownBackColor=menuTheme.Surface;
            swatch.SetBounds(left,8,36,40);
            bar.Controls.Add(swatch);
            bool hovered=false;
            swatch.MouseEnter+=(s,e)=>{hovered=true;name.Text=choice.Name;swatch.Invalidate();};
            swatch.MouseLeave+=(s,e)=>{hovered=false;name.Text=menuTheme.Name;swatch.Invalidate();};
            swatch.Paint+=(s,e)=>{
                var g=e.Graphics;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var fill=new SolidBrush(choice.Accent))g.FillEllipse(fill,8,10,20,20);
                if(choice==menuTheme || hovered)
                    using(var pen=new Pen(choice==menuTheme?choice.Accent:Color.White,2))g.DrawEllipse(pen,4,6,28,28);
                if(choice==menuTheme)
                    using(var dot=new SolidBrush(choice.Surface))g.FillEllipse(dot,14,16,8,8);
            };
            swatch.Click+=(s,e)=>{
                if(menuTheme==choice)return;
                menuTheme=choice;
                Save();
                refresh();
            };
            left+=36;
        }
    }
}
