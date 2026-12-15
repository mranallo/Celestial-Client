using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;

partial class Launcher {
    int cape;
    bool capePending;
    string CapeFile=>Path.Combine(folder,"cape.txt");
    void Wardrobe(){
        Page("cosmetics",472,416);
        var panel=Ui.Panel(gameMenu,0,0,472,416);
        Ui.Text(panel,"Cosmetics",0,16,472,36,23,true);
        Ui.Text(panel,"CAPES    /    LOCAL THIRD PERSON",0,53,472,24,11,true).ForeColor=Ui.Muted;
        var info=Ui.Text(panel,"",12,322,448,30,12,true);
        info.ForeColor=Color.LightSkyBlue;
        var names=new[]{"Remove cape","Celestial Logo","Launcher Banner","Happy Cat"};
        var buttons=new Button[4];
        void RefreshChoice(){
            for(int i=0;i<4;i++){
                buttons[i].BackColor=i==cape?Color.FromArgb(23,45,74):Color.FromArgb(23,30,42);
                buttons[i].FlatAppearance.BorderColor=i==cape?Ui.Blue:Color.FromArgb(48,67,95);
                buttons[i].Text=i==0?(cape==0?"✓  No cape":names[i]):names[i]+Environment.NewLine+(cape==i?"✓  SELECTED":"SELECT");
            }
            info.Text=capePending?"Saved for next launch. Close Minecraft and launch through Celestial.":"Changes apply when Minecraft loads its resources.";
        }
        void Choose(int i){
            try{
                Directory.CreateDirectory(folder);File.WriteAllText(CapeFile,i.ToString());
                cape=i;capePending=true;RefreshChoice();
            }catch(Exception){info.Text="Could not save cape selection.";}
        }
        for(int i=1;i<=3;i++){
            int design=i;
            var card=buttons[i]=Ui.Button(panel,"",18+148*(i-1),92,140,208,()=>Choose(design));
            card.TextAlign=ContentAlignment.BottomCenter;card.Padding=new Padding(0,0,0,8);
            var preview=new PictureBox{SizeMode=PictureBoxSizeMode.StretchImage,BackColor=Color.Transparent};
            preview.SetBounds(25,12,90,144);
            if(i==3){
                var stream=typeof(Launcher).Assembly.GetManifestResourceStream("happy-cat.gif");
                preview.Image=Image.FromStream(stream);
                preview.Disposed+=(s,e)=>{preview.Image?.Dispose();stream.Dispose();};
            }else{
                using(var atlas=Ui.Art("cape"+i))preview.Image=atlas.Clone(new Rectangle(16,16,160,256),atlas.PixelFormat);
                preview.Disposed+=(s,e)=>preview.Image?.Dispose();
            }
            preview.Click+=(s,e)=>Choose(design);
            card.Controls.Add(preview);
        }
        Ui.Text(panel,"Unequip official capes and elytra to see your selection.",0,301,472,24,12,true).ForeColor=Ui.Muted;
        buttons[0]=Ui.Button(panel,"",55,354,174,40,()=>Choose(0));
        Ui.Button(panel,"Done",243,354,174,40,Home);
        RefreshChoice();Present();
    }
}
